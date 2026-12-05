using AutomationAPI.Repositories;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using System.Security.Claims;

namespace AutomationAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthenticationController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly ILogger<AuthenticationController> _logger;
        private readonly IUserRepository _userRepository;
        private readonly IConfiguration _configuration;

        private readonly IGraphProfileService _graphProfileService;

        private readonly INotificationService _notificationService;

        public AuthenticationController(
            IAuthService authService,
            ILogger<AuthenticationController> logger,
            IUserRepository userRepository,
            IConfiguration configuration,
            INotificationService notificationService,
            IGraphProfileService graphProfileService)
        {
            _authService =
                authService;

            _logger =
                logger;

            _userRepository =
                userRepository;

            _configuration =
                configuration;

            _notificationService =
                notificationService;

            _graphProfileService =
                graphProfileService;
        }

        [HttpPost]
        [Route("login")]
        public async Task<IActionResult> Login(LoginModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest("Invalid payload");

                var response = await _authService.Login(model);

                if (response.StatusCode == 0)
                    return BadRequest(response.Message);

                return Ok(new
                {
                    message = response.Message,
                    token = response.Token,
                    user = response.User
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Login failed for user {Email}", model.Username);
                return StatusCode(StatusCodes.Status500InternalServerError, "Internal server error");
            }
        }


        [HttpPost]
        [Route("register")]
        public async Task<IActionResult> Register([FromBody] RegistrationModel model)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();

                _logger.LogWarning("Invalid registration payload: {Errors}", string.Join("; ", errors));

                return BadRequest(new { result = false, message = "Invalid registration data.", errors });
            }

            try
            {
                var isRegistered = await _authService.Register(model);

                if (!isRegistered)
                {
                    _logger.LogWarning("Registration failed for user: {Username}", model.Username);

                    return BadRequest(new { result = false, message = "Registration failed. Invalid or incomplete details." });
                }

                return Ok(new { result = true, message = "Registration successful! Please check your email." });
            }
            catch (ArgumentException ex)
            {

                _logger.LogWarning(ex, "Validation error during registration");

                return BadRequest(new
                {
                    result = false,
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during registration");

                return StatusCode(500, new { result = false, message = "An unexpected error occurred during registration." });
            }
        }


        [HttpPost("forgot-username")]
        public async Task<IActionResult> ForgotUsername(
            [FromBody] ForgotUsernameRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email))
            {
                return BadRequest(
                    new
                    {
                        message = "Email is required."
                    });
            }

            var user =
                await _userRepository.GetUserByEmailAsync(
                    request.Email);

            if (user != null)
            {
                try
                {
                    var loginUrl =
                        $"{_configuration["App:FrontendUrl"]?
                            .TrimEnd('/')}/login";

                    await _notificationService.NotifyAsync(
                        new NotificationRequest
                        {
                            NotificationTypeCode =
                                "FORGOT_USERNAME",

                            RecipientEmails =
                                new[]
                                {
                            user.Email
                                },

                            EmailPayload =
                                new
                                {
                                    UserName =
                                        user.UserName,

                                    LoginUrl =
                                        loginUrl
                                },

                            SendEmail = true,
                            SendInApp = false
                        },
                        HttpContext.RequestAborted);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Failed to queue forgot-username email.");
                }
            }

            return Ok(new
            {
                message =
                    "If an account matches the provided information, " +
                    "the username will be sent to the registered email."
            });
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(
            [FromBody] ForgotPasswordRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email))
            {
                return BadRequest(new
                {
                    message = "Email is required."
                });
            }

            var token =
                Guid.NewGuid().ToString("N");

            var expiry =
                DateTime.UtcNow.AddMinutes(30);

            var success =
                await _userRepository.ForgotPasswordAsync(
                    request.Email,
                    token,
                    expiry);

            if (success)
            {
                var user =
                    await _userRepository.GetUserByEmailAsync(
                        request.Email);

                if (user != null)
                {
                    try
                    {
                        var baseUrl =
                            _configuration["App:FrontendUrl"]?
                                .TrimEnd('/');

                        if (string.IsNullOrWhiteSpace(baseUrl))
                        {
                            throw new InvalidOperationException(
                                "App:FrontendUrl is not configured.");
                        }

                        var resetLink =
                            $"{baseUrl}/reset-password?token={token}";

                        await _notificationService.NotifyAsync(
                            new NotificationRequest
                            {
                                NotificationTypeCode =
                                    "FORGOT_PASSWORD",

                                RecipientEmails =
                                    new[]
                                    {
                                user.Email
                                    },

                                EmailPayload =
                                    new
                                    {
                                        UserName =
                                            user.UserName,

                                        ResetLink =
                                            resetLink,

                                        ExpirationMinutes =
                                            30
                                    },

                                SendEmail = true,
                                SendInApp = false
                            },
                            HttpContext.RequestAborted);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(
                            ex,
                            "Failed to queue forgot-password email.");
                    }
                }
            }

            return Ok(new
            {
                message =
                    "If an account matches the provided information, " +
                    "a password reset link will be sent."
            });
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(
            [FromBody] ResetPasswordRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Token) ||
                string.IsNullOrWhiteSpace(request.NewPassword))
            {
                return BadRequest(new
                {
                    message = "Invalid request."
                });
            }

            var user =
                await _userRepository.GetUserByResetTokenAsync(
                    request.Token);

            if (user == null)
            {
                return BadRequest(new
                {
                    message = "Invalid or expired reset token."
                });
            }

            var passwordHash =
                BCrypt.Net.BCrypt.HashPassword(
                    request.NewPassword);

            var success =
                await _userRepository.ResetPasswordAsync(
                    request.Token,
                    passwordHash);

            if (!success)
            {
                return BadRequest(new
                {
                    message = "Invalid or expired reset token."
                });
            }

            try
            {
                await _notificationService.NotifyAsync(
                    new NotificationRequest
                    {
                        NotificationTypeCode =
                            "PASSWORD_RESET",

                        RecipientEmails =
                            new[]
                            {
                        user.Email
                            },

                        EmailPayload =
                            new
                            {
                                UserName =
                                    user.UserName,

                                ResetDate =
                                    DateTime.UtcNow.ToString(
                                        "MM/dd/yyyy HH:mm")
                            },

                        SendEmail = true,
                        SendInApp = false
                    },
                    HttpContext.RequestAborted);
            }
            catch (Exception ex)
            {
                // Password reset succeeded.
                // Email failure must not change that result.
                _logger.LogError(
                    ex,
                    "Password was reset successfully, but the " +
                    "confirmation email could not be queued.");
            }

            return Ok(new
            {
                message = "Password reset successfully."
            });
        }

        [Authorize(Policy = "EntraSso")]
        [HttpPost("sso-login")]
        public async Task<IActionResult> SsoLogin()
        {
            try
            {
                // --------------------------------------------
                // Identity claims from the validated Entra
                // access token.
                // --------------------------------------------
                var tokenEmail =
                    User.FindFirstValue(
                        "preferred_username")
                    ?? User.FindFirstValue(
                        "email");

                var objectId =
                    User.FindFirstValue(
                        "oid");

                var tenantId =
                    User.FindFirstValue(
                        "tid");

                var tokenDisplayName =
                    User.FindFirstValue(
                        "name");

                var tokenFirstName =
                    User.FindFirstValue(
                        "given_name");

                var tokenLastName =
                    User.FindFirstValue(
                        "family_name");

                if (string.IsNullOrWhiteSpace(
                        tokenEmail) ||
                    string.IsNullOrWhiteSpace(
                        objectId) ||
                    string.IsNullOrWhiteSpace(
                        tenantId))
                {
                    _logger.LogWarning(
                        "Entra SSO token is missing required identity claims.");

                    return Unauthorized(
                        new
                        {
                            message =
                                "Microsoft identity is missing required information."
                        });
                }

                // --------------------------------------------
                // Read the original Entra access token.
                //
                // This token has already been validated by the
                // EntraSso authorization policy.
                // --------------------------------------------
                var authorizationHeader =
                    Request.Headers.Authorization
                        .ToString();

                const string bearerPrefix =
                    "Bearer ";

                if (string.IsNullOrWhiteSpace(
                        authorizationHeader) ||
                    !authorizationHeader.StartsWith(
                        bearerPrefix,
                        StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning(
                        "The Entra access token was not available " +
                        "for the Microsoft Graph profile lookup.");

                    return Unauthorized(
                        new
                        {
                            message =
                                "Microsoft access token was not provided."
                        });
                }

                var entraAccessToken =
                    authorizationHeader[
                        bearerPrefix.Length..]
                        .Trim();

                if (string.IsNullOrWhiteSpace(
                    entraAccessToken))
                {
                    return Unauthorized(
                        new
                        {
                            message =
                                "Microsoft access token was empty."
                        });
                }

                // --------------------------------------------
                // Call Microsoft Graph through the API using
                // the On-Behalf-Of flow.
                //
                // Do not trust employeeId supplied by Angular.
                // --------------------------------------------
                var graphProfile =
                    await _graphProfileService
                        .GetCurrentUserAsync(
                            entraAccessToken,
                            HttpContext.RequestAborted);

                if (graphProfile == null)
                {
                    _logger.LogWarning(
                        "Microsoft Graph did not return a profile " +
                        "for Entra object {EntraObjectId}.",
                        objectId);

                    return Unauthorized(
                        new
                        {
                            message =
                                "Your Microsoft profile could not be loaded."
                        });
                }

                // Graph /me must describe the same Entra object
                // whose access token authenticated this request.
                if (string.IsNullOrWhiteSpace(
                        graphProfile.Id) ||
                    !string.Equals(
                        graphProfile.Id,
                        objectId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning(
                        "Microsoft Graph profile ID did not match " +
                        "the validated Entra object ID.");

                    return Unauthorized(
                        new
                        {
                            message =
                                "The Microsoft profile did not match " +
                                "the authenticated identity."
                        });
                }

                var employeeId =
                    graphProfile.EmployeeId?
                        .Trim();

                if (string.IsNullOrWhiteSpace(
                    employeeId))
                {
                    _logger.LogWarning(
                        "Microsoft Graph did not return an employee ID " +
                        "for Entra object {EntraObjectId}.",
                        objectId);

                    return Unauthorized(
                        new
                        {
                            message =
                                "Your Microsoft account does not have " +
                                "an employee ID."
                        });
                }

                // --------------------------------------------
                // Prefer authoritative Graph profile values.
                //
                // Graph Mail is the primary email.
                // UPN and token email are fallbacks.
                // --------------------------------------------
                var email =
                    graphProfile.Mail?
                        .Trim()
                    ?? graphProfile.UserPrincipalName?
                        .Trim()
                    ?? tokenEmail.Trim();

                var displayName =
                    graphProfile.DisplayName?
                        .Trim()
                    ?? tokenDisplayName?
                        .Trim();

                var firstName =
                    graphProfile.GivenName?
                        .Trim()
                    ?? tokenFirstName?
                        .Trim();

                var lastName =
                    graphProfile.Surname?
                        .Trim()
                    ?? tokenLastName?
                        .Trim();

                if (string.IsNullOrWhiteSpace(
                    email))
                {
                    _logger.LogWarning(
                        "Microsoft Graph and the Entra token did not " +
                        "provide an email address for Entra object " +
                        "{EntraObjectId}.",
                        objectId);

                    return Unauthorized(
                        new
                        {
                            message =
                                "Your Microsoft identity does not have " +
                                "an email address."
                        });
                }

                var request =
                    new SsoLoginRequest
                    {
                        Email =
                            graphProfile?.Mail
                            ?? graphProfile?.UserPrincipalName
                            ?? email,

                        DisplayName =
                            graphProfile?.DisplayName
                            ?? displayName,

                        FirstName =
                            graphProfile?.GivenName
                            ?? firstName,

                        LastName =
                            graphProfile?.Surname
                            ?? lastName,

                        EmployeeId =
                            employeeId,

                        EntraObjectId =
                            objectId,

                        EntraTenantId =
                            tenantId
                    };

                var response =
                    await _authService
                        .SsoLogin(
                            request);

                if (response.StatusCode == 0)
                {
                    return Unauthorized(
                        new
                        {
                            message =
                                response.Message
                        });
                }

                return Ok(
                    new
                    {
                        message =
                            response.Message,

                        token =
                            response.Token,

                        user =
                            response.User
                    });
            }
            catch (OperationCanceledException)
                when (HttpContext.RequestAborted
                    .IsCancellationRequested)
            {
                _logger.LogInformation(
                    "SSO login request was cancelled.");

                return new EmptyResult();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "SSO login failed.");

                return StatusCode(
                    StatusCodes
                        .Status500InternalServerError,
                    new
                    {
                        message =
                            "Internal server error"
                    });
            }
        }

    }
}
