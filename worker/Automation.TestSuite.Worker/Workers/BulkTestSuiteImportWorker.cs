using Automation.TestSuite.Worker.Interfaces;
using Automation.TestSuite.Worker.Models;
using Microsoft.Extensions.Options;
using Shared.Common;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Options;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace Automation.TestSuite.Worker.Workers
{
    public class BulkTestSuiteImportWorker : BackgroundService
    {
        private const string WorkerName =
            "BulkTestSuiteImportWorker";

        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<BulkTestSuiteImportWorker> _logger;
        private readonly TestSuiteSettings _settings;
        private readonly S3Options _s3Options;

        public BulkTestSuiteImportWorker(
            IServiceProvider serviceProvider,
            IOptions<TestSuiteSettings> options,
            IOptions<S3Options> s3Options,
            ILogger<BulkTestSuiteImportWorker> logger)
        {
            _serviceProvider = serviceProvider;
            _settings = options.Value;
            _s3Options = s3Options.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            ValidateWorkerSettings();

            Directory.CreateDirectory(
                _settings.BulkInputLocation);

            Directory.CreateDirectory(
                _settings.BulkProcessingLocation);

            Directory.CreateDirectory(
                _settings.BulkCompletedLocation);

            Directory.CreateDirectory(
                _settings.BulkFailedLocation);

            _logger.LogInformation(
                "Bulk TestSuite Import Worker started. " +
                "Monitoring {BulkInputLocation} every " +
                "{PollingIntervalSeconds} seconds.",
                _settings.BulkInputLocation,
                _settings.PollingIntervalSeconds);

            await WriteWorkerLogAsync(
                "Information",
                "Bulk TestSuite Import Worker started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessBulkManifestsAsync(
                        stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Error while checking for bulk TestSuite manifests.");

                    await WriteWorkerLogAsync(
                        "Error",
                        "Error while checking for bulk TestSuite " +
                        $"manifests: {ex.Message}");
                }

                try
                {
                    await Task.Delay(
                        TimeSpan.FromSeconds(
                            _settings.PollingIntervalSeconds),
                        stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }

            _logger.LogInformation(
                "Bulk TestSuite Import Worker stopped.");

            await WriteWorkerLogAsync(
                "Information",
                "Bulk TestSuite Import Worker stopped.");
        }

        private async Task ProcessBulkManifestsAsync(
            CancellationToken stoppingToken)
        {
            var manifestFiles =
                Directory.GetFiles(
                    _settings.BulkInputLocation,
                    "*.ready.json",
                    SearchOption.TopDirectoryOnly);

            foreach (var incomingManifestPath in manifestFiles)
            {
                stoppingToken.ThrowIfCancellationRequested();

                var manifestFileName =
                    Path.GetFileName(
                        incomingManifestPath);

                var processingFileName =
                    manifestFileName.Replace(
                        ".ready.json",
                        ".processing.json",
                        StringComparison.OrdinalIgnoreCase);

                var processingManifestPath =
                    Path.Combine(
                        _settings.BulkProcessingLocation,
                        processingFileName);

                try
                {
                    File.Move(
                        incomingManifestPath,
                        processingManifestPath);

                    _logger.LogInformation(
                        "Claimed bulk manifest {ManifestFileName} " +
                        "for processing.",
                        manifestFileName);

                    await WriteWorkerLogAsync(
                        "Information",
                        $"Claimed bulk manifest {manifestFileName} " +
                        "for processing.");

                    var processingSucceeded =
                        await ProcessManifestAsync(
                            processingManifestPath,
                            stoppingToken);

                    var destinationFolder =
                        processingSucceeded
                            ? _settings.BulkCompletedLocation
                            : _settings.BulkFailedLocation;

                    var destinationFileName =
                        processingSucceeded
                            ? manifestFileName.Replace(
                                ".ready.json",
                                ".completed.json",
                                StringComparison.OrdinalIgnoreCase)
                            : manifestFileName.Replace(
                                ".ready.json",
                                ".failed.json",
                                StringComparison.OrdinalIgnoreCase);

                    var destinationManifestPath =
                        GetAvailableFilePath(
                            destinationFolder,
                            destinationFileName);

                    File.Move(
                        processingManifestPath,
                        destinationManifestPath);

                    _logger.LogInformation(
                        "Bulk manifest {ManifestFileName} moved " +
                        "to {DestinationManifestPath}.",
                        manifestFileName,
                        destinationManifestPath);
                }
                catch (FileNotFoundException)
                {
                    // Another worker instance may have already claimed it.
                    _logger.LogWarning(
                        "Bulk manifest {ManifestFileName} was no longer " +
                        "available to claim.",
                        manifestFileName);
                }
                catch (IOException ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Unable to claim or move bulk manifest " +
                        "{ManifestFileName}.",
                        manifestFileName);
                }
            }
        }

        private async Task<bool> ProcessManifestAsync(
    string manifestPath,
    CancellationToken stoppingToken)
        {
            var manifestFileName =
                Path.GetFileName(
                    manifestPath);

            try
            {
                _logger.LogInformation(
                    "Processing bulk TestSuite manifest " +
                    "{ManifestFileName}.",
                    manifestFileName);

                var json =
                    await File.ReadAllTextAsync(
                        manifestPath,
                        stoppingToken);

                if (string.IsNullOrWhiteSpace(json))
                {
                    throw new InvalidDataException(
                        $"Manifest {manifestFileName} is empty.");
                }

                BulkTestSuiteManifest? manifest;

                try
                {
                    manifest =
                        JsonSerializer.Deserialize<BulkTestSuiteManifest>(
                            json,
                            new JsonSerializerOptions
                            {
                                PropertyNameCaseInsensitive = true
                            });
                }
                catch (JsonException ex)
                {
                    throw new InvalidDataException(
                        $"Manifest {manifestFileName} contains invalid JSON.",
                        ex);
                }

                if (manifest == null)
                {
                    throw new InvalidDataException(
                        $"Manifest {manifestFileName} could not be deserialized.");
                }

                //
                // MANIFEST LEVEL VALIDATION
                //
                if (manifest.UserGuid == Guid.Empty)
                {
                    throw new InvalidDataException(
                        "userGuid is required and must be a valid non-empty GUID.");
                }

                if (manifest.Packages == null ||
                    manifest.Packages.Count == 0)
                {
                    throw new InvalidDataException(
                        "The packages collection is missing or empty.");
                }

                _logger.LogInformation(
                    "Bulk manifest {ManifestFileName} contains " +
                    "{PackageCount} package(s).",
                    manifestFileName,
                    manifest.Packages.Count);

                var successCount = 0;
                var failedCount = 0;

                //
                // PROCESS EACH PACKAGE INDEPENDENTLY
                //
                for (var index = 0;
                     index < manifest.Packages.Count;
                     index++)
                {
                    stoppingToken.ThrowIfCancellationRequested();

                    var package =
                        manifest.Packages[index];

                    var packageNumber =
                        index + 1;

                    if (package == null)
                    {
                        failedCount++;

                        _logger.LogWarning(
                            "Package {PackageNumber} is null. Skipping.",
                            packageNumber);

                        await WriteWorkerLogAsync(
                            "Warning",
                            $"Package {packageNumber} in manifest " +
                            $"{manifestFileName} is null. Skipping.");

                        continue;
                    }

                    try
                    {
                        //
                        // VALIDATE THIS PACKAGE ONLY
                        //
                        var validationErrors =
                            ValidatePackage(
                                package,
                                packageNumber);

                        if (validationErrors.Count > 0)
                        {
                            failedCount++;

                            foreach (var validationError in validationErrors)
                            {
                                _logger.LogWarning(
                                    "Bulk package validation failed. " +
                                    "Manifest={ManifestFileName}, " +
                                    "Package={PackageNumber}, " +
                                    "FileName={FileName}, " +
                                    "Error={ValidationError}",
                                    manifestFileName,
                                    packageNumber,
                                    package.FileName,
                                    validationError);
                            }

                            await WriteWorkerLogAsync(
                                "Warning",
                                $"Bulk package {package.FileName} failed validation. " +
                                string.Join(
                                    " | ",
                                    validationErrors));

                            MovePackageFile(
                                package,
                                _settings.BulkFailedLocation,
                                "ValidationFailed");

                            continue;
                        }

                        //
                        // PACKAGE IS VALID - PROCESS IT
                        //
                        var testSuiteId =
                            await RegisterPackageAsync(
                                package,
                                manifest.UserGuid,
                                stoppingToken);

                        successCount++;

                        _logger.LogInformation(
                            "Bulk package processed successfully. " +
                            "Manifest={ManifestFileName}, " +
                            "Package={PackageNumber}, " +
                            "FileName={FileName}, " +
                            "TestSuiteId={TestSuiteId}",
                            manifestFileName,
                            packageNumber,
                            package.FileName,
                            testSuiteId);

                        await WriteWorkerLogAsync(
                            "Information",
                            $"Bulk package {package.FileName} processed successfully. " +
                            $"TestSuiteId={testSuiteId}.");

                        MovePackageFile(
                            package,
                            _settings.BulkCompletedLocation,
                            "Completed");
                    }
                    catch (OperationCanceledException)
                        when (stoppingToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        failedCount++;

                        _logger.LogError(
                            ex,
                            "Bulk package processing failed. " +
                            "Manifest={ManifestFileName}, " +
                            "Package={PackageNumber}, " +
                            "FileName={FileName}.",
                            manifestFileName,
                            packageNumber,
                            package.FileName);

                        await WriteWorkerLogAsync(
                            "Error",
                            $"Bulk package {package.FileName} failed: " +
                            $"{ex.Message}");

                        MovePackageFile(
                            package,
                            _settings.BulkFailedLocation,
                            "ProcessingFailed");

                        //
                        // IMPORTANT:
                        // Do NOT throw.
                        // Continue processing remaining packages.
                        //
                    }
                }

                _logger.LogInformation(
                    "Bulk manifest processing completed. " +
                    "Manifest={ManifestFileName}, " +
                    "Successful={SuccessCount}, " +
                    "Failed={FailedCount}, " +
                    "Total={TotalCount}",
                    manifestFileName,
                    successCount,
                    failedCount,
                    manifest.Packages.Count);

                await WriteWorkerLogAsync(
                    "Information",
                    $"Bulk manifest {manifestFileName} completed. " +
                    $"Successful={successCount}, " +
                    $"Failed={failedCount}, " +
                    $"Total={manifest.Packages.Count}.");

                //
                // Manifest itself was successfully processed.
                // Individual package failures do not fail the manifest.
                //
                return true;
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Bulk manifest processing failed. " +
                    "Manifest={ManifestFileName}.",
                    manifestFileName);

                await WriteWorkerLogAsync(
                    "Error",
                    $"Bulk manifest {manifestFileName} failed: " +
                    ex.Message);

                return false;
            }
        }

        private List<string> ValidatePackage(
    BulkTestSuitePackage package,
    int packageNumber)
        {
            var validationErrors =
                new List<string>();

            var canValidateZip =
                true;

            //
            // FILE NAME
            //
            if (string.IsNullOrWhiteSpace(
                    package.FileName))
            {
                validationErrors.Add(
                    $"Package {packageNumber}: fileName is required.");

                canValidateZip =
                    false;
            }
            else
            {
                var suppliedFileName =
                    package.FileName.Trim();

                var safeFileName =
                    Path.GetFileName(
                        suppliedFileName);

                if (!string.Equals(
                        suppliedFileName,
                        safeFileName,
                        StringComparison.Ordinal))
                {
                    validationErrors.Add(
                        $"Package {packageNumber}: fileName must " +
                        "contain only a filename and cannot contain " +
                        "a folder path.");

                    canValidateZip =
                        false;
                }
                else if (!string.Equals(
                             Path.GetExtension(
                                 suppliedFileName),
                             ".zip",
                             StringComparison.OrdinalIgnoreCase))
                {
                    validationErrors.Add(
                        $"Package {packageNumber}: fileName must " +
                        "have a .zip extension.");

                    canValidateZip =
                        false;
                }
                else
                {
                    var zipPath =
                        Path.Combine(
                            _settings.BulkInputLocation,
                            suppliedFileName);

                    if (!File.Exists(zipPath))
                    {
                        validationErrors.Add(
                            $"Package {packageNumber}: ZIP file " +
                            $"was not found: {suppliedFileName}.");

                        canValidateZip =
                            false;
                    }
                }
            }

            //
            // TEST SUITE NAME
            //
            if (string.IsNullOrWhiteSpace(
                    package.TestSuiteName))
            {
                validationErrors.Add(
                    $"Package {packageNumber}: " +
                    "testSuiteName is required.");

                canValidateZip =
                    false;
            }
            else if (package.TestSuiteName.Trim().Length > 200)
            {
                validationErrors.Add(
                    $"Package {packageNumber}: testSuiteName " +
                    "cannot exceed 200 characters.");

                canValidateZip =
                    false;
            }

            //
            // VERSION
            //
            if (string.IsNullOrWhiteSpace(
                    package.Version))
            {
                validationErrors.Add(
                    $"Package {packageNumber}: version is required.");

                canValidateZip =
                    false;
            }
            else if (package.Version.Trim().Length > 50)
            {
                validationErrors.Add(
                    $"Package {packageNumber}: version cannot " +
                    "exceed 50 characters.");

                canValidateZip =
                    false;
            }

            //
            // RELEASE NOTES
            //
            // ReleaseNotes is nullable in aut.TestSuite.
            // No required validation is needed.

            //
            // ZIP / INTERNAL MANIFEST VALIDATION
            //
            if (canValidateZip)
            {
                validationErrors.AddRange(
                    ValidateZipPackage(
                        package,
                        packageNumber));
            }

            return validationErrors;
        }


        private List<string> ValidateZipPackage(
            BulkTestSuitePackage package,
            int packageNumber)
        {
            var validationErrors =
                new List<string>();

            var zipPath =
                Path.Combine(
                    _settings.BulkInputLocation,
                    package.FileName.Trim());

            try
            {
                using var archive =
                    ZipFile.OpenRead(
                        zipPath);

                var suiteManifestEntries =
                    archive.Entries
                        .Where(entry =>
                            string.Equals(
                                entry.FullName.Replace(
                                    '\\',
                                    '/'),
                                "testsuite-manifest.json",
                                StringComparison.OrdinalIgnoreCase))
                        .ToList();

                if (suiteManifestEntries.Count == 0)
                {
                    validationErrors.Add(
                        $"Package {packageNumber}: ZIP does not " +
                        "contain a root-level " +
                        "testsuite-manifest.json.");

                    return validationErrors;
                }

                if (suiteManifestEntries.Count > 1)
                {
                    validationErrors.Add(
                        $"Package {packageNumber}: ZIP contains more " +
                        "than one root-level " +
                        "testsuite-manifest.json.");

                    return validationErrors;
                }

                PackageSuiteManifest? suiteManifest;

                try
                {
                    using var manifestStream =
                        suiteManifestEntries[0].Open();

                    suiteManifest =
                        JsonSerializer.Deserialize<PackageSuiteManifest>(
                            manifestStream,
                            new JsonSerializerOptions
                            {
                                PropertyNameCaseInsensitive = true
                            });
                }
                catch (JsonException ex)
                {
                    validationErrors.Add(
                        $"Package {packageNumber}: " +
                        "testsuite-manifest.json contains invalid JSON. " +
                        ex.Message);

                    return validationErrors;
                }

                if (suiteManifest == null)
                {
                    validationErrors.Add(
                        $"Package {packageNumber}: " +
                        "testsuite-manifest.json could not be deserialized.");

                    return validationErrors;
                }

                if (string.IsNullOrWhiteSpace(
                        suiteManifest.TestSuiteName))
                {
                    validationErrors.Add(
                        $"Package {packageNumber}: " +
                        "testsuite-manifest.json does not contain " +
                        "testSuiteName.");
                }

                if (string.IsNullOrWhiteSpace(
                        suiteManifest.EntryAssembly))
                {
                    validationErrors.Add(
                        $"Package {packageNumber}: " +
                        "testsuite-manifest.json does not contain " +
                        "entryAssembly.");
                }
                else
                {
                    var normalizedEntryAssembly =
                        suiteManifest.EntryAssembly
                            .Replace(
                                '\\',
                                '/')
                            .TrimStart('/');

                    var entryAssemblyExists =
                        archive.Entries.Any(entry =>
                            string.Equals(
                                entry.FullName.Replace(
                                    '\\',
                                    '/'),
                                normalizedEntryAssembly,
                                StringComparison.OrdinalIgnoreCase));

                    if (!entryAssemblyExists)
                    {
                        validationErrors.Add(
                            $"Package {packageNumber}: entry assembly " +
                            $"'{suiteManifest.EntryAssembly}' declared " +
                            "in testsuite-manifest.json was not found " +
                            "in the ZIP.");
                    }
                }

                if (suiteManifest.TestCases == null ||
                    suiteManifest.TestCases.Count == 0)
                {
                    validationErrors.Add(
                        $"Package {packageNumber}: " +
                        "testsuite-manifest.json does not contain " +
                        "any test cases.");
                }
            }
            catch (InvalidDataException ex)
            {
                validationErrors.Add(
                    $"Package {packageNumber}: " +
                    $"'{package.FileName}' is not a valid ZIP file. " +
                    ex.Message);
            }
            catch (IOException ex)
            {
                validationErrors.Add(
                    $"Package {packageNumber}: unable to read " +
                    $"'{package.FileName}'. {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                validationErrors.Add(
                    $"Package {packageNumber}: access denied while " +
                    $"reading '{package.FileName}'. {ex.Message}");
            }

            return validationErrors;
        }

        private async Task<int> RegisterPackageAsync(
            BulkTestSuitePackage package,
            Guid userGuid,
            CancellationToken stoppingToken)
        {
            using var scope =
                _serviceProvider.CreateScope();

            var s3Storage =
                scope.ServiceProvider
                    .GetRequiredService<IS3Storage>();

            var localStorage =
                scope.ServiceProvider
                    .GetRequiredService<ILocalStorage>();

            var documentRepository =
                scope.ServiceProvider
                    .GetRequiredService<IDocumentRepository>();

            var testSuiteRepository =
                scope.ServiceProvider
                    .GetRequiredService<ITestSuiteRepository>();

            var testSuiteExists =
                await testSuiteRepository.ExistsAsync(
                    package.TestSuiteName.Trim(),
                    package.Version.Trim());

            if (testSuiteExists)
            {
                throw new InvalidOperationException(
                    $"TestSuite '{package.TestSuiteName.Trim()}' " +
                    $"version '{package.Version.Trim()}' already exists.");
            }

            _logger.LogInformation(
                "Registering bulk TestSuite package. " +
                "FileName={FileName}, " +
                "TestSuiteName={TestSuiteName}, " +
                "Version={Version}",
                package.FileName,
                package.TestSuiteName,
                package.Version);

            await WriteWorkerLogAsync(
                "Information",
                $"Registering bulk TestSuite package " +
                $"{package.FileName}.");


            var documentId =
                await UploadPackageAsync(
                    package,
                    userGuid,
                    s3Storage,
                    localStorage,
                    documentRepository,
                    stoppingToken);

            var releaseNotes =
                string.IsNullOrWhiteSpace(
                    package.ReleaseNotes)
                    ? string.Empty
                    : package.ReleaseNotes.Trim();

            var testSuiteId =
                await testSuiteRepository.CreateAsync(
                    package.TestSuiteName.Trim(),
                    package.Version.Trim(),
                    releaseNotes,
                    userGuid,
                    documentId);

            if (testSuiteId <= 0)
            {
                throw new InvalidOperationException(
                    $"Unable to create TestSuite for package " +
                    $"{package.FileName}.");
            }

            _logger.LogInformation(
                "Bulk TestSuite registered successfully. " +
                "FileName={FileName}, " +
                "DocumentId={DocumentId}, " +
                "TestSuiteId={TestSuiteId}",
                package.FileName,
                documentId,
                testSuiteId);

            await WriteWorkerLogAsync(
                "Information",
                $"Bulk TestSuite {package.FileName} registered " +
                $"successfully. DocumentId={documentId}, " +
                $"TestSuiteId={testSuiteId}.");

            return testSuiteId;
        }

        private void MovePackageFile(
            BulkTestSuitePackage package,
            string destinationFolder,
            string result)
        {
            if (string.IsNullOrWhiteSpace(
                    package.FileName))
            {
                return;
            }

            var sourceZipPath =
                Path.Combine(
                    _settings.BulkInputLocation,
                    package.FileName.Trim());

            if (!File.Exists(sourceZipPath))
            {
                _logger.LogWarning(
                    "Bulk package ZIP cannot be moved because it does not exist. " +
                    "FileName={FileName}, Result={Result}",
                    package.FileName,
                    result);

                return;
            }

            Directory.CreateDirectory(
                destinationFolder);

            var destinationZipPath =
                GetAvailableFilePath(
                    destinationFolder,
                    package.FileName.Trim());

            try
            {
                File.Move(
                    sourceZipPath,
                    destinationZipPath);

                _logger.LogInformation(
                    "Bulk package ZIP moved. " +
                    "FileName={FileName}, " +
                    "Result={Result}, " +
                    "Destination={Destination}",
                    package.FileName,
                    result,
                    destinationZipPath);
            }
            catch (Exception ex)
            {
                /*
                 * The package may already have been registered in SQL and S3.
                 * A local ZIP movement failure must not change that result
                 * or cause the package to be registered again.
                 */
                _logger.LogError(
                    ex,
                    "Unable to move bulk package ZIP. " +
                    "FileName={FileName}, " +
                    "Result={Result}, " +
                    "DestinationFolder={DestinationFolder}",
                    package.FileName,
                    result,
                    destinationFolder);
            }
        }

        private async Task<int> UploadPackageAsync(
            BulkTestSuitePackage package,
            Guid userGuid,
            IS3Storage s3Storage,
            ILocalStorage localStorage,
            IDocumentRepository documentRepository,
            CancellationToken stoppingToken)
        {
            var zipPath =
                Path.Combine(
                    _settings.BulkInputLocation,
                    package.FileName.Trim());

            if (!File.Exists(zipPath))
            {
                throw new FileNotFoundException(
                    $"Bulk TestSuite ZIP was not found: {package.FileName}",
                    zipPath);
            }

            /*
             * Calculate SHA-256.
             */
            string sha256Hash;

            using (var sha256 = SHA256.Create())
            await using (var hashStream = new FileStream(
                zipPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read))
            {
                var hashBytes =
                    await sha256.ComputeHashAsync(
                        hashStream,
                        stoppingToken);

                sha256Hash =
                    Convert.ToHexString(hashBytes);
            }

            /*
             * Build storage key.
             */
            var prefix =
                _s3Options.SubBucketNameIncomingTestSuite;

            if (string.IsNullOrWhiteSpace(prefix))
            {
                throw new InvalidOperationException(
                    "S3:SubBucketNameIncomingTestSuite is not configured.");
            }

            var fileName =
                $"{Guid.NewGuid():N}_{Path.GetFileName(package.FileName)}";

            var objectKey =
                $"{prefix.Trim('/')}/{fileName}";

            var fileInfo =
                new FileInfo(zipPath);

            /*
             * Select storage provider.
             */
            string storagePath;
            string storageProvider;
            string bucketName;

            await using (var uploadStream = new FileStream(
                zipPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read))
            {
                if (_s3Options.Enabled)
                {
                    /*
                     * AWS S3 storage.
                     */
                    if (string.IsNullOrWhiteSpace(_s3Options.BucketName))
                    {
                        throw new InvalidOperationException(
                            "S3:BucketName is not configured.");
                    }

                    var metadata =
                        new Dictionary<string, string>(
                            StringComparer.OrdinalIgnoreCase)
                        {
                            ["x-amz-meta-testsuite-name"] =
                                package.TestSuiteName,

                            ["x-amz-meta-version"] =
                                package.Version,

                            ["x-amz-meta-original-file-name"] =
                                package.FileName,

                            ["x-amz-meta-content-sha256"] =
                                sha256Hash,

                            ["x-amz-meta-uploaded-by"] =
                                userGuid.ToString(),

                            ["x-amz-meta-uploaded-on"] =
                                DateTime.UtcNow.ToString("O")
                        };

                    storagePath =
                        await s3Storage.UploadStreamAsync(
                            uploadStream,
                            objectKey,
                            "application/zip",
                            metadata,
                            stoppingToken);

                    storageProvider = "S3";
                    bucketName = _s3Options.BucketName;

                    _logger.LogInformation(
                        "Bulk TestSuite uploaded to S3. " +
                        "FileName={FileName}, ObjectKey={ObjectKey}",
                        package.FileName,
                        storagePath);
                }
                else
                {
                    /*
                     * Local filesystem storage.
                     */
                    storagePath =
                        await localStorage.UploadStreamAsync(
                            uploadStream,
                            objectKey,
                            stoppingToken);

                    storageProvider = "Local";
                    bucketName = "Local";

                    _logger.LogInformation(
                        "Bulk TestSuite uploaded to local storage. " +
                        "FileName={FileName}, StoragePath={StoragePath}",
                        package.FileName,
                        storagePath);
                }
            }

            /*
             * Insert Document metadata.
             */
            var documentId =
                await documentRepository.InsertAsync(
                    new CreateDocumentRequest
                    {
                        DocumentTypeId = 1,
                        OriginalFileName = package.FileName.Trim(),
                        ContentTypeId = 1,
                        FileExtension = ".zip",
                        FileSizeBytes = fileInfo.Length,
                        StorageProvider = storageProvider,
                        BucketName = bucketName,
                        StoragePath = storagePath,
                        VersionId = null,
                        Sha256Hash = sha256Hash,
                        UploadStatusId = 1,
                        CreatedBy = userGuid
                    },
                    stoppingToken);

            if (documentId <= 0)
            {
                throw new InvalidOperationException(
                    $"Unable to create Document for bulk package " +
                    $"{package.FileName}.");
            }

            _logger.LogInformation(
                "Document created for bulk TestSuite. " +
                "FileName={FileName}, DocumentId={DocumentId}",
                package.FileName,
                documentId);

            await WriteWorkerLogAsync(
                "Information",
                $"Bulk TestSuite {package.FileName} uploaded. " +
                $"DocumentId={documentId}.");

            return documentId;
        }

        private void ValidateWorkerSettings()
        {
            if (string.IsNullOrWhiteSpace(
                    _settings.BulkInputLocation))
            {
                throw new InvalidOperationException(
                    "TestSuiteSettings:BulkInputLocation is required.");
            }

            if (string.IsNullOrWhiteSpace(
                    _settings.BulkProcessingLocation))
            {
                throw new InvalidOperationException(
                    "TestSuiteSettings:BulkProcessingLocation is required.");
            }

            if (string.IsNullOrWhiteSpace(
                    _settings.BulkCompletedLocation))
            {
                throw new InvalidOperationException(
                    "TestSuiteSettings:BulkCompletedLocation is required.");
            }

            if (string.IsNullOrWhiteSpace(
                    _settings.BulkFailedLocation))
            {
                throw new InvalidOperationException(
                    "TestSuiteSettings:BulkFailedLocation is required.");
            }

            if (_settings.PollingIntervalSeconds <= 0)
            {
                throw new InvalidOperationException(
                    "TestSuiteSettings:PollingIntervalSeconds must " +
                    "be greater than zero.");
            }

            if (_s3Options.Enabled &&
                string.IsNullOrWhiteSpace(_s3Options.BucketName))
            {
                throw new InvalidOperationException(
                    "S3:BucketName is required when S3 is enabled.");
            }

            if (string.IsNullOrWhiteSpace(
                _s3Options.SubBucketNameIncomingTestSuite))
            {
                throw new InvalidOperationException(
                    "S3:SubBucketNameIncomingTestSuite is required " +
                    "for bulk TestSuite imports.");
            }
        }

        private static string GetAvailableFilePath(
            string folderPath,
            string fileName)
        {
            var filePath =
                Path.Combine(
                    folderPath,
                    fileName);

            if (!File.Exists(filePath))
            {
                return filePath;
            }

            var fileNameWithoutExtension =
                Path.GetFileNameWithoutExtension(
                    fileName);

            var extension =
                Path.GetExtension(
                    fileName);

            var timestamp =
                DateTime.UtcNow.ToString(
                    "yyyyMMddHHmmssfff");

            return Path.Combine(
                folderPath,
                $"{fileNameWithoutExtension}-{timestamp}{extension}");
        }

        private async Task WriteWorkerLogAsync(
            string logLevel,
            string message)
        {
            try
            {
                using var scope =
                    _serviceProvider.CreateScope();

                var workerLogRepository =
                    scope.ServiceProvider
                        .GetRequiredService<IWorkerLogRepository>();

                await workerLogRepository.LogAsync(
                    WorkerName,
                    logLevel,
                    message);
            }
            catch (Exception ex)
            {
                // A WorkerLog failure should not stop package processing.
                _logger.LogWarning(
                    ex,
                    "Unable to write the Bulk TestSuite worker log.");
            }
        }
    }
}