using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Options;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Options;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace AutomationAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly IUserRepository _userRepository;
        private readonly IActivityLogService _auditLog;
        private readonly ILogger<UsersController> _logger;
        private readonly ILocalStorage _localStorage;
        private readonly IS3Storage _s3Storage;
        private readonly IDocumentRepository _documentRepository;
        private readonly S3Options _s3Options;
        private readonly IConfiguration _configuration;

        public UsersController(
            IUserRepository userRepository,
            IActivityLogService auditLog,
            ILogger<UsersController> logger,
            IS3Storage s3Storage,
            ILocalStorage localStorage,
            IDocumentRepository documentRepository,
            IOptions<S3Options> s3Options,
            IConfiguration configuration)
        {
            _userRepository = userRepository;
            _auditLog = auditLog;
            _logger = logger;
            _localStorage = localStorage;
            _s3Storage = s3Storage;
            _documentRepository = documentRepository;
            _s3Options = s3Options.Value;
            _configuration = configuration;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllUsers()
        {
            try
            {
                var users = await _userRepository.GetAllUsersAsync();
                return Ok(users);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching users");
                return StatusCode(500, "An error occurred while fetching users.");
            }
        }

        [HttpGet("new")]
        public async Task<IActionResult> GetAllUsersNew()
        {
            try
            {
                var users = await _userRepository.GetAllUsersNewAsync();
                return Ok(users);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching users");
                return StatusCode(500, "An error occurred while fetching users.");
            }
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetUserByIdNew(Guid id)
        {
            try
            {
                var user = await _userRepository.GetUserByIdNewAsync(id);
                if (user == null)
                    return NotFound();

                if (user.PhotoDocumentId.HasValue)
                {
                    user.PhotoUrl =
                        $"/api/users/{user.UserId}/photonew";
                }

                return Ok(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error fetching user with ID {id}");
                return StatusCode(500, "An error occurred while fetching the user.");
            }
        }



        [HttpGet("{id:guid}/photonew")]
        public async Task<IActionResult> GetPhotoNew(Guid id)
        {
            try
            {
                var user =
                    await _userRepository.GetUserByIdNewAsync(id);

                if (user == null)
                {
                    return NotFound(new
                    {
                        message = "User was not found."
                    });
                }

                // A missing profile photo is a valid state.
                if (!user.PhotoDocumentId.HasValue)
                {
                    return NoContent();
                }

                var document =
                    await _documentRepository.GetByIdAsync(
                        user.PhotoDocumentId.Value);

                // The user exists, but the referenced photo document
                // is no longer available. Treat it as no photo.
                if (document == null)
                {
                    _logger.LogWarning(
                        "Photo document {PhotoDocumentId} was not found for user {UserId}",
                        user.PhotoDocumentId.Value,
                        id);

                    return NoContent();
                }

                var photoBytes = await DownloadProfilePhotoAsync(document);

                if(photoBytes == null ||
                    photoBytes.Length == 0)
                {
                    _logger.LogWarning(
                        "Photo content was empty for document {PhotoDocumentId} and user {UserId}",
                        user.PhotoDocumentId.Value,
                        id);

                    return NoContent();
                }

                return File(
                    photoBytes,
                    GetContentType(document.OriginalFileName));
            }
            catch (OperationCanceledException)
                when (HttpContext.RequestAborted.IsCancellationRequested)
            {
                _logger.LogInformation(
                    "Photo request was cancelled for user {UserId}",
                    id);

                return new EmptyResult();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error retrieving photo for user {UserId}",
                    id);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        message =
                            "An error occurred while retrieving the user photo."
                    });
            }
        }


        private static string GetContentType(
            string fileName)
        {
            return Path.GetExtension(fileName)
                .ToLowerInvariant() switch
            {
                ".jpg" => "image/jpeg",
                ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                _ => "application/octet-stream"
            };
        }

        [HttpPost]
        public async Task<IActionResult> CreateUser(
            [FromBody] Users user)
        {
            try
            {
                if (user == null)
                {
                    return BadRequest(new
                    {
                        message = "User information is required."
                    });
                }

                if (string.IsNullOrWhiteSpace(user.UserName))
                {
                    return BadRequest(new
                    {
                        message = "Username is required."
                    });
                }

                if (string.IsNullOrWhiteSpace(user.Email))
                {
                    return BadRequest(new
                    {
                        message = "Email address is required."
                    });
                }

                if (user.RoleIds == null ||
                    user.RoleIds.Count == 0)
                {
                    return BadRequest(new
                    {
                        message =
                            "At least one role must be selected."
                    });
                }

                var exists =
                    await _userRepository.UserExistsAsync(
                        user.UserName.Trim(),
                        user.Email.Trim());

                if (exists)
                {
                    return BadRequest(new
                    {
                        message =
                            "A user with the same username or email already exists."
                    });
                }

                var userId =
                    await _userRepository.CreateUserAsync(user);

                return Ok(userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error creating user");

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        message =
                            "An error occurred while creating the user."
                    });
            }
        }

        [HttpPut]
        public async Task<IActionResult> UpdateUser(
            [FromBody] Users user)
        {
            try
            {
                if (user == null)
                {
                    return BadRequest(new
                    {
                        message =
                            "A valid user is required."
                    });
                }

                if (string.IsNullOrWhiteSpace(user.UserName))
                {
                    return BadRequest(new
                    {
                        message = "Username is required."
                    });
                }

                if (user.RoleIds == null ||
                    user.RoleIds.Count == 0)
                {
                    return BadRequest(new
                    {
                        message =
                            "At least one role must be selected."
                    });
                }

                var userIdClaim = User.FindFirst("UserGuid")?.Value;

                if (!Guid.TryParse(userIdClaim, out var currentUserId))
                {
                    return Unauthorized();
                }

                if (currentUserId == user.UserId && !user.IsApproved)
                {
                    return BadRequest(new
                    {
                        message = "You cannot deactivate your own account."
                    });
                }

                await _userRepository.UpdateUserAsync(user);

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(
                    ex,
                    "User update rejected for user {UserId}",
                    user?.UserId);

                return BadRequest(new
                {
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error updating user {UserId}",
                    user?.UserId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        message =
                            "An error occurred while updating the user."
                    });
            }
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> DeleteUser(Guid id)
        {
            try
            {
                var userIdClaim = User.FindFirst("UserGuid")?.Value;

                if (!Guid.TryParse(userIdClaim, out var currentUserId))
                {
                    return Unauthorized();
                }

                if (currentUserId == id)
                {
                    return BadRequest(new
                    {
                        message = "You cannot delete your own account."
                    });
                }

                var existing = await _userRepository.GetUserByIdNewAsync(id);

                if (existing == null)
                {
                    return NotFound(new
                    {
                        message = "User was not found."
                    });
                }

                await _userRepository.DeleteUserAsync(id);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error deleting user {UserId}",
                    id);

                return StatusCode(500, new
                {
                    message = "An error occurred while deleting the user."
                });
            }
        }

        [HttpPost("me/profile")]
        public async Task<IActionResult> UpdateOwnProfile([FromForm] UpdateOwnProfileRequest request)
        {
            try
            {
                int? photoDocumentId = null;

                var userIdClaim = User.FindFirst("UserGuid")?.Value;

                if (!Guid.TryParse(userIdClaim, out var userId))
                {
                    return Unauthorized();
                }

                if (string.IsNullOrWhiteSpace(request.FirstName))
                {
                    return BadRequest(new
                    {
                        message = "First Name is required."
                    });
                }

                if (string.IsNullOrWhiteSpace(request.LastName))
                {
                    return BadRequest(new
                    {
                        message = "Last Name is required."
                    });
                }

                var firstName = request.FirstName.Trim();
                var lastName = request.LastName.Trim();
                var phoneNumber = request.PhoneNumber?.Trim();

                if (firstName.Length > 100)
                {
                    return BadRequest(new
                    {
                        message = "First Name cannot exceed 100 characters."
                    });
                }

                if (lastName.Length > 100)
                {
                    return BadRequest(new
                    {
                        message = "Last Name cannot exceed 100 characters."
                    });
                }

                if (!string.IsNullOrWhiteSpace(phoneNumber) &&
                    !Regex.IsMatch(
                        phoneNumber,
                        @"^\d{3}-\d{3}-\d{4}$"))
                {
                    return BadRequest(new
                    {
                        message =
                            "Phone Number must be in XXX-XXX-XXXX format."
                    });
                }


                if (request.Photo != null && request.Photo.Length > 0)
                {
                    photoDocumentId = await SaveProfilePhotoAsync(
                        request.Photo,
                        userId);
                }

                await _userRepository.UpdateOwnProfileAsync(
                    userId,
                    photoDocumentId,
                    firstName,
                    lastName,
                    phoneNumber,
                    request.TimeZone);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating own profile");
                return StatusCode(500, "An error occurred while updating your profile.");
            }
        }

        [HttpPost("Filters")]
        public async Task<IActionResult> GetUsers(
            [FromBody] UserFilter filters)
        {
            try
            {
                if (filters == null)
                {
                    return BadRequest(new
                    {
                        message = "User filters are required."
                    });
                }

                var users =
                    await _userRepository.GetFilteredUsersAsync(
                        filters);

                return Ok(users);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error fetching filtered users");

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        message =
                            "An error occurred while fetching filtered users."
                    });
            }
        }

        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword(
            [FromBody] ChangePasswordRequest request)
        {
            try
            {
                var userIdClaim =
                    User.FindFirst("UserGuid")?.Value;

                if (!Guid.TryParse(
                    userIdClaim,
                    out var userId))
                {
                    return Unauthorized(new
                    {
                        message =
                            "The authenticated user could not be identified."
                    });
                }

                if (request == null ||
                    string.IsNullOrWhiteSpace(
                        request.OldPassword) ||
                    string.IsNullOrWhiteSpace(
                        request.NewPassword))
                {
                    return BadRequest(new
                    {
                        message =
                            "Current password and new password are required."
                    });
                }

                await _userRepository.ChangePasswordAsync(
                    userId,
                    request);

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Password change rejected: {Message}",
                    ex.Message);

                return BadRequest(new
                {
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error changing password");

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        message =
                            "An error occurred while changing the password."
                    });
            }
        }

        [HttpPost("activate")]
        public async Task<IActionResult> SetUserActiveStatus([FromBody] SetActiveStatusRequest request)
        {
            try
            {
                var userIdClaim = User.FindFirst("UserGuid")?.Value;

                if (!Guid.TryParse(userIdClaim, out var currentUserId))
                {
                    return Unauthorized();
                }

                if (currentUserId == request.UserId && !request.isApproved)
                {
                    return BadRequest(new
                    {
                        message = "You cannot deactivate your own account."
                    });
                }

                await _userRepository.SetUserActiveStatusAsync(
                    request.UserId,
                    request.isApproved);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error updating active status for user {UserId}",
                    request.UserId);

                return StatusCode(500, new
                {
                    message = "An error occurred while updating user status."
                });
            }
        }


        [HttpGet("roles")]
        public async Task<IActionResult> GetUserRolesAsync()
        {
            try
            {
                var userRoles = await _userRepository.GetUserRolesAsync();
                return Ok(userRoles);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching user roles");
                return StatusCode(500, "An error occurred while fetching user roles.");
            }
        }

        [HttpGet("status")]
        public async Task<IActionResult> GetUserStatusAsync()
        {
            try
            {
                var status = await _userRepository.GetUserStatusesAsync();
                return Ok(status);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching user status.");
                return StatusCode(500, "An error occurred while fetching user status.");
            }
        }

        [HttpGet("timezones")]
        public async Task<IActionResult> GetTimeZonesAsync()
        {
            try
            {
                var zones = await _userRepository.GetTimeZonesAsync();
                return Ok(zones);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching time zones.");
                return StatusCode(500, "An error occurred while fetching time zones.");
            }
        }

        [HttpGet("priorities")]
        public async Task<IActionResult> GetPriorityStatusAsync()
        {
            try
            {
                var priorities = await _userRepository.GetPriorityStatusesAsync();
                return Ok(priorities);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching priority status.");
                return StatusCode(500, "An error occurred while fetching priority status.");
            }
        }

        [HttpGet("photo/{documentId:int}")]
        public async Task<IActionResult> GetPhotoByDocumentId(
            int documentId)
        {
            try
            {
                if (documentId <= 0)
                {
                    return BadRequest(new
                    {
                        message = "A valid document ID is required."
                    });
                }

                var document =
                    await _documentRepository.GetByIdAsync(
                        documentId);

                if (document == null)
                {
                    return NoContent();
                }

                var result =
                    await _s3Storage.DownloadBytesAsync(
                        key: document.StoragePath,
                        versionId: document.VersionId,
                        bucketOverride: document.BucketName,
                        ct: HttpContext.RequestAborted);

                if (result.Data == null ||
                    result.Data.Length == 0)
                {
                    _logger.LogWarning(
                        "Photo content was empty for document {DocumentId}",
                        documentId);

                    return NoContent();
                }

                return File(
                    result.Data,
                    GetContentType(
                        document.OriginalFileName));
            }
            catch (OperationCanceledException)
                when (HttpContext.RequestAborted.IsCancellationRequested)
            {
                _logger.LogInformation(
                    "Photo request was cancelled for document {DocumentId}",
                    documentId);

                return new EmptyResult();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error retrieving photo document {DocumentId}",
                    documentId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        message =
                            "An error occurred while retrieving the photo."
                    });
            }
        }


        private async Task<int> SaveProfilePhotoAsync(
            IFormFile file,
            Guid userId)
        {
            string sha256Hash;

            using (var sha256 = SHA256.Create())
            await using (var stream = file.OpenReadStream())
            {
                var hashBytes = await sha256.ComputeHashAsync(
                    stream,
                    HttpContext.RequestAborted);

                sha256Hash = Convert.ToHexString(hashBytes);
            }

            var fileName =
                $"{Guid.NewGuid():N}_{Path.GetFileName(file.FileName)}";

            var prefix = _s3Options.SubBucketNameUserPhoto;

            if (string.IsNullOrWhiteSpace(prefix))
            {
                throw new InvalidOperationException(
                    "S3:SubBucketNameUserPhoto is not configured.");
            }

            var objectKey =
                $"{prefix.Trim('/')}/{fileName}";

            string storagePath;
            string storageProvider;
            string bucketName;

            await using (var uploadStream = file.OpenReadStream())
            {
                if (_s3Options.Enabled)
                {
                    if (string.IsNullOrWhiteSpace(_s3Options.BucketName))
                    {
                        throw new InvalidOperationException(
                            "S3:BucketName is not configured.");
                    }

                    storagePath = await _s3Storage.UploadStreamAsync(
                        uploadStream,
                        objectKey,
                        file.ContentType,
                        null,
                        HttpContext.RequestAborted);

                    storageProvider = "S3";
                    bucketName = _s3Options.BucketName;
                }
                else
                {
                    storagePath = await _localStorage.UploadStreamAsync(
                        uploadStream,
                        objectKey,
                        HttpContext.RequestAborted);

                    storageProvider = "Local";
                    bucketName = "Local";
                }
            }

            return await _documentRepository.InsertAsync(
                new CreateDocumentRequest
                {
                    DocumentTypeId = 2,
                    OriginalFileName = fileName,
                    ContentTypeId = 2,
                    FileExtension = Path.GetExtension(fileName),
                    FileSizeBytes = file.Length,
                    StorageProvider = storageProvider,
                    BucketName = bucketName,
                    StoragePath = storagePath,
                    VersionId = null,
                    Sha256Hash = sha256Hash,
                    UploadStatusId = 1,
                    CreatedBy = userId
                });
        }

        [HttpPost("upload-photo")]
        public async Task<IActionResult> UploadPhoto(
            [FromForm] UploadPhotoRequest request)
        {
            try
            {
                var file = request.File;

                var userIdClaim = User.FindFirst("UserGuid")?.Value;

                if (string.IsNullOrWhiteSpace(userIdClaim))
                    return Unauthorized();

                if (file == null || file.Length == 0)
                {
                    return BadRequest("No file provided.");
                }

                if (!Guid.TryParse(userIdClaim, out var userId))
                {
                    return Unauthorized();
                }

                var documentId = await SaveProfilePhotoAsync(
                    file,
                    userId);

                return Ok(new
                {
                    documentId,
                    photoUrl = $"/api/users/photo/{documentId}"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading photo");
                return StatusCode(500);
            }
        }

        private async Task<byte[]?> DownloadProfilePhotoAsync(
            DocumentRecord document)
        {
            if (string.Equals(
                document.StorageProvider,
                "S3",
                StringComparison.OrdinalIgnoreCase))
            {
                var result = await _s3Storage.DownloadBytesAsync(
                    key: document.StoragePath,
                    versionId: document.VersionId,
                    bucketOverride: document.BucketName,
                    ct: HttpContext.RequestAborted);

                return result.Data;
            }

            if (string.Equals(
                document.StorageProvider,
                "Local",
                StringComparison.OrdinalIgnoreCase))
            {
                return await _localStorage.DownloadBytesAsync(
                    document.StoragePath,
                    HttpContext.RequestAborted);
            }

            throw new InvalidOperationException(
                $"Unsupported storage provider: {document.StorageProvider}");
        }


    }
}
