using Automation.Notification.Worker.Interfaces;
using Automation.Notification.Worker.Models;
using Microsoft.Extensions.Options;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using System.Text.Json;

namespace Automation.Notification.Worker.Workers
{
    public sealed class NotificationWorker : BackgroundService
    {
        private const string WorkerName = "NotificationWorker";

        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<NotificationWorker> _logger;
        private readonly NotificationSettings _settings;

        public NotificationWorker(
            IServiceProvider serviceProvider,
            IOptions<NotificationSettings> options,
            ILogger<NotificationWorker> logger)
        {
            _serviceProvider =
                serviceProvider
                ?? throw new ArgumentNullException(
                    nameof(serviceProvider));

            _logger =
                logger
                ?? throw new ArgumentNullException(
                    nameof(logger));

            _settings =
                options?.Value
                ?? throw new ArgumentNullException(
                    nameof(options));
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            _logger.LogInformation(
                "{WorkerName} started.",
                WorkerName);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessNotificationsAsync(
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
                        "Unhandled {WorkerName} exception.",
                        WorkerName);

                    await TryLogFatalErrorAsync(
                        ex,
                        stoppingToken);
                }

                try
                {
                    await Task.Delay(
                        TimeSpan.FromSeconds(
                            Math.Max(
                                5,
                                _settings.PollingIntervalSeconds)),
                        stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }

            _logger.LogInformation(
                "{WorkerName} stopped.",
                WorkerName);
        }

        private async Task ProcessNotificationsAsync(
            CancellationToken stoppingToken)
        {
            using var scope =
                _serviceProvider.CreateScope();

            var notificationRepository =
                scope.ServiceProvider
                    .GetRequiredService<
                        IEmailNotificationRepository>();

            var emailService =
                scope.ServiceProvider
                    .GetRequiredService<IEmailService>();

            var templateService =
                scope.ServiceProvider
                    .GetRequiredService<
                        INotificationTemplateService>();

            var workerLogRepository =
                scope.ServiceProvider
                    .GetRequiredService<
                        IWorkerLogRepository>();

            await workerLogRepository.LogAsync(
                WorkerName,
                "Information",
                "Worker cycle started.");

            var notifications =
                (await notificationRepository.GetPendingAsync(
                    stoppingToken))
                .ToList();

            await workerLogRepository.LogAsync(
                WorkerName,
                "Information",
                $"Found {notifications.Count} " +
                "email notification(s) pending processing.");

            foreach (var notification in notifications)
            {
                if (stoppingToken.IsCancellationRequested)
                {
                    break;
                }

                await ProcessNotificationAsync(
                    notification,
                    notificationRepository,
                    emailService,
                    templateService,
                    workerLogRepository,
                    stoppingToken);
            }

            await workerLogRepository.LogAsync(
                WorkerName,
                "Information",
                "Worker cycle completed.");
        }

        private async Task ProcessNotificationAsync(
            Shared.Data.Models.EmailNotificationQueueModel notification,
            IEmailNotificationRepository notificationRepository,
            IEmailService emailService,
            INotificationTemplateService templateService,
            IWorkerLogRepository workerLogRepository,
            CancellationToken stoppingToken)
        {
            try
            {
                _logger.LogInformation(
                    "Processing EmailNotificationQueueId " +
                    "{EmailNotificationQueueId}.",
                    notification.EmailNotificationQueueId);

                await workerLogRepository.LogAsync(
                    WorkerName,
                    "Information",
                    $"Processing EmailNotificationQueueId " +
                    $"{notification.EmailNotificationQueueId}.");

                await notificationRepository.MarkProcessingAsync(
                    notification.EmailNotificationQueueId,
                    stoppingToken);

                var payload =
                    DeserializePayload(
                        notification.PayloadJson);

                var subject =
                    await templateService.RenderSubjectAsync(
                        notification.NotificationTypeCode,
                        payload);

                var body =
                    await templateService.RenderBodyAsync(
                        notification.NotificationTypeCode,
                        payload);

                var recipientEmails =
                    DeserializeRecipientEmails(
                        notification.RecipientEmails);

                if (recipientEmails.Count == 0)
                {
                    throw new InvalidOperationException(
                        $"No recipient email addresses were supplied " +
                        $"for EmailNotificationQueueId " +
                        $"{notification.EmailNotificationQueueId}.");
                }

                foreach (var recipientEmail in recipientEmails)
                {
                    stoppingToken.ThrowIfCancellationRequested();

                    await emailService.SendAsync(
                        recipientEmail,
                        subject,
                        body);
                }

                // Preserve the actual rendered subject in history.
                notification.Subject = subject;

                await notificationRepository.InsertHistoryAsync(
                    notification,
                    stoppingToken);

                await notificationRepository.MarkProcessedAsync(
                    notification.EmailNotificationQueueId,
                    stoppingToken);

                _logger.LogInformation(
                    "EmailNotificationQueueId " +
                    "{EmailNotificationQueueId} processed successfully.",
                    notification.EmailNotificationQueueId);

                await workerLogRepository.LogAsync(
                    WorkerName,
                    "Information",
                    $"EmailNotificationQueueId " +
                    $"{notification.EmailNotificationQueueId} " +
                    "processed successfully.");
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                await HandleProcessingFailureAsync(
                    notification,
                    notificationRepository,
                    workerLogRepository,
                    ex,
                    stoppingToken);
            }
        }

        private async Task HandleProcessingFailureAsync(
            EmailNotificationQueueModel notification,
            IEmailNotificationRepository notificationRepository,
            IWorkerLogRepository workerLogRepository,
            Exception exception,
            CancellationToken stoppingToken)
        {
            _logger.LogError(
                exception,
                "Failed processing EmailNotificationQueueId " +
                "{EmailNotificationQueueId}.",
                notification.EmailNotificationQueueId);

            if (_settings.Retry.Enabled
                && notification.RetryCount
                    < _settings.Retry.MaxRetryCount)
            {
                var nextRetryDateTime =
                    DateTime.UtcNow.AddSeconds(
                        _settings.Retry.RetryDelaySeconds);

                await notificationRepository.MarkRetryAsync(
                    notification.EmailNotificationQueueId,
                    nextRetryDateTime,
                    exception.ToString(),
                    stoppingToken);

                await workerLogRepository.LogAsync(
                    WorkerName,
                    "Error",
                    $"EmailNotificationQueueId " +
                    $"{notification.EmailNotificationQueueId} failed. " +
                    $"The next retry is scheduled for " +
                    $"{nextRetryDateTime:O}.",
                    exception.ToString());
            }
            else
            {
                await notificationRepository.MarkFailedAsync(
                    notification.EmailNotificationQueueId,
                    exception.ToString(),
                    stoppingToken);

                await workerLogRepository.LogAsync(
                    WorkerName,
                    "Error",
                    $"EmailNotificationQueueId " +
                    $"{notification.EmailNotificationQueueId} " +
                    "failed permanently.",
                    exception.ToString());
            }
        }

        private async Task TryLogFatalErrorAsync(
            Exception exception,
            CancellationToken stoppingToken)
        {
            try
            {
                using var scope =
                    _serviceProvider.CreateScope();

                var workerLogRepository =
                    scope.ServiceProvider
                        .GetRequiredService<
                            IWorkerLogRepository>();

                await workerLogRepository.LogAsync(
                    WorkerName,
                    "Fatal",
                    "Unhandled notification worker exception.",
                    exception.ToString());
            }
            catch (Exception loggingException)
            {
                _logger.LogWarning(
                    loggingException,
                    "Failed to write the fatal worker error " +
                    "to the worker log repository.");
            }
        }

        private static Dictionary<string, string>
            DeserializePayload(string? payloadJson)
        {
            if (string.IsNullOrWhiteSpace(payloadJson))
            {
                return new Dictionary<string, string>(
                    StringComparer.OrdinalIgnoreCase);
            }

            using var document =
                JsonDocument.Parse(payloadJson);

            if (document.RootElement.ValueKind
                != JsonValueKind.Object)
            {
                throw new JsonException(
                    "PayloadJson must contain a JSON object.");
            }

            return document.RootElement
                .EnumerateObject()
                .ToDictionary(
                    property => property.Name,
                    property => ConvertJsonValueToString(
                        property.Value),
                    StringComparer.OrdinalIgnoreCase);
        }

        private static string ConvertJsonValueToString(
            JsonElement value)
        {
            return value.ValueKind switch
            {
                JsonValueKind.String =>
                    value.GetString() ?? string.Empty,

                JsonValueKind.Null =>
                    string.Empty,

                _ =>
                    value.GetRawText()
            };
        }

        private static List<string> DeserializeRecipientEmails(
            string recipientEmails)
        {
            if (string.IsNullOrWhiteSpace(recipientEmails))
            {
                return new List<string>();
            }

            try
            {
                var recipients =
                    JsonSerializer.Deserialize<List<string>>(
                        recipientEmails);

                return recipients?
                    .Where(email =>
                        !string.IsNullOrWhiteSpace(email))
                    .Select(email => email.Trim())
                    .Distinct(
                        StringComparer.OrdinalIgnoreCase)
                    .ToList()
                    ?? new List<string>();
            }
            catch (JsonException ex)
            {
                throw new JsonException(
                    "RecipientEmails must be a JSON array, for example " +
                    "[\"user1@example.com\",\"user2@example.com\"].",
                    ex);
            }
        }
    }
}