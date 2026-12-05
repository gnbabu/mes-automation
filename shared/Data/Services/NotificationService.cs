using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Options;
using System.Text.Json;

namespace Shared.Data.Services
{
    public sealed class NotificationService
        : INotificationService
    {
        private readonly IEmailNotificationRepository
            _emailNotificationRepository;

        private readonly IInAppNotificationRepository
            _inAppNotificationRepository;

        private readonly NotificationSettings
            _notificationSettings;

        private readonly ILogger<NotificationService>
            _logger;

        public NotificationService(
            IEmailNotificationRepository emailNotificationRepository,
            IInAppNotificationRepository inAppNotificationRepository,
            IOptions<NotificationSettings> notificationOptions,
            ILogger<NotificationService> logger)
        {
            _emailNotificationRepository =
                emailNotificationRepository;

            _inAppNotificationRepository =
                inAppNotificationRepository;

            _notificationSettings =
                notificationOptions.Value;

            _logger = logger;
        }

        public async Task NotifyAsync(
            NotificationRequest request,
            CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(request);

            ValidateRequest(request);

            if (request.SendEmail)
            {
                await QueueEmailNotificationAsync(
                    request,
                    ct);
            }

            if (request.SendInApp)
            {
                await CreateInAppNotificationsAsync(
                    request,
                    ct);
            }
        }

        private async Task QueueEmailNotificationAsync(
            NotificationRequest request,
            CancellationToken ct)
        {
            List<string> recipientEmails;

            //
            // Explicit recipients
            // Used for authentication notifications such as
            // forgot username / forgot password / password reset.
            //
            if (request.RecipientEmails != null)
            {
                recipientEmails =
                    request.RecipientEmails
                        .Where(email =>
                            !string.IsNullOrWhiteSpace(email))
                        .Select(email => email.Trim())
                        .Distinct(
                            StringComparer.OrdinalIgnoreCase)
                        .ToList();
            }
            else
            {
                //
                // Source-based recipient resolution.
                // Used for Test Suite, Execution, Release, etc.
                //
                if (string.IsNullOrWhiteSpace(
                    request.NotificationSourceTypeCode) ||
                    !request.SourceId.HasValue)
                {
                    throw new InvalidOperationException(
                        "Notification source information is required " +
                        "when explicit email recipients are not provided.");
                }

                if (string.IsNullOrWhiteSpace(
                    _notificationSettings.GenericAutomationEmail))
                {
                    throw new InvalidOperationException(
                        "Generic automation email is not configured.");
                }

                recipientEmails =
                    (await _emailNotificationRepository
                        .GetRecipientEmailsAsync(
                            request.NotificationSourceTypeCode,
                            request.SourceId.Value,
                            _notificationSettings.GenericAutomationEmail,
                            ct))
                    .Where(email =>
                        !string.IsNullOrWhiteSpace(email))
                    .Select(email => email.Trim())
                    .Distinct(
                        StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            if (recipientEmails.Count == 0)
            {
                throw new InvalidOperationException(
                    "No email notification recipients were resolved.");
            }

            var emailNotification =
                new EmailNotificationQueueModel
                {
                    NotificationTypeCode =
                        request.NotificationTypeCode,

                    NotificationSourceTypeCode =
                        request.NotificationSourceTypeCode,

                    SourceId =
                        request.SourceId,

                    RecipientEmails =
                        JsonSerializer.Serialize(
                            recipientEmails),

                    PayloadJson =
                        request.EmailPayload == null
                            ? null
                            : JsonSerializer.Serialize(
                                request.EmailPayload)
                };

            var emailNotificationQueueId =
                await _emailNotificationRepository
                    .CreateAsync(
                        emailNotification,
                        ct);

            _logger.LogInformation(
                "Email notification queued. " +
                "EmailNotificationQueueId={EmailNotificationQueueId}, " +
                "NotificationTypeCode={NotificationTypeCode}, " +
                "SourceTypeCode={SourceTypeCode}, " +
                "SourceId={SourceId}, " +
                "RecipientCount={RecipientCount}",
                emailNotificationQueueId,
                request.NotificationTypeCode,
                request.NotificationSourceTypeCode,
                request.SourceId,
                recipientEmails.Count);
        }

        private async Task CreateInAppNotificationsAsync(
            NotificationRequest request,
            CancellationToken ct)
        {
            //
            // ValidateRequest guarantees these exist
            // whenever SendInApp = true.
            //
            var sourceTypeCode =
                request.NotificationSourceTypeCode!;

            var sourceId =
                request.SourceId!.Value;

            var recipientUserIds =
                (await _inAppNotificationRepository
                    .GetRecipientUserIdsAsync(
                        sourceTypeCode,
                        sourceId,
                        ct))
                .Distinct()
                .ToList();

            if (recipientUserIds.Count == 0)
            {
                _logger.LogInformation(
                    "No in-app recipients were resolved. " +
                    "NotificationTypeCode={NotificationTypeCode}, " +
                    "SourceTypeCode={SourceTypeCode}, " +
                    "SourceId={SourceId}",
                    request.NotificationTypeCode,
                    sourceTypeCode,
                    sourceId);

                return;
            }

            foreach (var recipientUserId in recipientUserIds)
            {
                ct.ThrowIfCancellationRequested();

                var inAppNotification =
                    new InAppNotificationModel
                    {
                        NotificationTypeCode =
                            request.NotificationTypeCode,

                        NotificationSourceTypeCode =
                            sourceTypeCode,

                        SourceId =
                            sourceId,

                        Title =
                            request.Title,

                        Message =
                            request.Message,

                        LinkUrl =
                            request.LinkUrl,

                        UserId =
                            recipientUserId,

                        CreatedBy =
                            request.CreatedBy
                    };

                await _inAppNotificationRepository
                    .CreateAsync(
                        inAppNotification,
                        ct);
            }

            _logger.LogInformation(
                "In-app notifications created. " +
                "NotificationTypeCode={NotificationTypeCode}, " +
                "SourceTypeCode={SourceTypeCode}, " +
                "SourceId={SourceId}, " +
                "RecipientCount={RecipientCount}",
                request.NotificationTypeCode,
                sourceTypeCode,
                sourceId,
                recipientUserIds.Count);
        }

        private static void ValidateRequest(
            NotificationRequest request)
        {
            if (string.IsNullOrWhiteSpace(
                request.NotificationTypeCode))
            {
                throw new ArgumentException(
                    "NotificationTypeCode is required.",
                    nameof(request));
            }

            //
            // In-app notifications always need a source because
            // recipient users are resolved from that source record.
            //
            if (request.SendInApp)
            {
                if (string.IsNullOrWhiteSpace(
                    request.NotificationSourceTypeCode))
                {
                    throw new ArgumentException(
                        "NotificationSourceTypeCode is required " +
                        "for in-app notifications.",
                        nameof(request));
                }

                if (!request.SourceId.HasValue ||
                    request.SourceId.Value <= 0)
                {
                    throw new ArgumentException(
                        "A valid SourceId is required " +
                        "for in-app notifications.",
                        nameof(request));
                }

                if (string.IsNullOrWhiteSpace(
                    request.Title))
                {
                    throw new ArgumentException(
                        "Title is required for in-app notifications.",
                        nameof(request));
                }
            }

            //
            // Email must have either explicit recipients
            // OR enough information to resolve recipients.
            //
            if (request.SendEmail &&
                request.RecipientEmails == null)
            {
                if (string.IsNullOrWhiteSpace(
                    request.NotificationSourceTypeCode))
                {
                    throw new ArgumentException(
                        "NotificationSourceTypeCode is required " +
                        "when explicit email recipients are not provided.",
                        nameof(request));
                }

                if (!request.SourceId.HasValue ||
                    request.SourceId.Value <= 0)
                {
                    throw new ArgumentException(
                        "A valid SourceId is required " +
                        "when explicit email recipients are not provided.",
                        nameof(request));
                }
            }
        }
    }
}