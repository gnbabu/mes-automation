using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.SQL;
using Microsoft.Data.SqlClient;
using System.Data;

namespace AutomationAPI.Repositories
{
    public class LoginUserRepository : ILoginUserRepository
    {
        private readonly SqlDataAccessHelper _db;

        public LoginUserRepository(SqlDataAccessHelper db)
        {
            _db = db;
        }

        public async Task<bool> SoftDeleteAsync(int loginUserId, Guid portalUserId, Guid? modifiedBy = null)
        {
            var parameters = new[]
            {
                new SqlParameter("@LoginUserId", loginUserId),
                new SqlParameter("@PortalUserId", portalUserId),
                new SqlParameter("@ModifiedBy", (object?)modifiedBy ?? DBNull.Value)
            };

            var rowsAffected = await _db.ExecuteScalarAsync<int>(SqlDbConstants.LoginUserSoftDelete, parameters);
            return rowsAffected > 0;
        }

        public async Task<bool> HardDeleteAsync(int loginUserId, Guid portalUserId)
        {
            var parameters = new[]
            {
                new SqlParameter("@LoginUserId", loginUserId),
                new SqlParameter("@PortalUserId", portalUserId)
            };
            var rowsAffected = await _db.ExecuteScalarAsync<int>(SqlDbConstants.LoginUserHardDelete, parameters);
            return rowsAffected > 0;
        }

        public async Task<IEnumerable<LoginUserModel>> GetByEnvironmentAsync(int environmentId)
        {
            var parameters = new[] { new SqlParameter("@EnvironmentId", environmentId) };

            return await _db.ExecuteReaderAsync(SqlDbConstants.LoginUserGetByEnvironment, parameters, MapLoginUser);
        }

        public async Task<IEnumerable<LoginUserModel>> GetByEnvironmentAndPortalUserAsync(int environmentId, Guid portalUserId)
        {
            var parameters = new[]
            {
                new SqlParameter("@EnvironmentId", environmentId),
                new SqlParameter("@PortalUserId", portalUserId)
            };

            return await _db.ExecuteReaderAsync(SqlDbConstants.LoginUserGetByEnvironmentAndPortalUser, parameters, MapLoginUser);
        }

        public async Task<LoginUserModel?> GetByIdAsync(int loginUserId)
        {
            var parameters = new[] { new SqlParameter("@LoginUserId", loginUserId) };
            var results = await _db.ExecuteReaderAsync(SqlDbConstants.LoginUserGetById, parameters, MapLoginUser);
            return results.FirstOrDefault();
        }

        public async Task<LoginUserCredentials?> GetCredentialsAsync(int loginUserId)
        {
            var parameters = new[] { new SqlParameter("@LoginUserId", loginUserId) };

            var results = await _db.ExecuteReaderAsync(SqlDbConstants.LoginUserGetCredentials, parameters, reader =>
            {
                var encrypted = reader.GetString(reader.GetOrdinal("EncryptedPassword"));
                return new LoginUserCredentials
                {
                    LoginUserId = reader.GetInt32(reader.GetOrdinal("LoginUserId")),
                    UserName = reader.GetString(reader.GetOrdinal("UserName")),
                    Password = CredentialCipher.Decrypt(encrypted) ?? string.Empty
                };
            });

            return results.FirstOrDefault();
        }

        public async Task<LoginUserCredentials?> ResolveByRoleAsync(int environmentId, string userRole)
        {
            var parameters = new[]
            {
                new SqlParameter("@EnvironmentId", environmentId),
                new SqlParameter("@UserRole", userRole)
            };

            var results = await _db.ExecuteReaderAsync(SqlDbConstants.LoginUserResolveByRole, parameters, reader =>
            {
                var encrypted = reader.GetString(reader.GetOrdinal("EncryptedPassword"));
                return new LoginUserCredentials
                {
                    LoginUserId = reader.GetInt32(reader.GetOrdinal("LoginUserId")),
                    UserName = reader.GetString(reader.GetOrdinal("UserName")),
                    Password = CredentialCipher.Decrypt(encrypted) ?? string.Empty
                };
            });

            return results.FirstOrDefault();
        }

        public async Task<int> CreateAsync(LoginUserRequestDto request)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@EnvironmentId",
                    SqlDbType.Int)
                {
                    Value = request.EnvironmentId
                },

                new SqlParameter(
                    "@PortalUserId",
                    SqlDbType.UniqueIdentifier)
                {
                    Value =
                        request.PortalUserId.HasValue
                            ? request.PortalUserId.Value
                            : DBNull.Value
                },

                new SqlParameter(
                    "@AuthenticationTypeId",
                    SqlDbType.Int)
                {
                    Value =
                        request.AuthenticationTypeId
                },

                new SqlParameter(
                    "@UserRole",
                    SqlDbType.NVarChar,
                    50)
                {
                    Value = request.UserRole
                },

                new SqlParameter(
                    "@UserName",
                    SqlDbType.NVarChar,
                    100)
                {
                    Value = request.UserName
                },

                new SqlParameter(
                    "@EncryptedPassword",
                    SqlDbType.NVarChar,
                    1000)
                {
                    Value =
                        CredentialCipher.Encrypt(
                            request.Password ??
                            string.Empty)
                },

                new SqlParameter(
                    "@CreatedBy",
                    SqlDbType.UniqueIdentifier)
                {
                    Value =
                        request.CreatedBy.HasValue
                            ? request.CreatedBy.Value
                            : DBNull.Value
                }
            };

            return await _db.ExecuteScalarAsync<int>(
                SqlDbConstants.LoginUserCreate,
                parameters);
        }

        public async Task<bool> UpdateAsync(
    LoginUserRequestDto request,
    Guid portalUserId)
        {
            var parameters = new[]
            {
        new SqlParameter(
            "@LoginUserId",
            request.LoginUserId!),

        new SqlParameter(
            "@PortalUserId",
            portalUserId),

        new SqlParameter(
            "@AuthenticationTypeId",
            request.AuthenticationTypeId),

        new SqlParameter(
            "@UserRole",
            request.UserRole),

        new SqlParameter(
            "@UserName",
            request.UserName),

        new SqlParameter(
            "@EncryptedPassword",
            string.IsNullOrWhiteSpace(
                request.Password)
                ? DBNull.Value
                : CredentialCipher.Encrypt(
                    request.Password)),

        new SqlParameter(
            "@IsActive",
            request.IsActive ?? true),

        new SqlParameter(
            "@ModifiedBy",
            (object?)request.ModifiedBy ??
            DBNull.Value)
    };

            var rowsAffected =
                await _db.ExecuteScalarAsync<int>(
                    SqlDbConstants.LoginUserUpdate,
                    parameters);

            return rowsAffected > 0;
        }

        private static LoginUserModel MapLoginUser(
            SqlDataReader reader)
        {
            return new LoginUserModel
            {
                LoginUserId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "LoginUserId")),

                EnvironmentId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "EnvironmentId")),

                EnvironmentName =
                    reader.GetNullableString(
                        "EnvironmentName"),

                PortalUserId =
                    reader.GetNullableGuid(
                        "PortalUserId"),

                PortalUserName =
                    reader.GetNullableString(
                        "PortalUserName"),

                AuthenticationTypeId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "AuthenticationTypeId")),

                AuthenticationTypeName =
                    reader.GetNullableString(
                        "AuthenticationTypeName")
                    ?? string.Empty,

                UserRole =
                    reader.GetString(
                        reader.GetOrdinal(
                            "UserRole")),

                UserName =
                    reader.GetString(
                        reader.GetOrdinal(
                            "UserName")),

                AssignedTestCaseCount =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "AssignedTestCaseCount")),

                IsActive =
                    reader.GetBoolean(
                        reader.GetOrdinal(
                            "IsActive")),

                CreatedOn =
                    reader.GetDateTime(
                        reader.GetOrdinal(
                            "CreatedOn")),

                ModifiedOn =
                    reader.GetNullableDateTime(
                        "ModifiedOn")
            };
        }

        public async Task<
    IEnumerable<AuthenticationTypeModel>>
    GetAuthenticationTypesAsync()
        {
            return await _db.ExecuteReaderAsync(
                SqlDbConstants
                    .AuthenticationTypeGetAll,
                [],
                reader =>
                    new AuthenticationTypeModel
                    {
                        AuthenticationTypeId =
                            reader.GetInt32(
                                reader.GetOrdinal(
                                    "AuthenticationTypeId")),

                        AuthenticationTypeName =
                            reader.GetNullableString(
                                "AuthenticationTypeName")
                            ?? string.Empty,

                        Description =
                            reader.GetNullableString(
                                "Description"),

                        IsActive =
                            reader.GetBoolean(
                                reader.GetOrdinal(
                                    "IsActive"))
                    });
        }

        public async Task<IEnumerable<CredentialReleaseOptionModel>> GetCredentialReleasesAsync(
                int environmentId,
                int loginUserId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@EnvironmentId",
                    environmentId),

                new SqlParameter(
                    "@LoginUserId",
                    loginUserId)
            };

            return await _db.ExecuteReaderAsync(
                SqlDbConstants
                    .LoginUserGetCredentialReleases,
                parameters,
                reader =>
                    new CredentialReleaseOptionModel
                    {
                        ReleaseId =
                            reader.GetInt32(
                                reader.GetOrdinal(
                                    "ReleaseId")),

                        ReleaseName =
                            reader.GetNullableString(
                                "ReleaseName")
                            ?? string.Empty
                    });
        }

        private static CredentialTestCaseAssignmentRow MapCredentialTestCaseAssignmentRow(
            SqlDataReader reader)
        {
            return new CredentialTestCaseAssignmentRow
            {
                AssignmentTestCaseId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "AssignmentTestCaseId")),

                TestCaseId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "TestCaseId")),

                TestCaseName =
                    reader.GetNullableString(
                        "TestCaseName")
                    ?? string.Empty,

                TestCaseNumber =
                    reader.GetNullableString(
                        "TestCaseNumber"),

                AssignedUserId =
                    reader.GetNullableGuid(
                        "AssignedUserId"),

                AssignedUserName =
                    reader.GetNullableString(
                        "AssignedUserName"),

                TestCaseAssignmentLoginUserId =
                    reader.GetNullableInt(
                        "TestCaseAssignmentLoginUserId"),

                LoginUserId =
                    reader.GetNullableInt(
                        "LoginUserId"),

                LoginUserName =
                    reader.GetNullableString(
                        "LoginUserName"),

                LoginUserRole =
                    reader.GetNullableString(
                        "LoginUserRole"),

                AuthenticationTypeId =
                    reader.GetNullableInt(
                        "AuthenticationTypeId"),

                AuthenticationTypeName =
                    reader.GetNullableString(
                        "AuthenticationTypeName"),

                IsPrimary =
                    !reader.IsDBNull(
                        reader.GetOrdinal(
                            "IsPrimary")) &&
                    reader.GetBoolean(
                        reader.GetOrdinal(
                            "IsPrimary")),

                IsSelectedCredential =
                    !reader.IsDBNull(
                        reader.GetOrdinal(
                            "IsSelectedCredential")) &&
                    reader.GetBoolean(
                        reader.GetOrdinal(
                            "IsSelectedCredential"))
            };
        }

        public async Task<IEnumerable<CredentialTestCaseAssignmentModel>> GetTestCaseAssignmentsAsync(
            int environmentId,
            int releaseId,
            int selectedLoginUserId,
            Guid portalUserId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@EnvironmentId",
                    environmentId),

                new SqlParameter(
                    "@ReleaseId",
                    releaseId),

                new SqlParameter(
                    "@SelectedLoginUserId",
                    selectedLoginUserId),

                new SqlParameter(
                    "@PortalUserId",
                    portalUserId)
            };

            var rows =
                await _db.ExecuteReaderAsync(
                    SqlDbConstants
                        .LoginUserGetTestCaseAssignments,
                    parameters,
                    MapCredentialTestCaseAssignmentRow);

            return rows
                .GroupBy(
                    row =>
                        new
                        {
                            row.AssignmentTestCaseId,
                            row.TestCaseId,
                            row.TestCaseName,
                            row.TestCaseNumber,
                            row.AssignedUserId,
                            row.AssignedUserName
                        })
                .Select(
                    group =>
                        new CredentialTestCaseAssignmentModel
                        {
                            AssignmentTestCaseId =
                                group.Key
                                    .AssignmentTestCaseId,

                            TestCaseId =
                                group.Key.TestCaseId,

                            TestCaseName =
                                group.Key.TestCaseName,

                            TestCaseNumber =
                                group.Key.TestCaseNumber,

                            AssignedUserId =
                                group.Key.AssignedUserId,

                            AssignedUserName =
                                group.Key.AssignedUserName,

                            AssignedCredentials =
                                group
                                    .Where(
                                        row =>
                                            row.LoginUserId
                                                .HasValue)
                                    .Select(
                                        row =>
                                            new CredentialAssignmentLoginUserModel
                                            {
                                                TestCaseAssignmentLoginUserId =
                                                    row.TestCaseAssignmentLoginUserId
                                                        ?? 0,

                                                LoginUserId =
                                                    row.LoginUserId!.Value,

                                                LoginUserName =
                                                    row.LoginUserName
                                                    ?? string.Empty,

                                                LoginUserRole =
                                                    row.LoginUserRole
                                                    ?? string.Empty,

                                                AuthenticationTypeId =
                                                    row.AuthenticationTypeId
                                                    ?? 0,

                                                AuthenticationTypeName =
                                                    row.AuthenticationTypeName
                                                    ?? string.Empty,

                                                IsPrimary =
                                                    row.IsPrimary,

                                                IsSelectedCredential =
                                                    row.IsSelectedCredential
                                            })
                                    /*
                                     * Defensive deduplication in case
                                     * an existing database problem
                                     * produces repeated mappings.
                                     */
                                    .GroupBy(
                                        credential =>
                                            credential.LoginUserId)
                                    .Select(
                                        credentialGroup =>
                                            credentialGroup.First())
                                    .OrderByDescending(
                                        credential =>
                                            credential.IsPrimary)
                                    .ThenBy(
                                        credential =>
                                            credential.LoginUserRole)
                                    .ThenBy(
                                        credential =>
                                            credential.LoginUserName)
                                    .ToList()
                        })
                .OrderBy(
                    assignment =>
                        assignment.TestCaseName)
                .ThenBy(
                    assignment =>
                        assignment.AssignmentTestCaseId)
                .ToList();
        }

        private static DataTable CreateAssignmentTestCaseIdTable(
            IEnumerable<int>? assignmentTestCaseIds)
        {
            var table =
                new DataTable();

            table.Columns.Add(
                "AssignmentTestCaseId",
                typeof(int));

            foreach (
                var assignmentTestCaseId in
                (assignmentTestCaseIds ?? [])
                    .Where(id => id > 0)
                    .Distinct()
            )
            {
                table.Rows.Add(
                    assignmentTestCaseId);
            }

            return table;
        }



        public async Task<bool> SaveTestCaseAssignmentsAsync(
            LoginUserTestCaseAssignmentRequest request,
            Guid portalUserId,
            Guid modifiedBy)
        {
            var assignmentIds =
                CreateAssignmentTestCaseIdTable(
                    request.AssignmentTestCaseIds);

            var primaryAssignmentIds =
                CreateAssignmentTestCaseIdTable(
                    request.PrimaryAssignmentTestCaseIds);

            var parameters = new[]
            {
                new SqlParameter(
                    "@LoginUserId",
                    request.LoginUserId),

                new SqlParameter(
                    "@EnvironmentId",
                    request.EnvironmentId),

                new SqlParameter(
                    "@ReleaseId",
                    request.ReleaseId),

                new SqlParameter(
                    "@PortalUserId",
                    portalUserId),

                new SqlParameter(
                    "@ModifiedBy",
                    modifiedBy),

                new SqlParameter(
                    "@AssignmentTestCaseIds",
                    assignmentIds)
                {
                    SqlDbType =
                        SqlDbType.Structured,

                    TypeName =
                        "aut.AssignmentTestCaseIdList"
                },

                new SqlParameter(
                    "@PrimaryAssignmentTestCaseIds",
                    primaryAssignmentIds)
                {
                    SqlDbType =
                        SqlDbType.Structured,

                    TypeName =
                        "aut.AssignmentTestCaseIdList"
                }
            };

            await _db.ExecuteScalarAsync<int>(
                SqlDbConstants
                    .LoginUserSaveTestCaseAssignments,
                parameters);

            /*
             * Zero changed rows is still a successful save.
             * It means the submitted configuration already
             * matched the database.
             */
            return true;
        }

        public async Task<CredentialConfigurationSummaryModel> GetConfigurationSummaryAsync(
            int environmentId,
            Guid portalUserId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@EnvironmentId",
                    environmentId),

                new SqlParameter(
                    "@PortalUserId",
                    portalUserId)
            };

            var results =
                await _db.ExecuteReaderAsync(
                    SqlDbConstants
                        .LoginUserGetConfigurationSummary,
                    parameters,
                    reader =>
                        new CredentialConfigurationSummaryModel
                        {
                            CredentialCount =
                                reader.GetInt32(
                                    reader.GetOrdinal(
                                        "CredentialCount")),

                            AuthenticationTypeCount =
                                reader.GetInt32(
                                    reader.GetOrdinal(
                                        "AuthenticationTypeCount")),

                            AssignedTestCaseCount =
                                reader.GetInt32(
                                    reader.GetOrdinal(
                                        "AssignedTestCaseCount"))
                        });

            return results.FirstOrDefault()
                ?? new CredentialConfigurationSummaryModel();
        }

        public async Task<LoginUserCredentials?>
            GetCredentialsByTestCaseAssignmentAsync(
                int testCaseAssignmentId,
                string? userRole)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestCaseAssignmentId",
                    SqlDbType.Int)
                {
                    Value =
                        testCaseAssignmentId
                },

                new SqlParameter(
                    "@UserRole",
                    SqlDbType.NVarChar,
                    50)
                {
                    Value =
                        string.IsNullOrWhiteSpace(userRole)
                            ? DBNull.Value
                            : userRole.Trim()
                }
            };

            var results =
                await _db.ExecuteReaderAsync(
                    SqlDbConstants
                        .LoginUserGetCredentialsByTestCaseAssignment,
                    parameters,
                    MapLoginUserCredentials);

            return results.FirstOrDefault();
        }


        private static LoginUserCredentials
            MapLoginUserCredentials(
                SqlDataReader reader)
        {
            var encryptedPassword =
                reader.GetString(
                    reader.GetOrdinal(
                        "EncryptedPassword"));

            var decryptedPassword =
                CredentialCipher.Decrypt(
                    encryptedPassword);

            if (string.IsNullOrWhiteSpace(
                decryptedPassword))
            {
                throw new InvalidOperationException(
                    "The assigned login credential password " +
                    "could not be decrypted.");
            }

            return new LoginUserCredentials
            {
                LoginUserId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "LoginUserId")),

                UserName =
                    reader.GetString(
                        reader.GetOrdinal(
                            "UserName")),

                Password =
                    decryptedPassword
            };
        }

        public async Task<IEnumerable<LoginUserRoleModel>> GetLoginUserRolesAsync()
        {
            return await _db.ExecuteReaderAsync(
                SqlDbConstants
                    .LoginUserRoleGetAll,
                [],
                reader =>
                    new LoginUserRoleModel
                    {
                        LoginUserRoleId =
                            reader.GetInt32(
                                reader.GetOrdinal(
                                    "LoginUserRoleId")),

                        RoleName =
                            reader.GetNullableString(
                                "RoleName")
                            ?? string.Empty,

                        Description =
                            reader.GetNullableString(
                                "Description"),

                        DisplayOrder =
                            reader.GetInt32(
                                reader.GetOrdinal(
                                    "DisplayOrder")),

                        IsActive =
                            reader.GetBoolean(
                                reader.GetOrdinal(
                                    "IsActive"))
                    });
        }

    }
}
