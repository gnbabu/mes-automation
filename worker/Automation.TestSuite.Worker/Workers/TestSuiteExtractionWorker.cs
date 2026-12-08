using Automation.TestSuite.Worker.Exceptions;
using Automation.TestSuite.Worker.Interfaces;
using Automation.TestSuite.Worker.Models;
using Automation.TestSuite.Worker.Services.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Shared.Common;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Options;
using System.IO.Compression;
using System.Text.Json;

namespace Automation.TestSuite.Worker.Workers
{
    public class TestSuiteExtractionWorker : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<TestSuiteExtractionWorker> _logger;
        private readonly TestSuiteSettings _settings;
        private readonly IRabbitMqClient _rmq;
        private readonly RabbitMqOptions _rabbitMqOptions;
        private readonly SemaphoreSlim _concurrencyLimiter;
        private readonly S3Options _s3opt;


        public TestSuiteExtractionWorker(
            IServiceProvider serviceProvider,
            IOptions<TestSuiteSettings> options,
            IRabbitMqClient rmq,
            IOptions<RabbitMqOptions> rabbitMqOptions,
            IOptions<S3Options> s3opt,
            IOptions<WorkerOptions> workerOptions,
            ILogger<TestSuiteExtractionWorker> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _settings = options.Value;

            _rmq = rmq;
            _s3opt = s3opt.Value;
            _rabbitMqOptions = rabbitMqOptions.Value;

            _concurrencyLimiter =
                new SemaphoreSlim(
                    workerOptions.Value.MaxConcurrentMessages,
                    workerOptions.Value.MaxConcurrentMessages);
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            _logger.LogInformation(
                "TestSuite Extraction Worker started.");

            await RabbitMQConsumer.StartConsumerAsync<TestSuiteUploadedMessage>(
                client: _rmq,
                exchange: _rabbitMqOptions.Exchange,
                routingKey: _rabbitMqOptions.TestSuiteRoutingKey,
                prefetchCount: _rabbitMqOptions.ConsumerPrefetchCount,
                onMessageAsync: async (message, ct) =>
                {
                    await ProcessTestSuiteAsync(
                        message,
                        ct);
                },
                ct: stoppingToken);
        }

        private async Task ProcessTestSuiteAsync(
            TestSuiteUploadedMessage message,
            CancellationToken stoppingToken)
        {
            try { 

                using var scope =
                    _serviceProvider.CreateScope();

                var testSuiteRepository =
                    scope.ServiceProvider
                        .GetRequiredService<ITestSuiteRepository>();

                var documentRepository =
                    scope.ServiceProvider
                        .GetRequiredService<IDocumentRepository>();

                var s3Storage =
                    scope.ServiceProvider
                        .GetRequiredService<IS3Storage>();

                var extractionService =
                    scope.ServiceProvider
                        .GetRequiredService<ITestSuiteExtractionService>();

                var validationService =
                    scope.ServiceProvider
                        .GetRequiredService<ITestSuiteValidationService>();

                var activationService =
                    scope.ServiceProvider
                        .GetRequiredService<ITestSuiteActivationService>();

                var archiveService =
                    scope.ServiceProvider
                        .GetRequiredService<ITestSuiteArchiveService>();

                var workerLogRepository =
                    scope.ServiceProvider
                        .GetRequiredService<IWorkerLogRepository>();

                var testSuite =
                    await testSuiteRepository.GetByIdAsync(
                        message.TestSuiteId);

                if (testSuite == null)
                {
                    _logger.LogWarning(
                        "TestSuiteId {TestSuiteId} not found.",
                        message.TestSuiteId);

                    return;
                }

                var document =
                    await documentRepository.GetByIdAsync(
                        message.DocumentId);

                if (document == null)
                {
                    throw new InvalidOperationException(
                        $"DocumentId {message.DocumentId} not found.");
                }

                try
                {
                    _logger.LogInformation(
                        "Processing TestSuiteId {TestSuiteId}",
                        testSuite.TestSuiteId);

                    await workerLogRepository.LogAsync(
                        "TestSuiteExtractionWorker",
                        "Information",
                        $"Processing TestSuiteId {testSuite.TestSuiteId}.");

                    //
                    // DOWNLOAD FROM S3
                    //
                    var downloadResult =
                        await s3Storage.DownloadBytesAsync(
                            key: document.StoragePath,
                            versionId: document.VersionId,
                            bucketOverride: document.BucketName,
                            ct: stoppingToken);

                    var workingFolder =
                        Path.Combine(
                            _settings.InputLocation,
                            testSuite.TestSuiteId.ToString());

                    Directory.CreateDirectory(
                        workingFolder);

                    var localZipPath =
                        Path.Combine(
                            workingFolder,
                            document.OriginalFileName);

                    await File.WriteAllBytesAsync(
                        localZipPath,
                        downloadResult.Data,
                        stoppingToken);

                    //
                    // EXTRACTION
                    //
                    await testSuiteRepository.UpdateStatusAsync(
                        testSuite.TestSuiteId,
                        "Extracting");

                    var extractionFolder =
                        await extractionService.ExtractAsync(
                            testSuite,
                            localZipPath,
                            stoppingToken);

                    await testSuiteRepository.UpdateStatusAsync(
                        testSuite.TestSuiteId,
                        "Extracted");

                    //
                    // VALIDATION
                    //
                    await testSuiteRepository.UpdateStatusAsync(
                        testSuite.TestSuiteId,
                        "Validating");

                    await validationService.ValidateAsync(
                        testSuite,
                        extractionFolder,
                        stoppingToken);

                    //
                    // ACTIVATION
                    //
                    await testSuiteRepository.UpdateStatusAsync(
                        testSuite.TestSuiteId,
                        "Activating");

                    var activeFolderPath =
                        await activationService.ActivateAsync(
                            testSuite,
                            extractionFolder,
                            stoppingToken);

                    
                    //
                    // MOVE INCOMING -> ARCHIVE
                    //
                    var processingKey =
                        document.StoragePath.Replace(
                            _s3opt.SubBucketNameIncomingTestSuite,
                            _s3opt.SubBucketNameArchiveTestSuite,
                            StringComparison.OrdinalIgnoreCase);

                    await s3Storage.ArchiveObjectAsync(
                        document.BucketName!,
                        document.StoragePath,
                        processingKey,
                        stoppingToken);

                    //
                    // SUCCESS
                    //
                    await testSuiteRepository.MarkActivatedAsync(
                        testSuite.TestSuiteId, activeFolderPath);

                    _logger.LogInformation(
                        "TestSuiteId {TestSuiteId} activated successfully.",
                        testSuite.TestSuiteId);

                    await workerLogRepository.LogAsync(
                        "TestSuiteExtractionWorker",
                        "Information",
                        $"TestSuiteId {testSuite.TestSuiteId} activated successfully.");
                }
                catch (ExtractionFailedException ex)
                {
                    await testSuiteRepository.UpdateStatusAsync(
                        testSuite.TestSuiteId,
                        "Extraction Failed");

                    _logger.LogError(
                        ex,
                        "Extraction failed for TestSuiteId {TestSuiteId}",
                        testSuite.TestSuiteId);
                }
                catch (ValidationFailedException ex)
                {
                    await testSuiteRepository.UpdateStatusAsync(
                        testSuite.TestSuiteId,
                        "Validation Failed");

                    _logger.LogError(
                        ex,
                        "Validation failed for TestSuiteId {TestSuiteId}",
                        testSuite.TestSuiteId);
                }
                catch (ActivationFailedException ex)
                {
                    await testSuiteRepository.UpdateStatusAsync(
                        testSuite.TestSuiteId,
                        "Activation Failed");

                    _logger.LogError(
                        ex,
                        "Activation failed for TestSuiteId {TestSuiteId}",
                        testSuite.TestSuiteId);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    await testSuiteRepository.UpdateStatusAsync(
                        testSuite.TestSuiteId,
                        "Processing Failed");

                    _logger.LogError(
                        ex,
                        "Processing failed for TestSuiteId {TestSuiteId}",
                        testSuite.TestSuiteId);

                    throw;
                }

            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "TestSuite processing failed for TestSuiteId {TestSuiteId}",
                    message.TestSuiteId);

                throw;
            }
        }
    
    }
}
