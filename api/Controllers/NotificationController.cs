using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Data.Interfaces;

namespace AutomationAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public sealed class NotificationController
        : ControllerBase
    {
        private readonly IInAppNotificationRepository
            _inAppNotificationRepository;

        private readonly ILogger<NotificationController>
            _logger;

        public NotificationController(
            IInAppNotificationRepository
                inAppNotificationRepository,
            ILogger<NotificationController> logger)
        {
            _inAppNotificationRepository =
                inAppNotificationRepository;

            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetMine(
            [FromQuery] bool unreadOnly = false,
            CancellationToken ct = default)
        {
            var userId = GetCurrentUserId();

            if (!userId.HasValue)
            {
                return Unauthorized();
            }

            try
            {
                var notifications =
                    await _inAppNotificationRepository
                        .GetByUserAsync(
                            userId.Value,
                            unreadOnly,
                            ct);

                return Ok(notifications);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading in-app notifications " +
                    "for UserId {UserId}.",
                    userId.Value);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading notifications.");
            }
        }

        [HttpGet("unread-count")]
        public async Task<IActionResult> GetUnreadCount(
            CancellationToken ct)
        {
            var userId = GetCurrentUserId();

            if (!userId.HasValue)
            {
                return Unauthorized();
            }

            try
            {
                var count =
                    await _inAppNotificationRepository
                        .GetUnreadCountAsync(
                            userId.Value,
                            ct);

                return Ok(new
                {
                    count
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading unread notification count " +
                    "for UserId {UserId}.",
                    userId.Value);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading the " +
                    "unread notification count.");
            }
        }

        [HttpPost("{id:int}/mark-read")]
        public async Task<IActionResult> MarkRead(
            int id,
            CancellationToken ct)
        {
            var userId = GetCurrentUserId();

            if (!userId.HasValue)
            {
                return Unauthorized();
            }

            try
            {
                await _inAppNotificationRepository
                    .MarkAsReadAsync(
                        id,
                        userId.Value,
                        ct);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error marking InAppNotificationId " +
                    "{InAppNotificationId} as read for " +
                    "UserId {UserId}.",
                    id,
                    userId.Value);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while marking the " +
                    "notification as read.");
            }
        }

        [HttpPost("mark-all-read")]
        public async Task<IActionResult> MarkAllRead(
            CancellationToken ct)
        {
            var userId = GetCurrentUserId();

            if (!userId.HasValue)
            {
                return Unauthorized();
            }

            try
            {
                await _inAppNotificationRepository
                    .MarkAllAsReadAsync(
                        userId.Value,
                        ct);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error marking all notifications as read " +
                    "for UserId {UserId}.",
                    userId.Value);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while marking all " +
                    "notifications as read.");
            }
        }

        private Guid? GetCurrentUserId()
        {
            var userIdClaim =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            return Guid.TryParse(
                userIdClaim,
                out var userId)
                    ? userId
                    : null;
        }
    }
}