using AutomationAPI.Controllers;
using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace AutomationAPI.Repositories
{
    public class AuthService : IAuthService
    {
        private readonly IConfiguration _configuration;
        private readonly IUserRepository _userRepository;
        private readonly ILogger<AuthService> _logger;
        private readonly PasswordHasher<User> _passwordHasher = new PasswordHasher<User>();

        public AuthService(
            IConfiguration configuration,
            IUserRepository userRepository,
            ILogger<AuthService> logger)
        {
            _configuration = configuration;
            _userRepository = userRepository;
            _logger = logger;
        }

        public async Task<AuthResponse> Login(LoginModel model)
        {
            try
            {
                // Validate user credentials
                var user = await _userRepository.GetUserByUsernameAsync(model.Username);

                // Check if user exists
                if (user == null)
                {
                    return new AuthResponse { StatusCode = 0, Message = "Invalid username or password" };
                }

                // Check if the user is active
                if (user.Status != 1)
                {
                    return new AuthResponse { StatusCode = 0, Message = "User is inactive" };
                }

                bool isPasswordValid = false;

                // ✅ NEW USERS (BCrypt)
                if (!string.IsNullOrEmpty(user.PasswordHash))
                {
                    isPasswordValid = BCrypt.Net.BCrypt.Verify(
                        model.Password,
                        user.PasswordHash
                    );
                }

                if (!isPasswordValid)
                {
                    return new AuthResponse
                    {
                        StatusCode = 0,
                        Message = "Invalid username or password"
                    };
                }

                await _userRepository.UpdateLastLoginAsync(user.UserId);

                // Create the claims for the JWT token
                var authClaims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                    new Claim(ClaimTypes.Name, user.UserName),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                    new Claim(ClaimTypes.Role, user.RoleName),
                    new Claim("UserGuid", user.UserId.ToString())
                };

                // Generate the token
                var token = GenerateToken(authClaims);

                // Return successful response with user and token
                return new AuthResponse { StatusCode = 1, Message = "Login successful", User = user, Token = token };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Login failed for user {Username}", model.Username);
                return new AuthResponse { StatusCode = 0, Message = "An error occurred during login" };
            }
        }


        private string GenerateToken(IEnumerable<Claim> claims)
        {
            //To DO Expire token should be changed
            var secretKey = _configuration["JWTKey:Secret"] ?? throw new InvalidOperationException("JWT secret key not configured.");

            var authSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var _TokenExpiryTimeInHour = Convert.ToInt64(_configuration["JWTKey:TokenExpiryTimeInHour"]);
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Issuer = _configuration["JWTKey:ValidIssuer"],
                Audience = _configuration["JWTKey:ValidAudience"],
                Expires = DateTime.UtcNow.AddHours(_TokenExpiryTimeInHour),
                //Expires = DateTime.UtcNow.AddMinutes(1),
                SigningCredentials = new SigningCredentials(authSigningKey, SecurityAlgorithms.HmacSha256),
                Subject = new ClaimsIdentity(claims)
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }


        public async Task<bool> Register(RegistrationModel model)
        {

            if (string.IsNullOrWhiteSpace(model.Username) ||
                string.IsNullOrWhiteSpace(model.Email) ||
                string.IsNullOrWhiteSpace(model.Password) ||
                string.IsNullOrWhiteSpace(model.ConfirmPassword))
                throw new ArgumentException("All fields are required.");

            if (model.Password != model.ConfirmPassword)
                throw new ArgumentException("Passwords do not match.");

            if (!IsValidPassword(model.Password))
                throw new ArgumentException("Password does not meet complexity requirements.");

            var users = await _userRepository.GetAllUsersAsync();
            if (users.Any(u => u.UserName.Equals(model.Username, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("Username already exists.");

            if (users.Any(u => u.Email.Equals(model.Email, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("Email already registered.");

            string salt = BCrypt.Net.BCrypt.GenerateSalt();
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(model.Password, salt);
            model.PasswordHash = passwordHash;
            model.PasswordSalt = salt;

            var userId = await _userRepository.RegisterUserAsync(model);

            return userId > 0;
        }

        private bool IsValidPassword(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
                return false;

            if (password.Length < 8)
                return false;

            var hasUpper = Regex.IsMatch(password, "[A-Z]");
            var hasLower = Regex.IsMatch(password, "[a-z]");
            var hasDigit = Regex.IsMatch(password, "[0-9]");
            var hasSpecial = Regex.IsMatch(password, "[^a-zA-Z0-9]");

            return hasUpper && hasLower && hasDigit && hasSpecial;
        }

        public async Task<AuthResponse> SsoLogin(
            SsoLoginRequest model)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(model.Email) ||
                    string.IsNullOrWhiteSpace(model.EntraObjectId) ||
                    string.IsNullOrWhiteSpace(model.EntraTenantId))
                {
                    return new AuthResponse
                    {
                        StatusCode = 0,
                        Message =
                            "Microsoft identity is missing required information."
                    };
                }

                model.Email =
                    model.Email
                        .Trim()
                        .ToLowerInvariant();

                // ------------------------------------------------
                // 1. First try the durable Entra identity.
                // ------------------------------------------------
                var user =
                    await _userRepository
                        .GetUserByEntraIdentityAsync(
                            model.EntraObjectId,
                            model.EntraTenantId);

                if (user == null)
                {
                    // ------------------------------------------------
                    // 2. No Entra link yet.
                    // Try to locate an existing portal account using
                    // the verified email from the Entra token.
                    // ------------------------------------------------
                    user =
                        await _userRepository
                            .GetUserDetailsByEmailAsync(
                                model.Email);

                    if (user != null)
                    {
                        await _userRepository
                            .LinkEntraIdentityAsync(
                                user.UserId,
                                model.EntraObjectId,
                                model.EntraTenantId);

                        _logger.LogInformation(
                            "Linked portal user {UserId} to Entra object {EntraObjectId}.",
                            user.UserId,
                            model.EntraObjectId);
                    }
                    else
                    {
                        // ------------------------------------------------
                        // 3. Completely new SSO user.
                        // Provision the portal account.
                        // ------------------------------------------------
                        var userId =
                            await _userRepository
                                .CreateSsoUserAsync(model);

                        _logger.LogInformation(
                            "Created portal user {UserId} from Entra object {EntraObjectId}.",
                            userId,
                            model.EntraObjectId);

                        user =
                            await _userRepository
                                .GetUserByEntraIdentityAsync(
                                    model.EntraObjectId,
                                    model.EntraTenantId);

                        if (user == null)
                        {
                            _logger.LogError(
                                "SSO user {UserId} was created but could not be reloaded.",
                                userId);

                            return new AuthResponse
                            {
                                StatusCode = 0,
                                Message =
                                    "The portal account was created but could not be loaded."
                            };
                        }
                    }
                }

                // ------------------------------------------------
                // 4. Synchronize trusted Entra profile information.
                //
                // oid + tid remain the durable identity.
                //
                // Email/name are profile attributes and can change
                // over time, so refresh them from the validated
                // Entra identity during successful SSO.
                // ------------------------------------------------
                var resolvedUserId =
                    user.UserId;

                await _userRepository
                    .SyncEntraProfileAsync(
                        resolvedUserId,
                        model.EmployeeId,
                        model.Email,
                        model.FirstName,
                        model.LastName);

                // ------------------------------------------------
                // 5. Reload the portal user after synchronization.
                //
                // This ensures:
                // - Angular receives the current email/name.
                // - Portal JWT contains the current email.
                // - Existing portal authorization remains intact.
                // ------------------------------------------------
                user =
                    await _userRepository
                        .GetUserByEntraIdentityAsync(
                            model.EntraObjectId,
                            model.EntraTenantId);

                if (user == null)
                {
                    _logger.LogError(
                        "SSO user {UserId} was synchronized but could not be reloaded.",
                        resolvedUserId);

                    return new AuthResponse
                    {
                        StatusCode = 0,
                        Message =
                            "Your portal profile was synchronized but could not be loaded."
                    };
                }

                // ------------------------------------------------
                // 6. Portal authorization checks.
                // Entra authentication does NOT bypass these.
                // ------------------------------------------------
                if (user.Status != 1)
                {
                    return new AuthResponse
                    {
                        StatusCode = 0,
                        Message = "User is inactive."
                    };
                }

                if (!user.IsApproved)
                {
                    return new AuthResponse
                    {
                        StatusCode = 0,
                        Message = "User is not approved."
                    };
                }

                if (user.IsLockedOut)
                {
                    return new AuthResponse
                    {
                        StatusCode = 0,
                        Message =
                            "User account is locked."
                    };
                }

                if (string.IsNullOrWhiteSpace(
                    user.RoleName))
                {
                    _logger.LogWarning(
                        "SSO user {UserId} does not have an assigned role.",
                        user.UserId);

                    return new AuthResponse
                    {
                        StatusCode = 0,
                        Message =
                            "Your portal account does not have an assigned role."
                    };
                }

                // ------------------------------------------------
                // 7. Record successful login.
                // ------------------------------------------------
                await _userRepository
                    .UpdateLastLoginAsync(
                        user.UserId);

                // ------------------------------------------------
                // 8. Generate the normal Automation Portal JWT.
                // ------------------------------------------------
                var authClaims =
                    new List<Claim>
                    {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    user.UserId.ToString()),

                new Claim(
                    ClaimTypes.Name,
                    user.UserName),

                new Claim(
                    ClaimTypes.Email,
                    user.Email),

                new Claim(
                    ClaimTypes.Role,
                    user.RoleName),

                new Claim(
                    JwtRegisteredClaimNames.Jti,
                    Guid.NewGuid().ToString()),

                new Claim(
                    "UserGuid",
                    user.UserId.ToString()),

                new Claim(
                    "AuthenticationMethod",
                    "EntraSso"),

                new Claim(
                    "EntraObjectId",
                    model.EntraObjectId),

                new Claim(
                    "EntraTenantId",
                    model.EntraTenantId)
                    };

                var token =
                    GenerateToken(
                        authClaims);

                return new AuthResponse
                {
                    StatusCode = 1,
                    Message =
                        "SSO login successful",
                    User = user,
                    Token = token
                };
            }
            catch (SqlException ex)
                when (
                    ex.Number == 2601 ||
                    ex.Number == 2627)
            {
                _logger.LogWarning(
                    ex,
                    "Duplicate portal or Entra identity detected during SSO login.");

                return new AuthResponse
                {
                    StatusCode = 0,
                    Message =
                        "This Microsoft identity or email is already linked to another account."
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "SSO login failed for Entra object {EntraObjectId}.",
                    model.EntraObjectId);

                return new AuthResponse
                {
                    StatusCode = 0,
                    Message =
                        "An error occurred during SSO login."
                };
            }
        }

    }
}
