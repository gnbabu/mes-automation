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
                    Value = request.PortalUserId.HasValue
                        ? request.PortalUserId.Value
                        : DBNull.Value
                },

                new SqlParameter(
                    "@AuthenticationTypeId",
                    SqlDbType.Int)
                {
                    Value = request.AuthenticationTypeId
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
                    "@CreatedBy",
                    SqlDbType.UniqueIdentifier)
                {
                    Value = request.CreatedBy.HasValue
                        ? request.CreatedBy.Value
                        : DBNull.Value
                }
            };

            return await _db.ExecuteScalarAsync<int>(
                SqlDbConstants.LoginUserCreate,
                parameters);
        }

        public async Task<bool> UpdateSecretIdAsync(
            int loginUserId,
            string secretId,
            Guid modifiedBy)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@LoginUserId",
                    SqlDbType.Int)
                {
                    Value = loginUserId
                },

                new SqlParameter(
                    "@SecretId",
                    SqlDbType.NVarChar,
                    500)
                {
                    Value = secretId
                },

                new SqlParameter(
                    "@PortalUserId",
                    SqlDbType.UniqueIdentifier)
                {
                    Value = modifiedBy
                },

                new SqlParameter(
                    "@ModifiedBy",
                    SqlDbType.UniqueIdentifier)
                {
                    Value = modifiedBy
                }
            };

            var rowsAffected =
                await _db.ExecuteScalarAsync<int>(
                    SqlDbConstants.LoginUserUpdateSecretId,
                    parameters);

            return rowsAffected > 0;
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

        public async Task<string?> GetSecretIdAsync(int loginUserId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@LoginUserId",
                    SqlDbType.Int)
                {
                    Value = loginUserId
                }
            };

            return await _db.ExecuteScalarAsync<string?>(
                SqlDbConstants.LoginUserGetSecretId,
                parameters);
        }

        public async Task<IEnumerable<AuthenticationTypeModel>> GetAuthenticationTypesAsync()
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
                            "IsSelectedCredential")),

                TestSuiteId =
                    reader.GetInt32(
                        reader.GetOrdinal("TestSuiteId")),

                                ActiveLocationPath =
                    reader.GetNullableString("ActiveLocationPath")
                    ?? string.Empty,

                                EntryAssembly =
                    reader.GetNullableString("EntryAssembly")
                    ?? string.Empty,

                                EntryClass =
                    reader.GetNullableString("EntryClass")
                    ?? string.Empty,

                                EntryMethod =
                    reader.GetNullableString("EntryMethod")
                    ?? string.Empty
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
                            row.AssignedUserName,
                            row.TestSuiteId,
                            row.ActiveLocationPath,
                            row.EntryAssembly,
                            row.EntryClass,
                            row.EntryMethod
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

                            TestSuiteId =
                                group.Key.TestSuiteId,

                            ActiveLocationPath =
                                group.Key.ActiveLocationPath,

                            EntryAssembly =
                                group.Key.EntryAssembly,

                            EntryClass =
                                group.Key.EntryClass,

                            EntryMethod =
                                group.Key.EntryMethod,

                            RequiredLogins = new List<string>(),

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

        public async Task<RequiredLoginMetadataModel?> GetRequiredLoginMetadataAsync(
            int testCaseAssignmentId,
            Guid portalUserId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestCaseAssignmentId",
                    SqlDbType.Int)
                {
                    Value = testCaseAssignmentId
                },

                new SqlParameter(
                    "@PortalUserId",
                    SqlDbType.UniqueIdentifier)
                {
                    Value = portalUserId
                }
            };

            var results =
                await _db.ExecuteReaderAsync(
                    SqlDbConstants.LoginUserGetRequiredLoginMetadata,
                    parameters,
                    reader => new RequiredLoginMetadataModel
                    {
                        TestCaseAssignmentId =
                            reader.GetInt32(
                                reader.GetOrdinal("TestCaseAssignmentId")),

                        EnvironmentId =
                            reader.GetInt32(
                                reader.GetOrdinal("EnvironmentId")),

                        ReleaseId =
                            reader.GetInt32(
                                reader.GetOrdinal("ReleaseId")),

                        TestCaseId =
                            reader.GetInt32(
                                reader.GetOrdinal("TestCaseId")),

                        TestCaseName =
                            reader.GetNullableString("TestCaseName")
                            ?? string.Empty,

                        TestSuiteId =
                            reader.GetInt32(
                                reader.GetOrdinal("TestSuiteId")),

                        TestSuiteName =
                            reader.GetNullableString("TestSuiteName")
                            ?? string.Empty,

                        ActiveLocationPath =
                            reader.GetNullableString("ActiveLocationPath")
                            ?? string.Empty,

                        EntryAssembly =
                            reader.GetNullableString("EntryAssembly")
                            ?? string.Empty,

                        EntryClass =
                            reader.GetNullableString("EntryClass")
                            ?? string.Empty,

                        EntryMethod =
                            reader.GetNullableString("EntryMethod")
                            ?? string.Empty
                    });

            return results.FirstOrDefault();
        }

        public async Task<IEnumerable<AssignedLoginAliasModel>> GetAssignedLoginAliasesAsync(
            int testCaseAssignmentId,
            Guid portalUserId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestCaseAssignmentId",
                    testCaseAssignmentId),

                new SqlParameter(
                    "@PortalUserId",
                    portalUserId)
            };

            return await _db.ExecuteReaderAsync(
                SqlDbConstants.LoginUserGetAssignedLoginAliases,
                parameters,
                reader => new AssignedLoginAliasModel
                {
                    TestCaseAssignmentLoginUserId =
                        reader.GetInt32(
                            reader.GetOrdinal(
                                "TestCaseAssignmentLoginUserId")),

                    TestCaseAssignmentId =
                        reader.GetInt32(
                            reader.GetOrdinal(
                                "TestCaseAssignmentId")),

                    LoginAlias =
                        reader.GetString(
                            reader.GetOrdinal("LoginAlias")),

                    LoginUserId =
                        reader.GetInt32(
                            reader.GetOrdinal("LoginUserId")),

                    UserName =
                        reader.GetString(
                            reader.GetOrdinal("UserName")),

                    UserRole =
                        reader.GetString(
                            reader.GetOrdinal("UserRole")),

                    IsActive =
                        reader.GetBoolean(
                            reader.GetOrdinal("IsActive")),

                    AuthenticationTypeId =
                        reader.GetInt32(
                            reader.GetOrdinal("AuthenticationTypeId")),

                    AuthenticationTypeName =
                        reader.GetNullableString(
                            "AuthenticationTypeName")
                        ?? string.Empty
                });
        }

        public async Task SaveLoginAliasAssignmentsAsync(
            int testCaseAssignmentId,
            Guid portalUserId,
            Guid modifiedBy,
            IReadOnlyList<LoginAliasAssignmentItem> bindings)
        {
            var table = new DataTable();

            table.Columns.Add(
                "LoginAlias",
                typeof(string));

            table.Columns.Add(
                "LoginUserId",
                typeof(int));

            foreach (var binding in bindings)
            {
                table.Rows.Add(
                    binding.Alias.Trim(),
                    binding.LoginUserId);
            }

            var parameters = new[]
            {
                new SqlParameter(
                    "@TestCaseAssignmentId",
                    SqlDbType.Int)
                {
                    Value = testCaseAssignmentId
                },

                new SqlParameter(
                    "@PortalUserId",
                    SqlDbType.UniqueIdentifier)
                {
                    Value = portalUserId
                },

                new SqlParameter(
                    "@ModifiedBy",
                    SqlDbType.UniqueIdentifier)
                {
                    Value = modifiedBy
                },

                new SqlParameter(
                    "@Assignments",
                    SqlDbType.Structured)
                {
                    TypeName = "aut.LoginAliasAssignmentList",
                    Value = table
                }
            };

            await _db.ExecuteScalarAsync<int>(
                SqlDbConstants.LoginUserSaveLoginAliasAssignments,
                parameters);
        }

        public async Task<IEnumerable<CredentialReleaseOptionModel>> GetAssignmentReleasesAsync(
            int environmentId,
            Guid portalUserId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@EnvironmentId",
                    SqlDbType.Int)
                {
                    Value = environmentId
                },

                new SqlParameter(
                    "@PortalUserId",
                    SqlDbType.UniqueIdentifier)
                {
                    Value = portalUserId
                }
            };

            return await _db.ExecuteReaderAsync(
                SqlDbConstants.LoginUserGetAssignmentReleases,
                parameters,
                reader => new CredentialReleaseOptionModel
                {
                    ReleaseId =
                        reader.GetInt32(
                            reader.GetOrdinal("ReleaseId")),

                    ReleaseName =
                        reader.GetNullableString("ReleaseName")
                        ?? string.Empty
                });
        }

        public async Task<LoginAliasTestCaseAssignmentPagedResult> GetAssignmentsByReleaseAsync(
            int environmentId,
            int releaseId,
            Guid portalUserId,
            int pageNumber,
            int pageSize,
            string? search)
        {
            var result = new LoginAliasTestCaseAssignmentPagedResult
            {
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            var parameters = new[]
            {
                new SqlParameter(
                    "@EnvironmentId",
                    SqlDbType.Int)
                {
                    Value = environmentId
                },

                new SqlParameter(
                    "@ReleaseId",
                    SqlDbType.Int)
                {
                    Value = releaseId
                },

                new SqlParameter(
                    "@PortalUserId",
                    SqlDbType.UniqueIdentifier)
                {
                    Value = portalUserId
                },

                new SqlParameter(
                    "@PageNumber",
                    SqlDbType.Int)
                {
                    Value = pageNumber
                },

                new SqlParameter(
                    "@PageSize",
                    SqlDbType.Int)
                {
                    Value = pageSize
                },

                new SqlParameter(
                    "@Search",
                    SqlDbType.NVarChar,
                    200)
                {
                    Value = string.IsNullOrWhiteSpace(search)
                        ? DBNull.Value
                        : search.Trim()
                }
            };

            await _db.ExecuteMultipleReaderAsync(
                SqlDbConstants.LoginUserGetAssignmentsByRelease,
                parameters,
                async reader =>
                {
                    /*
                     * RESULT SET 1:
                     * Paginated test case assignments.
                     */
                    while (await reader.ReadAsync())
                    {
                        result.Items.Add(
                            new LoginAliasTestCaseAssignmentModel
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
                                        "TestCaseNumber")
                                    ?? string.Empty,

                                TestSuiteId =
                                    reader.GetInt32(
                                        reader.GetOrdinal("TestSuiteId")),

                                                                ActiveLocationPath =
                                    reader.GetNullableString("ActiveLocationPath")
                                    ?? string.Empty,

                                                                EntryAssembly =
                                    reader.GetNullableString("EntryAssembly")
                                    ?? string.Empty,

                                                                EntryClass =
                                    reader.GetNullableString("EntryClass")
                                    ?? string.Empty,

                                                                EntryMethod =
                                    reader.GetNullableString("EntryMethod")
                                    ?? string.Empty
                            });
                    }

                    /*
                     * RESULT SET 2:
                     * Pagination metadata.
                     */
                    if (await reader.NextResultAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            result.TotalCount =
                                reader.GetInt32(
                                    reader.GetOrdinal("TotalCount"));

                            result.PageNumber =
                                reader.GetInt32(
                                    reader.GetOrdinal("PageNumber"));

                            result.PageSize =
                                reader.GetInt32(
                                    reader.GetOrdinal("PageSize"));

                            result.TotalPages =
                                reader.GetInt32(
                                    reader.GetOrdinal("TotalPages"));
                        }
                    }
                });

            return result;
        }

        public async Task<ResolvedLoginAliasModel?> ResolveLoginAliasAsync(
            int testCaseAssignmentId,
            string loginAlias)
        {
            if (testCaseAssignmentId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(testCaseAssignmentId));
            }

            if (string.IsNullOrWhiteSpace(loginAlias))
            {
                throw new ArgumentException(
                    "Login alias is required.",
                    nameof(loginAlias));
            }

            var parameters = new[]
            {
                new SqlParameter(
                    "@TestCaseAssignmentId",
                    SqlDbType.Int)
                {
                    Value = testCaseAssignmentId
                },

                new SqlParameter(
                    "@LoginAlias",
                    SqlDbType.NVarChar,
                    100)
                {
                    Value = loginAlias.Trim()
                }
            };

            var results = (
                await _db.ExecuteReaderAsync(
                    SqlDbConstants.LoginUserResolveLoginAlias,
                    parameters,
                    reader => new ResolvedLoginAliasModel
                    {
                        LoginUserId = reader.GetInt32(
                            reader.GetOrdinal("LoginUserId")),

                        UserName = reader.GetString(
                            reader.GetOrdinal("UserName")),

                        AuthenticationTypeId = reader.GetInt32(
                            reader.GetOrdinal("AuthenticationTypeId"))
                    })
            ).ToList();

            if (results.Count > 1)
            {
                throw new InvalidOperationException(
                    $"Multiple login users are mapped to alias " +
                    $"'{loginAlias}' for TestCaseAssignmentId=" +
                    $"{testCaseAssignmentId}.");
            }

            return results.FirstOrDefault();
        }

    }
}
