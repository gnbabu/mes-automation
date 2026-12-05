using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories
{
    public class ReleaseNotificationService : IReleaseNotificationService
    {
        private readonly IReleaseRepository _releaseRepo;
        private readonly IUserRepository _userRepo;
        private readonly IEmailService _emailService;
        private readonly ILogger<ReleaseNotificationService> _logger;

        public ReleaseNotificationService(
            IReleaseRepository releaseRepo,
            IUserRepository userRepo,
            IEmailService emailService,
            ILogger<ReleaseNotificationService> logger)
        {
            _releaseRepo = releaseRepo;
            _userRepo = userRepo;
            _emailService = emailService;
            _logger = logger;
        }

    }
}
