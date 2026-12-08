using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.SQL;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Reflection;
using System.Reflection.PortableExecutable;
using System.Text.Json;

namespace AutomationAPI.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly SqlDataAccessHelper _sqlDataAccessHelper;

        public UserRepository(SqlDataAccessHelper sqlDataAccessHelper)
        {
            _sqlDataAccessHelper = sqlDataAccessHelper;
        }

        public async Task<IEnumerable<Users>> GetAllUsersNewAsync()
        {
            try
            {
                var parameters = new SqlParameter[] { };

                return await _sqlDataAccessHelper.ExecuteReaderAsync(
                    SqlDbConstants.GetAllUsersNew,
                    parameters,
                    reader => new Users
                    {
                        UserId = reader.GetGuid(reader.GetOrdinal("UserId")),

                        UserName = reader.GetString(reader.GetOrdinal("UserName")),

                        FullName = reader.IsDBNull(reader.GetOrdinal("FullName"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("FullName")),

                        FirstName = reader.IsDBNull(reader.GetOrdinal("FirstName"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("FirstName")),

                        LastName = reader.IsDBNull(reader.GetOrdinal("LastName"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("LastName")),

                        Email = reader.IsDBNull(reader.GetOrdinal("Email"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("Email")),

                        PhotoDocumentId = reader.IsDBNull(reader.GetOrdinal("PhotoDocumentId"))
                            ? null
                            : reader.GetInt32(reader.GetOrdinal("PhotoDocumentId")),

                        RoleId = reader.IsDBNull(reader.GetOrdinal("RoleId"))
                            ? null
                            : reader.GetGuid(reader.GetOrdinal("RoleId")),

                        RoleName = reader.IsDBNull(reader.GetOrdinal("RoleName"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("RoleName")),

                        IsApproved = reader.IsDBNull(reader.GetOrdinal("IsApproved"))
                            ? false
                            : reader.GetBoolean(reader.GetOrdinal("IsApproved")),

                        IsLockedOut = reader.IsDBNull(reader.GetOrdinal("IsLockedOut"))
                            ? false
                            : reader.GetBoolean(reader.GetOrdinal("IsLockedOut")),

                        PriorityId = reader.IsDBNull(reader.GetOrdinal("Priority"))
                            ? null
                            : reader.GetInt32(reader.GetOrdinal("Priority")),

                        PriorityName = reader.IsDBNull(reader.GetOrdinal("PriorityName"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("PriorityName")),

                        LastLoginDate = reader.IsDBNull(reader.GetOrdinal("LastLoginDate"))
                            ? null
                            : reader.GetDateTime(reader.GetOrdinal("LastLoginDate")),

                        TimeZoneId = reader.IsDBNull(reader.GetOrdinal("TimeZoneId"))
                            ? null
                            : reader.GetInt32(reader.GetOrdinal("TimeZoneId")),

                        TimeZoneName = reader.IsDBNull(reader.GetOrdinal("TimeZoneName"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("TimeZoneName")),

                        Status = reader.IsDBNull(reader.GetOrdinal("Status"))
                            ? null
                            : reader.GetInt32(reader.GetOrdinal("Status")),

                        StatusName = reader.IsDBNull(reader.GetOrdinal("StatusName"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("StatusName")),

                        PhoneNumber = reader.IsDBNull(reader.GetOrdinal("PhoneNumber"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("PhoneNumber")),

                        TwoFactorEnabled = reader.IsDBNull(reader.GetOrdinal("TwoFactorEnabled"))
                            ? false
                            : reader.GetBoolean(reader.GetOrdinal("TwoFactorEnabled")),

                        TeamsProjects = reader.IsDBNull(reader.GetOrdinal("TeamsProjects"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("TeamsProjects"))
                    });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetAllUsersAsync: {ex.Message}");
                throw;
            }
        }

        public async Task<IEnumerable<Users>> GetAllUsersAsync()
        {
            try
            {
                var parameters = new SqlParameter[] { };

                return await _sqlDataAccessHelper.ExecuteReaderAsync(SqlDbConstants.GetAllUsers, parameters, reader => new Users
                {
                    UserId = reader.GetGuid(reader.GetOrdinal("UserID")),
                    UserName = reader.GetString(reader.GetOrdinal("UserName")),
                    FirstName = reader.IsDBNull(reader.GetOrdinal("FirstName"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("FirstName")),
                    LastName = reader.IsDBNull(reader.GetOrdinal("LastName"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("LastName")),
                    Email = reader.GetString(reader.GetOrdinal("Email")),
                    PhotoDocumentId =
                        reader.IsDBNull(reader.GetOrdinal("PhotoDocumentId"))
                            ? null
                            : reader.GetInt32(reader.GetOrdinal("PhotoDocumentId")),
                    RoleName = reader.GetString(reader.GetOrdinal("RoleName")),
                    RoleId = reader.GetGuid(reader.GetOrdinal("RoleID")),
                    PriorityId = reader.IsDBNull(reader.GetOrdinal("Priority"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("Priority")),
                    PriorityName = reader.IsDBNull(reader.GetOrdinal("PriorityName"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("PriorityName")),
                    LastLoginDate = reader.IsDBNull(reader.GetOrdinal("LastLoginDate"))
                        ? (DateTime?)null
                        : reader.GetDateTime(reader.GetOrdinal("LastLoginDate")),
                    TimeZoneId = reader.IsDBNull(reader.GetOrdinal("TimeZoneId"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("TimeZoneId")),
                    TimeZoneName = reader.IsDBNull(reader.GetOrdinal("TimeZoneName"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("TimeZoneName")),
                    Status = reader.IsDBNull(reader.GetOrdinal("Status"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("Status")),
                    StatusName = reader.IsDBNull(reader.GetOrdinal("StatusName"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("StatusName")),
                    PhoneNumber = reader.IsDBNull(reader.GetOrdinal("PhoneNumber"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("PhoneNumber")),
                    TwoFactorEnabled = reader.IsDBNull(reader.GetOrdinal("TwoFactorEnabled"))
                        ? false
                        : reader.GetBoolean(reader.GetOrdinal("TwoFactorEnabled")),
                    TeamsProjects = reader.IsDBNull(reader.GetOrdinal("TeamsProjects"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("TeamsProjects")),

                });
            }
            catch (Exception ex)
            {
                // Log the exception (you can use any logging framework you prefer)
                Console.WriteLine($"Error in GetAllUsersAsync: {ex.Message}");
                throw; // Re-throw the exception after logging it
            }

        }

        public string GetPhotoBase64(byte[] photoBytes)
        {
            return $"data:{GetImageMimeType(photoBytes)};base64,{Convert.ToBase64String(photoBytes)}";
        }

        // Sniffs the actual image format from its magic bytes instead of assuming PNG -
        // uploads from AddEditUserComponent/Settings' Edit Profile are typically JPEG
        // (browser file picker output), so hardcoding "image/png" mislabeled almost every
        // photo. Most browsers still render mislabeled data: URIs via content sniffing, but
        // it's not guaranteed, so this fixes it properly. Defaults to PNG if unrecognized.
        private static string GetImageMimeType(byte[] bytes)
        {
            if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
                return "image/jpeg";

            if (bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
                return "image/png";

            if (bytes.Length >= 6 && bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x38)
                return "image/gif";

            if (bytes.Length >= 12 && bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50)
                return "image/webp";

            return "image/png";
        }

        public async Task<Users?> GetUserByIdNewAsync(Guid userId)
        {
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@UserId", userId)
            };

            var users = await _sqlDataAccessHelper.ExecuteReaderAsync(
                SqlDbConstants.GetUserByIdNew,
                parameters,
                reader => new Users
                {
                    UserId = reader.GetGuid(reader.GetOrdinal("UserId")),

                    UserName = reader.GetString(reader.GetOrdinal("UserName")),

                    FirstName = reader.IsDBNull(reader.GetOrdinal("FirstName"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("FirstName")),

                    LastName = reader.IsDBNull(reader.GetOrdinal("LastName"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("LastName")),

                    Email = reader.IsDBNull(reader.GetOrdinal("Email"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("Email")),

                    RoleId =
                        reader.IsDBNull(
                            reader.GetOrdinal("RoleId"))
                            ? null
                            : reader.GetGuid(
                                reader.GetOrdinal("RoleId")),

                    RoleIds =
                        reader.IsDBNull(
                            reader.GetOrdinal("RoleIdsJson"))
                            ? []
                            : JsonSerializer.Deserialize<List<Guid>>(
                                reader.GetString(
                                    reader.GetOrdinal("RoleIdsJson"))
                              ) ?? [],

                    RoleName = reader.IsDBNull(reader.GetOrdinal("RoleName"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("RoleName")),

                    IsApproved = reader.IsDBNull(reader.GetOrdinal("IsApproved"))
                        ? false
                        : reader.GetBoolean(reader.GetOrdinal("IsApproved")),

                    IsLockedOut = reader.IsDBNull(reader.GetOrdinal("IsLockedOut"))
                        ? false
                        : reader.GetBoolean(reader.GetOrdinal("IsLockedOut")),

                    PriorityId = reader.IsDBNull(reader.GetOrdinal("Priority"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("Priority")),

                    PriorityName = reader.IsDBNull(reader.GetOrdinal("PriorityName"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("PriorityName")),

                    LastLoginDate = reader.IsDBNull(reader.GetOrdinal("LastLoginDate"))
                        ? null
                        : reader.GetDateTime(reader.GetOrdinal("LastLoginDate")),

                    TimeZoneId = reader.IsDBNull(reader.GetOrdinal("TimeZoneId"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("TimeZoneId")),

                    TimeZoneName = reader.IsDBNull(reader.GetOrdinal("TimeZoneName"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("TimeZoneName")),

                    Status = reader.IsDBNull(reader.GetOrdinal("Status"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("Status")),

                    StatusName = reader.IsDBNull(reader.GetOrdinal("StatusName"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("StatusName")),

                    PhoneNumber = reader.IsDBNull(reader.GetOrdinal("PhoneNumber"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("PhoneNumber")),

                    TwoFactorEnabled = reader.IsDBNull(reader.GetOrdinal("TwoFactorEnabled"))
                        ? false
                        : reader.GetBoolean(reader.GetOrdinal("TwoFactorEnabled")),

                    TeamsProjects = reader.IsDBNull(reader.GetOrdinal("TeamsProjects"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("TeamsProjects")),

                    PhotoDocumentId = reader.IsDBNull(reader.GetOrdinal("PhotoDocumentId"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("PhotoDocumentId")),

                    CreatedOn = reader.IsDBNull(reader.GetOrdinal("CreatedOn"))
                        ? null
                        : reader.GetDateTime(reader.GetOrdinal("CreatedOn"))
                });

            return users.FirstOrDefault();
        }

        public async Task<Users> GetUserByIdAsync(Guid userId)
        {
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@UserID", userId)
            };

            var users = await _sqlDataAccessHelper.ExecuteReaderAsync(SqlDbConstants.GetUserByIdNew, parameters, reader => new Users
            {
                UserId = reader.GetGuid(reader.GetOrdinal("UserId")),

                UserName = reader.GetString(reader.GetOrdinal("UserName")),

                FirstName = reader.IsDBNull(reader.GetOrdinal("FirstName"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("FirstName")),

                LastName = reader.IsDBNull(reader.GetOrdinal("LastName"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("LastName")),

                Email = reader.IsDBNull(reader.GetOrdinal("Email"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("Email")),

                RoleId = reader.IsDBNull(reader.GetOrdinal("RoleId"))
                        ? null
                        : reader.GetGuid(reader.GetOrdinal("RoleId")),

                RoleName = reader.IsDBNull(reader.GetOrdinal("RoleName"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("RoleName")),

                IsApproved = reader.IsDBNull(reader.GetOrdinal("IsApproved"))
                        ? false
                        : reader.GetBoolean(reader.GetOrdinal("IsApproved")),

                IsLockedOut = reader.IsDBNull(reader.GetOrdinal("IsLockedOut"))
                        ? false
                        : reader.GetBoolean(reader.GetOrdinal("IsLockedOut")),

                PriorityId = reader.IsDBNull(reader.GetOrdinal("Priority"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("Priority")),

                PriorityName = reader.IsDBNull(reader.GetOrdinal("PriorityName"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("PriorityName")),

                LastLoginDate = reader.IsDBNull(reader.GetOrdinal("LastLoginDate"))
                        ? null
                        : reader.GetDateTime(reader.GetOrdinal("LastLoginDate")),

                TimeZoneId = reader.IsDBNull(reader.GetOrdinal("TimeZoneId"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("TimeZoneId")),

                TimeZoneName = reader.IsDBNull(reader.GetOrdinal("TimeZoneName"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("TimeZoneName")),

                Status = reader.IsDBNull(reader.GetOrdinal("Status"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("Status")),

                StatusName = reader.IsDBNull(reader.GetOrdinal("StatusName"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("StatusName")),

                PhoneNumber = reader.IsDBNull(reader.GetOrdinal("PhoneNumber"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("PhoneNumber")),

                TwoFactorEnabled = reader.IsDBNull(reader.GetOrdinal("TwoFactorEnabled"))
                        ? false
                        : reader.GetBoolean(reader.GetOrdinal("TwoFactorEnabled")),

                TeamsProjects = reader.IsDBNull(reader.GetOrdinal("TeamsProjects"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("TeamsProjects")),

                PhotoDocumentId = reader.IsDBNull(reader.GetOrdinal("PhotoDocumentId"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("PhotoDocumentId")),

                CreatedOn = reader.IsDBNull(reader.GetOrdinal("CreatedOn"))
                        ? null
                        : reader.GetDateTime(reader.GetOrdinal("CreatedOn"))
            });

            return users.FirstOrDefault();
        }

        public async Task<bool> UserExistsAsync(
            string userName,
            string email)
        {
            var parameters = new[]
            {
                new SqlParameter("@UserName", userName),
                new SqlParameter("@Email", email)
            };

            var exists =
                await _sqlDataAccessHelper.ExecuteScalarAsync<int>(
                    SqlDbConstants.UserExists,
                    parameters);

            return exists == 1;
        }

        public async Task<Guid> CreateUserAsync(Users user)
        {
            var userId = Guid.NewGuid();

            var passwordSalt = BCrypt.Net.BCrypt.GenerateSalt();
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(user.Password, passwordSalt);

            var parameters = new List<SqlParameter>
            {
                new SqlParameter("@ApplicationId", new Guid(SqlDbConstants.appid)),

                new SqlParameter("@UserId", userId),

                new SqlParameter("@UserName", user.UserName),

                new SqlParameter("@PasswordHash", passwordHash),

                new SqlParameter("@PasswordSalt", passwordSalt),

                new SqlParameter("@FirstName",
                    (object?)user.FirstName ?? DBNull.Value),

                new SqlParameter("@LastName",
                    (object?)user.LastName ?? DBNull.Value),

                new SqlParameter("@Email",
                    (object?)user.Email ?? DBNull.Value),

                new SqlParameter(
                    "@RoleIdsJson",
                    JsonSerializer.Serialize(
                        user.RoleIds ?? []
                    )),

                new SqlParameter("@TwoFactorEnabled", user.TwoFactorEnabled),

                new SqlParameter("@IsApproved", user.IsApproved),

                new SqlParameter("@TeamsProjects",
                    (object?)user.TeamsProjects ?? DBNull.Value),

                new SqlParameter("@TimeZoneId",
                    user.TimeZoneId.HasValue
                        ? user.TimeZoneId.Value
                        : DBNull.Value),

                new SqlParameter("@PhoneNumber",
                    (object?)user.PhoneNumber ?? DBNull.Value),

                new SqlParameter("@Priority",
                    user.PriorityId.HasValue
                        ? user.PriorityId.Value
                        : DBNull.Value),

                new SqlParameter("@Status",
                    user.Status.HasValue
                        ? user.Status.Value
                        : DBNull.Value),

                new SqlParameter("@PhotoDocumentId",
                    user.PhotoDocumentId.HasValue
                        ? user.PhotoDocumentId.Value
                        : DBNull.Value),

                new SqlParameter("@CreatedByUser",
                    user.CreatedBy.HasValue
                        ? user.CreatedBy.Value
                        : DBNull.Value)
            };

            return await _sqlDataAccessHelper.ExecuteScalarAsync<Guid>(
                SqlDbConstants.CreateUser,
                parameters.ToArray());
        }


        public async Task<int> RegisterUserAsync(RegistrationModel model)
        {
            var parameters = new List<SqlParameter>
            {
                    new SqlParameter("@Username", model.Username),
                    new SqlParameter("@Email", model.Email),
                    new SqlParameter("@PasswordHash", model.PasswordHash),
                    new SqlParameter("@PasswordSalt", model.PasswordSalt),
                    new SqlParameter("@UserId", Guid.NewGuid()),
                    new SqlParameter("@ApplicationId", new Guid(SqlDbConstants.appid))
            };

            return await _sqlDataAccessHelper.ExecuteScalarAsync<int>(SqlDbConstants.RegisterUser, parameters.ToArray());
        }

        public async Task UpdateUserAsync(Users user)
        {
            var parameters = new List<SqlParameter>
            {
                new SqlParameter("@UserId", user.UserId),

                new SqlParameter(
                    "@UserName",
                    string.IsNullOrWhiteSpace(user.UserName)
                        ? (object)DBNull.Value
                        : user.UserName),

                new SqlParameter(
                    "@FirstName",
                    string.IsNullOrWhiteSpace(user.FirstName)
                        ? (object)DBNull.Value
                        : user.FirstName),

                new SqlParameter(
                    "@LastName",
                    string.IsNullOrWhiteSpace(user.LastName)
                        ? (object)DBNull.Value
                        : user.LastName),

                new SqlParameter(
                    "@RoleIdsJson",
                    JsonSerializer.Serialize(
                        user.RoleIds ?? []
                    )),

                new SqlParameter(
                    "@PhoneNumber",
                    string.IsNullOrWhiteSpace(user.PhoneNumber)
                        ? (object)DBNull.Value
                        : user.PhoneNumber),

                new SqlParameter(
                    "@Priority",
                    user.PriorityId.HasValue
                        ? user.PriorityId.Value
                        : DBNull.Value),

                new SqlParameter(
                    "@Status",
                    user.Status.HasValue
                        ? user.Status.Value
                        : DBNull.Value),

                new SqlParameter(
                    "@TimeZoneId",
                    user.TimeZoneId.HasValue
                        ? user.TimeZoneId.Value
                        : DBNull.Value),

                new SqlParameter(
                    "@TeamsProjects",
                    string.IsNullOrWhiteSpace(user.TeamsProjects)
                        ? (object)DBNull.Value
                        : user.TeamsProjects),

                new SqlParameter(
                    "@TwoFactorEnabled",
                    user.TwoFactorEnabled),

                new SqlParameter(
                    "@IsApproved",
                    user.IsApproved),

                new SqlParameter(
                    "@PhotoDocumentId",
                    user.PhotoDocumentId.HasValue
                        ? user.PhotoDocumentId.Value
                        : DBNull.Value),

                new SqlParameter(
                    "@ModifiedBy", user.LastModifiedBy)
            };

            await _sqlDataAccessHelper.ExecuteNonQueryAsync(
                SqlDbConstants.UpdateUser,
                parameters.ToArray());
        }

        public async Task UpdateOwnProfileAsync(
            Guid userId,
            int? photoDocumentId,
            string firstName,
            string lastName,
            string? phoneNumber,
            int? timeZone)
        {
            var parameters = new List<SqlParameter>
            {
                new SqlParameter(
                    "@UserId",
                    userId),

                new SqlParameter(
                    "@PhotoDocumentId",
                    photoDocumentId.HasValue
                        ? (object)photoDocumentId.Value
                        : DBNull.Value),

                new SqlParameter(
                    "@FirstName",
                    firstName),

                new SqlParameter(
                    "@LastName",
                    lastName),

                new SqlParameter(
                    "@PhoneNumber",
                    string.IsNullOrWhiteSpace(phoneNumber)
                        ? DBNull.Value
                        : phoneNumber),

                new SqlParameter(
                    "@TimeZone",
                    timeZone.HasValue
                        ? (object)timeZone.Value
                        : DBNull.Value)
            };

            await _sqlDataAccessHelper.ExecuteNonQueryAsync(
                SqlDbConstants.UpdateUserProfile,
                parameters.ToArray());
        }


        public async Task DeleteUserAsync(Guid userId)
        {
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@UserID", userId)
            };

            await _sqlDataAccessHelper.ExecuteScalarAsync<int>(SqlDbConstants.DeleteUser, parameters);
        }

        public async Task<IEnumerable<Users>> GetFilteredUsersAsync(UserFilter filters)
        {
            try
            {
                var parameters = new List<SqlParameter>
                {
                    new SqlParameter("@Search", filters.Search ?? string.Empty),
                    new SqlParameter("@Status", Convert.ToInt32(filters.Status)),
                    new SqlParameter(
                        "@RoleId",
                        string.IsNullOrWhiteSpace(filters.Role)
                            ? DBNull.Value
                            : (object)new Guid(filters.Role)
                    ),
                    new SqlParameter("@Priority", Convert.ToInt32(filters.Priority))
                };

                return await _sqlDataAccessHelper.ExecuteReaderAsync(
                    SqlDbConstants.FilterAllUsers,
                    parameters.ToArray(),
                    reader => new Users
                    {
                        UserId = reader.GetGuid(reader.GetOrdinal("UserId")),

                        UserName = reader.GetString(reader.GetOrdinal("UserName")),

                        FullName = reader.IsDBNull(reader.GetOrdinal("FullName"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("FullName")),

                        FirstName = reader.IsDBNull(reader.GetOrdinal("FirstName"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("FirstName")),

                        LastName = reader.IsDBNull(reader.GetOrdinal("LastName"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("LastName")),

                        Email = reader.IsDBNull(reader.GetOrdinal("Email"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("Email")),

                        PhotoDocumentId = reader.IsDBNull(reader.GetOrdinal("PhotoDocumentId"))
                            ? null
                            : reader.GetInt32(reader.GetOrdinal("PhotoDocumentId")),

                        RoleId = reader.IsDBNull(reader.GetOrdinal("RoleId"))
                            ? null
                            : reader.GetGuid(reader.GetOrdinal("RoleId")),

                        RoleName = reader.IsDBNull(reader.GetOrdinal("RoleName"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("RoleName")),

                        RoleIds =
                            reader.IsDBNull(
                                reader.GetOrdinal("RoleIdsJson"))
                                ? []
                                : JsonSerializer.Deserialize<List<Guid>>(
                                    reader.GetString(
                                        reader.GetOrdinal("RoleIdsJson"))
                                  ) ?? [],

                        IsApproved = reader.IsDBNull(reader.GetOrdinal("IsApproved"))
                            ? false
                            : reader.GetBoolean(reader.GetOrdinal("IsApproved")),

                        IsLockedOut = reader.IsDBNull(reader.GetOrdinal("IsLockedOut"))
                            ? false
                            : reader.GetBoolean(reader.GetOrdinal("IsLockedOut")),

                        PriorityId = reader.IsDBNull(reader.GetOrdinal("Priority"))
                            ? null
                            : reader.GetInt32(reader.GetOrdinal("Priority")),

                        PriorityName = reader.IsDBNull(reader.GetOrdinal("PriorityName"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("PriorityName")),

                        LastLoginDate = reader.IsDBNull(reader.GetOrdinal("LastLoginDate"))
                            ? null
                            : reader.GetDateTime(reader.GetOrdinal("LastLoginDate")),

                        TimeZoneId = reader.IsDBNull(reader.GetOrdinal("TimeZoneId"))
                            ? null
                            : reader.GetInt32(reader.GetOrdinal("TimeZoneId")),

                        TimeZoneName = reader.IsDBNull(reader.GetOrdinal("TimeZoneName"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("TimeZoneName")),

                        Status = reader.IsDBNull(reader.GetOrdinal("Status"))
                            ? null
                            : reader.GetInt32(reader.GetOrdinal("Status")),

                        IsSso = !reader.IsDBNull(reader.GetOrdinal("IsSso"))
                            && reader.GetBoolean(reader.GetOrdinal("IsSso")),

                        StatusName = reader.IsDBNull(reader.GetOrdinal("StatusName"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("StatusName")),

                        PhoneNumber = reader.IsDBNull(reader.GetOrdinal("PhoneNumber"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("PhoneNumber")),

                        TwoFactorEnabled = reader.IsDBNull(reader.GetOrdinal("TwoFactorEnabled"))
                            ? false
                            : reader.GetBoolean(reader.GetOrdinal("TwoFactorEnabled")),

                        TeamsProjects = reader.IsDBNull(reader.GetOrdinal("TeamsProjects"))
                            ? string.Empty
                            : reader.GetString(reader.GetOrdinal("TeamsProjects"))
                    });
            }
            catch (Exception ex)
            {
                throw new ApplicationException(
                    "An unexpected error occurred while retrieving users.", ex);
            }
        }

        public async Task ChangePasswordAsync(
            Guid userId,
            ChangePasswordRequest request)
        {
            var user =
                await GetUserForPasswordChangeAsync(userId);

            if (user == null)
            {
                throw new InvalidOperationException(
                    "User account was not found.");
            }

            if (!user.IsApproved)
            {
                throw new InvalidOperationException(
                    "User account is inactive.");
            }

            if (user.IsLockedOut)
            {
                throw new InvalidOperationException(
                    "User account is locked.");
            }

            var currentPasswordIsValid =
                BCrypt.Net.BCrypt.Verify(
                    request.OldPassword,
                    user.PasswordHash);

            if (!currentPasswordIsValid)
            {
                throw new InvalidOperationException(
                    "Incorrect current password.");
            }

            var newPasswordMatchesCurrentPassword =
                BCrypt.Net.BCrypt.Verify(
                    request.NewPassword,
                    user.PasswordHash);

            if (newPasswordMatchesCurrentPassword)
            {
                throw new InvalidOperationException(
                    "The new password must be different from the current password.");
            }

            var newPasswordHash =
                BCrypt.Net.BCrypt.HashPassword(
                    request.NewPassword);

            var parameters = new[]
            {
                new SqlParameter(
                    "@UserId",
                    userId),

                new SqlParameter(
                    "@NewPasswordHash",
                    newPasswordHash)
            };

            var result =
                await _sqlDataAccessHelper.ExecuteScalarAsync<int>(
                    SqlDbConstants.ChangePassword,
                    parameters);

            if (result != 1)
            {
                throw new InvalidOperationException(
                    "Failed to change password.");
            }
        }

        public async Task<PasswordChangeUserModel?> GetUserForPasswordChangeAsync(Guid userId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@UserId",
                    userId)
            };

            var users =
                await _sqlDataAccessHelper.ExecuteReaderAsync(
                    SqlDbConstants.UserGetForPasswordChange,
                    parameters,
                    reader => new PasswordChangeUserModel
                    {
                        UserId =
                            reader.GetGuid(
                                reader.GetOrdinal("UserId")),

                        PasswordHash =
                            reader.GetString(
                                reader.GetOrdinal("PasswordHash")),

                        IsApproved =
                            reader.GetBoolean(
                                reader.GetOrdinal("IsApproved")),

                        IsLockedOut =
                            reader.GetBoolean(
                                reader.GetOrdinal("IsLockedOut"))
                    });

            return users.FirstOrDefault();
        }


        public async Task SetUserActiveStatusAsync(Guid userId, bool active)
        {
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@UserID", userId),
                new SqlParameter("@IsApproved", active)
            };

            await _sqlDataAccessHelper.ExecuteScalarAsync<int>(SqlDbConstants.SetUserActiveStatus, parameters);
        }

        public async Task<IEnumerable<UserRole>> GetUserRolesAsync()
        {
            var parameters = new SqlParameter[] { };
            return await _sqlDataAccessHelper.ExecuteReaderAsync(SqlDbConstants.GetUserRoles, parameters, reader => new UserRole
            {
                RoleId = reader.GetGuid(reader.GetOrdinal("RoleID")),
                RoleName = reader.GetString(reader.GetOrdinal("RoleName"))

            });
        }

        public async Task<IEnumerable<UserStatus>> GetUserStatusesAsync()
        {
            var parameters = new SqlParameter[] { };

            return await _sqlDataAccessHelper.ExecuteReaderAsync(
                SqlDbConstants.GetUserStatuses,
                parameters,
                reader => new UserStatus
                {
                    StatusId = reader.GetInt32(reader.GetOrdinal("StatusID")),
                    StatusName = reader.GetString(reader.GetOrdinal("StatusName"))
                }
            );
        }

        public async Task<IEnumerable<AppTimeZone>> GetTimeZonesAsync()
        {
            var parameters = new SqlParameter[] { };

            return await _sqlDataAccessHelper.ExecuteReaderAsync(
                SqlDbConstants.GetTimeZones,
                parameters,
                reader => new AppTimeZone
                {
                    TimeZoneId = reader.GetInt32(reader.GetOrdinal("TimeZoneID")),
                    TimeZoneName = reader.GetString(reader.GetOrdinal("TimeZoneName")),
                    UTCOffsetMinutes = reader.GetInt32(reader.GetOrdinal("UTCOffsetMinutes")),
                    Description = reader.IsDBNull(reader.GetOrdinal("Description"))
                        ? null
                        : reader.GetString(reader.GetOrdinal("Description"))
                }
            );
        }

        public async Task<IEnumerable<PriorityStatus>> GetPriorityStatusesAsync()
        {
            var parameters = new SqlParameter[] { };

            return await _sqlDataAccessHelper.ExecuteReaderAsync(
                SqlDbConstants.GetPriorityStatus,
                parameters,
                reader => new PriorityStatus
                {
                    PriorityId = reader.GetInt32(reader.GetOrdinal("PriorityID")),
                    PriorityName = reader.GetString(reader.GetOrdinal("PriorityName"))
                }
            );
        }

        public async Task<User?> GetUserByEmailAsync(string email)
        {
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@Email", email)
            };

            var users = await _sqlDataAccessHelper.ExecuteReaderAsync(SqlDbConstants.GetUsernameByEmail, parameters,
                reader => new User
                {
                    UserId = reader.GetInt32(reader.GetOrdinal("UserID")),
                    UserName = reader.GetString(reader.GetOrdinal("UserName")),
                    Email = reader.GetString(reader.GetOrdinal("Email"))
                });

            return users.FirstOrDefault();
        }

        public async Task<Users?> GetUserDetailsByEmailAsync(
            string email)
        {
            var parameters =
                new SqlParameter[]
                {
            new SqlParameter(
                "@Email",
                email)
                };

            var users =
                await _sqlDataAccessHelper.ExecuteReaderAsync(
                    SqlDbConstants.GetUserByEmail,
                    parameters,
                    reader => new Users
                    {
                        UserId =
                            reader.GetGuid(
                                reader.GetOrdinal("UserId")),

                        UserName =
                            reader.GetString(
                                reader.GetOrdinal("UserName")),

                        PasswordHash =
                            reader.IsDBNull(
                                reader.GetOrdinal("PasswordHash"))
                                ? string.Empty
                                : reader.GetString(
                                    reader.GetOrdinal("PasswordHash")),

                        FirstName =
                            reader.IsDBNull(
                                reader.GetOrdinal("FirstName"))
                                ? string.Empty
                                : reader.GetString(
                                    reader.GetOrdinal("FirstName")),

                        LastName =
                            reader.IsDBNull(
                                reader.GetOrdinal("LastName"))
                                ? string.Empty
                                : reader.GetString(
                                    reader.GetOrdinal("LastName")),

                        Email =
                            reader.GetString(
                                reader.GetOrdinal("Email")),

                        PhotoDocumentId =
                            reader.IsDBNull(
                                reader.GetOrdinal("PhotoDocumentId"))
                                ? null
                                : reader.GetInt32(
                                    reader.GetOrdinal("PhotoDocumentId")),

                        RoleName =
                            reader.IsDBNull(
                                reader.GetOrdinal("RoleName"))
                                ? string.Empty
                                : reader.GetString(
                                    reader.GetOrdinal("RoleName")),

                        RoleId =
                            reader.IsDBNull(
                                reader.GetOrdinal("RoleId"))
                                ? null
                                : reader.GetGuid(
                                    reader.GetOrdinal("RoleId")),

                        Status =
                            reader.IsDBNull(
                                reader.GetOrdinal("Status"))
                                ? null
                                : reader.GetInt32(
                                    reader.GetOrdinal("Status")),

                        IsApproved =
                            !reader.IsDBNull(
                                reader.GetOrdinal("IsApproved"))
                            &&
                            reader.GetBoolean(
                                reader.GetOrdinal("IsApproved")),

                        IsLockedOut =
                            !reader.IsDBNull(
                                reader.GetOrdinal("IsLockedOut"))
                            &&
                            reader.GetBoolean(
                                reader.GetOrdinal("IsLockedOut")),

                        CreatedOn =
                            reader.IsDBNull(
                                reader.GetOrdinal("CreatedOn"))
                                ? null
                                : reader.GetDateTime(
                                    reader.GetOrdinal("CreatedOn")),

                        PriorityId =
                            reader.IsDBNull(
                                reader.GetOrdinal("Priority"))
                                ? null
                                : reader.GetInt32(
                                    reader.GetOrdinal("Priority")),

                        PriorityName =
                            reader.IsDBNull(
                                reader.GetOrdinal("PriorityName"))
                                ? string.Empty
                                : reader.GetString(
                                    reader.GetOrdinal("PriorityName")),

                        LastLoginDate =
                            reader.IsDBNull(
                                reader.GetOrdinal("LastLoginDate"))
                                ? null
                                : reader.GetDateTime(
                                    reader.GetOrdinal("LastLoginDate")),

                        TimeZoneId =
                            reader.IsDBNull(
                                reader.GetOrdinal("TimeZoneId"))
                                ? null
                                : reader.GetInt32(
                                    reader.GetOrdinal("TimeZoneId")),

                        TimeZoneName =
                            reader.IsDBNull(
                                reader.GetOrdinal("TimeZoneName"))
                                ? string.Empty
                                : reader.GetString(
                                    reader.GetOrdinal("TimeZoneName")),

                        StatusName =
                            reader.IsDBNull(
                                reader.GetOrdinal("StatusName"))
                                ? string.Empty
                                : reader.GetString(
                                    reader.GetOrdinal("StatusName")),

                        TwoFactorEnabled =
                            !reader.IsDBNull(
                                reader.GetOrdinal("TwoFactorEnabled"))
                            &&
                            reader.GetBoolean(
                                reader.GetOrdinal("TwoFactorEnabled")),

                        TeamsProjects =
                            reader.IsDBNull(
                                reader.GetOrdinal("TeamsProjects"))
                                ? string.Empty
                                : reader.GetString(
                                    reader.GetOrdinal("TeamsProjects")),

                        PhoneNumber =
                            reader.IsDBNull(
                                reader.GetOrdinal("PhoneNumber"))
                                ? string.Empty
                                : reader.GetString(
                                    reader.GetOrdinal("PhoneNumber"))
                    });

            return users.FirstOrDefault();
        }


        public async Task<bool> ForgotPasswordAsync(string email, string token, DateTime expiry)
        {


            var parameters = new[]
            {
                    new SqlParameter("@Email", email),
                    new SqlParameter("@Token", token),
                    new SqlParameter("@Expiry", expiry)
                };

            var status = await _sqlDataAccessHelper.ExecuteScalarAsync<int>(SqlDbConstants.ForgotPassword, parameters);

            return status == 1;
        }

        public async Task<bool> ResetPasswordAsync(string token, string passwordHash)
        {
            var parameters = new[]
            {
                new SqlParameter("@Token", token),
                new SqlParameter("@NewPasswordHash", passwordHash)
            };

            var status = await _sqlDataAccessHelper.ExecuteScalarAsync<int>(SqlDbConstants.ResetPassword, parameters);

            return status == 1;
        }

        public async Task<Users> GetUserByUsernameAsync(string username)
        {
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@Username", username),
            };

            var users = await _sqlDataAccessHelper.ExecuteReaderAsync(SqlDbConstants.GetUserByUsername, parameters, reader => new Users
            {
                UserId = reader.GetGuid(reader.GetOrdinal("UserId")),
                UserName = reader.GetString(reader.GetOrdinal("UserName")),
                PasswordHash =
                    reader.IsDBNull(
                        reader.GetOrdinal("PasswordHash"))
                        ? string.Empty
                        : reader.GetString(
                            reader.GetOrdinal("PasswordHash")),
                FirstName = reader.GetString(reader.GetOrdinal("FirstName")),
                LastName = reader.GetString(reader.GetOrdinal("LastName")),
                Email = reader.GetString(reader.GetOrdinal("Email")),
                PhotoDocumentId =
                    reader.IsDBNull(reader.GetOrdinal("PhotoDocumentId"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("PhotoDocumentId")),
                RoleName = reader.GetString(reader.GetOrdinal("RoleName")),
                RoleId = reader.GetGuid(reader.GetOrdinal("RoleId")),
                Status = reader.GetInt32(reader.GetOrdinal("Status")),
                CreatedOn = reader.GetDateTime(reader.GetOrdinal("CreatedOn"))
            });

            return users.FirstOrDefault();
        }

        public async Task UpdateLastLoginAsync(Guid? userId)
        {
            var parameters = new[]
            {
                new SqlParameter("@UserID", userId)
            };

            await _sqlDataAccessHelper.ExecuteNonQueryAsync(SqlDbConstants.UpdateLastLogin, parameters);
        }

        public async Task<PasswordResetUserModel?> GetUserByResetTokenAsync(
                string token)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@Token",
                    token)
            };

            var result =
                await _sqlDataAccessHelper.ExecuteReaderAsync(
                    SqlDbConstants.UserGetByResetToken,
                    parameters,
                    reader => new PasswordResetUserModel
                    {
                        UserName =
                            reader.GetString(
                                reader.GetOrdinal("UserName")),

                        Email =
                            reader.GetString(
                                reader.GetOrdinal("Email"))
                    });

            return result.FirstOrDefault();
        }

        public async Task<Users?> GetUserByEntraIdentityAsync(
            string entraObjectId,
            string entraTenantId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@EntraObjectId",
                    Guid.Parse(entraObjectId)),

                new SqlParameter(
                    "@EntraTenantId",
                    Guid.Parse(entraTenantId))
            };

            var users =
                await _sqlDataAccessHelper.ExecuteReaderAsync(
                    SqlDbConstants.GetUserByEntraIdentity,
                    parameters,
                    MapSsoUser);

            return users.FirstOrDefault();
        }

        public async Task LinkEntraIdentityAsync(
            Guid userId,
            string entraObjectId,
            string entraTenantId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@UserId",
                    userId),

                new SqlParameter(
                    "@EntraObjectId",
                    Guid.Parse(entraObjectId)),

                new SqlParameter(
                    "@EntraTenantId",
                    Guid.Parse(entraTenantId))
            };

            await _sqlDataAccessHelper.ExecuteNonQueryAsync(
                SqlDbConstants.LinkEntraIdentity,
                parameters);
        }

        public async Task<Guid> CreateSsoUserAsync(
            SsoLoginRequest request)
        {
            var userId =
                Guid.NewGuid();

            var parameters = new[]
            {
                new SqlParameter(
                    "@UserId",
                    userId),

                new SqlParameter(
                    "@ApplicationId",
                    new Guid(SqlDbConstants.appid)),

                new SqlParameter(
                    "@Email",
                    request.Email),

                new SqlParameter(
                    "@FirstName",
                    string.IsNullOrWhiteSpace(request.FirstName)
                        ? DBNull.Value
                        : request.FirstName),

                new SqlParameter(
                    "@LastName",
                    string.IsNullOrWhiteSpace(request.LastName)
                        ? DBNull.Value
                        : request.LastName),

                new SqlParameter(
                    "@DisplayName",
                    string.IsNullOrWhiteSpace(request.DisplayName)
                        ? DBNull.Value
                        : request.DisplayName),

                new SqlParameter(
                    "@EntraObjectId",
                    Guid.Parse(request.EntraObjectId)),

                new SqlParameter(
                    "@EntraTenantId",
                    Guid.Parse(request.EntraTenantId))
            };

            await _sqlDataAccessHelper.ExecuteNonQueryAsync(
                SqlDbConstants.CreateSsoUser,
                parameters);

            return userId;
        }

        private static Users MapSsoUser(
            SqlDataReader reader)
        {
            return new Users
            {
                UserId =
                    reader.GetGuid(
                        reader.GetOrdinal("UserId")),

                UserName =
                    reader.GetString(
                        reader.GetOrdinal("UserName")),

                PasswordHash =
                    reader.IsDBNull(
                        reader.GetOrdinal("PasswordHash"))
                        ? string.Empty
                        : reader.GetString(
                            reader.GetOrdinal("PasswordHash")),

                FirstName =
                    reader.IsDBNull(
                        reader.GetOrdinal("FirstName"))
                        ? string.Empty
                        : reader.GetString(
                            reader.GetOrdinal("FirstName")),

                LastName =
                    reader.IsDBNull(
                        reader.GetOrdinal("LastName"))
                        ? string.Empty
                        : reader.GetString(
                            reader.GetOrdinal("LastName")),

                Email =
                    reader.GetString(
                        reader.GetOrdinal("Email")),

                RoleName =
                    reader.IsDBNull(
                        reader.GetOrdinal("RoleName"))
                        ? string.Empty
                        : reader.GetString(
                            reader.GetOrdinal("RoleName")),

                RoleId =
                    reader.IsDBNull(
                        reader.GetOrdinal("RoleId"))
                        ? null
                        : reader.GetGuid(
                            reader.GetOrdinal("RoleId")),

                Status =
                    reader.IsDBNull(
                        reader.GetOrdinal("Status"))
                        ? null
                        : reader.GetInt32(
                            reader.GetOrdinal("Status")),

                IsApproved =
                    !reader.IsDBNull(
                        reader.GetOrdinal("IsApproved"))
                    &&
                    reader.GetBoolean(
                        reader.GetOrdinal("IsApproved")),

                IsLockedOut =
                    !reader.IsDBNull(
                        reader.GetOrdinal("IsLockedOut"))
                    &&
                    reader.GetBoolean(
                        reader.GetOrdinal("IsLockedOut")),

                PhotoDocumentId =
                    reader.IsDBNull(
                        reader.GetOrdinal("PhotoDocumentId"))
                        ? null
                        : reader.GetInt32(
                            reader.GetOrdinal("PhotoDocumentId"))
            };
        }

        public async Task SyncEntraProfileAsync(
            Guid userId,
            string EmployeeId,
            string email,
            string? firstName,
            string? lastName)
        {
            var parameters =
                new[]
                {
                    new SqlParameter(
                        "@UserId",
                        userId),

                    new SqlParameter(
                        "@UserName",
                        string.IsNullOrWhiteSpace(EmployeeId)
                            ? DBNull.Value
                            : EmployeeId.Trim()),

                    new SqlParameter(
                        "@Email",
                        email.Trim().ToLowerInvariant()),

                    new SqlParameter(
                        "@FirstName",
                        string.IsNullOrWhiteSpace(firstName)
                            ? DBNull.Value
                            : firstName.Trim()),

                    new SqlParameter(
                        "@LastName",
                        string.IsNullOrWhiteSpace(lastName)
                            ? DBNull.Value
                            : lastName.Trim())
                };

            await _sqlDataAccessHelper.ExecuteNonQueryAsync(
                SqlDbConstants.SyncEntraProfile,
                parameters);
        }

    }

}
