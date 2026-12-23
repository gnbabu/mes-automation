using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace AutomationAPI.Repositories
{
    public class TestDataPoolRepository : ITestDataPoolRepository
    {
        private readonly SqlDataAccessHelper _db;

        public TestDataPoolRepository(
            SqlDataAccessHelper db)
        {
            _db = db;
        }

        public async Task<TestDataPoolInfo?> GetPoolAsync(
            int environmentId,
            string poolCode)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@EnvironmentId",
                    SqlDbType.Int)
                {
                    Value = environmentId
                }
            };

            var rows = await _db.ExecuteReaderAsync(
                "aut.usp_TestDataPoolGetByEnvironment",
                parameters,
                reader => new TestDataPoolInfo
                {
                    TestDataPoolId =
                        reader.GetInt32(
                            reader.GetOrdinal("TestDataPoolId")),

                    PoolCode =
                        reader.GetString(
                            reader.GetOrdinal("PoolCode")),

                    RecordKeyField =
                        reader.GetNullableString("RecordKeyField")
                        ?? ""
                });

            return rows.FirstOrDefault(
                x => string.Equals(
                    x.PoolCode,
                    poolCode,
                    StringComparison.OrdinalIgnoreCase));
        }

        public async Task<TestDataPoolImportResult> ImportAsync(
            int testDataPoolId,
            string recordsJson,
            Guid userId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestDataPoolId",
                    SqlDbType.Int)
                {
                    Value = testDataPoolId
                },

                new SqlParameter(
                    "@RecordsJson",
                    SqlDbType.NVarChar,
                    -1)
                {
                    Value = recordsJson
                },

                new SqlParameter(
                    "@UserId",
                    SqlDbType.UniqueIdentifier)
                {
                    Value = userId
                }
            };

            var rows = await _db.ExecuteReaderAsync(
                "aut.usp_TestDataPoolRecordImport",
                parameters,
                reader => new TestDataPoolImportResult
                {
                    TestDataPoolId =
                        reader.GetInt32(
                            reader.GetOrdinal("TestDataPoolId")),

                    TotalRecords =
                        reader.GetInt32(
                            reader.GetOrdinal("TotalRecords")),

                    ImportedRecords =
                        reader.GetInt32(
                            reader.GetOrdinal("ImportedRecords")),

                    SkippedRecords =
                        reader.GetInt32(
                            reader.GetOrdinal("SkippedRecords"))
                });

            return rows.First();
        }

        public async Task<TestDataPoolStatus?> GetStatusAsync(
            int testDataPoolId,
            int environmentId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@EnvironmentId",
                    SqlDbType.Int)
                {
                    Value = environmentId
                }
            };

            var rows = await _db.ExecuteReaderAsync(
                "aut.usp_TestDataPoolGetByEnvironment",
                parameters,
                reader => new TestDataPoolStatus
                {
                    TestDataPoolId =
                        reader.GetInt32(
                            reader.GetOrdinal("TestDataPoolId")),

                    EnvironmentId =
                        reader.GetInt32(
                            reader.GetOrdinal("EnvironmentId")),

                    PoolCode =
                        reader.GetString(
                            reader.GetOrdinal("PoolCode")),

                    PoolName =
                        reader.GetString(
                            reader.GetOrdinal("PoolName")),

                    PoolType =
                        reader.GetString(
                            reader.GetOrdinal("PoolType")),

                    RecordKeyField =
                        reader.GetNullableString("RecordKeyField")
                        ?? "",

                    TotalRecords =
                        reader.GetInt32(
                            reader.GetOrdinal("TotalRecords")),

                    AvailableRecords =
                        reader.GetInt32(
                            reader.GetOrdinal("AvailableRecords")),

                    ReservedRecords =
                        reader.GetInt32(
                            reader.GetOrdinal("ReservedRecords")),

                    ConsumedRecords =
                        reader.GetInt32(
                            reader.GetOrdinal("ConsumedRecords")),

                    ReviewRequiredRecords =
                        reader.GetInt32(
                            reader.GetOrdinal("ReviewRequiredRecords"))
                });

            return rows.FirstOrDefault(
                x => x.TestDataPoolId == testDataPoolId);
        }

        public async Task<IReadOnlyList<TestDataPoolStatus>> GetByEnvironmentAsync(
            int environmentId)
        {
            var parameters = new[]
            {
                new SqlParameter("@EnvironmentId", SqlDbType.Int)
                {
                    Value = environmentId
                }
            };

            var rows = await _db.ExecuteReaderAsync(
                "aut.usp_TestDataPoolGetByEnvironment",
                parameters,
                reader => new TestDataPoolStatus
                {
                    TestDataPoolId =
                        reader.GetInt32(
                            reader.GetOrdinal("TestDataPoolId")),

                    EnvironmentId =
                        reader.GetInt32(
                            reader.GetOrdinal("EnvironmentId")),

                    PoolCode =
                        reader.GetString(
                            reader.GetOrdinal("PoolCode")),

                    PoolName =
                        reader.GetString(
                            reader.GetOrdinal("PoolName")),

                    PoolType =
                        reader.GetString(
                            reader.GetOrdinal("PoolType")),

                    RecordKeyField =
                        reader.GetNullableString("RecordKeyField")
                        ?? "",

                    TotalRecords =
                        reader.GetInt32(
                            reader.GetOrdinal("TotalRecords")),

                    AvailableRecords =
                        reader.GetInt32(
                            reader.GetOrdinal("AvailableRecords")),

                    ReservedRecords =
                        reader.GetInt32(
                            reader.GetOrdinal("ReservedRecords")),

                    ConsumedRecords =
                        reader.GetInt32(
                            reader.GetOrdinal("ConsumedRecords")),

                    ReviewRequiredRecords =
                        reader.GetInt32(
                            reader.GetOrdinal("ReviewRequiredRecords"))
                });

            return rows.ToList();
        }

        public async Task<TestDataPoolConfiguration> SaveConfigurationAsync(
            TestDataPoolConfigurationSaveRequest request,
            Guid userId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestCaseAssignmentId",
                    SqlDbType.Int)
                {
                    Value = request.TestCaseAssignmentId
                },

                new SqlParameter(
                    "@EnvironmentId",
                    SqlDbType.Int)
                {
                    Value = request.EnvironmentId
                },

                new SqlParameter(
                    "@PoolCode",
                    SqlDbType.NVarChar,
                    100)
                {
                    Value = request.PoolCode
                },

                new SqlParameter(
                    "@ScenarioPath",
                    SqlDbType.NVarChar,
                    300)
                {
                    Value = request.ScenarioPath
                },

                new SqlParameter(
                    "@UseDataPool",
                    SqlDbType.Bit)
                {
                    Value = request.UseDataPool
                },

                new SqlParameter(
                    "@UserId",
                    SqlDbType.UniqueIdentifier)
                {
                    Value = userId
                }
            };

            var rows = await _db.ExecuteReaderAsync(
                "aut.usp_TestCaseDataPoolConfigurationSave",
                parameters,
                reader => new TestDataPoolConfiguration
                {
                    TestCaseDataPoolConfigurationId =
                        reader.GetInt32(
                            reader.GetOrdinal(
                                "TestCaseDataPoolConfigurationId")),

                    TestCaseAssignmentId =
                        reader.GetInt32(
                            reader.GetOrdinal("TestCaseAssignmentId")),

                    EnvironmentId =
                        reader.GetInt32(
                            reader.GetOrdinal("EnvironmentId")),

                    PoolCode =
                        reader.GetString(
                            reader.GetOrdinal("PoolCode")),

                    ScenarioPath =
                        reader.GetString(
                            reader.GetOrdinal("ScenarioPath")),

                    UseDataPool =
                        reader.GetBoolean(
                            reader.GetOrdinal("UseDataPool"))
                });

            return rows.First();
        }

        public async Task<IReadOnlyList<TestDataPoolConfiguration>> GetConfigurationsAsync(
            int testCaseAssignmentId,
            int environmentId,
            Guid userId)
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
                    "@EnvironmentId",
                    SqlDbType.Int)
                {
                    Value = environmentId
                },

                new SqlParameter(
                    "@UserId",
                    SqlDbType.UniqueIdentifier)
                {
                    Value = userId
                }
            };

            var rows = await _db.ExecuteReaderAsync(
                "aut.usp_TestCaseDataPoolConfigurationGet",
                parameters,
                reader => new TestDataPoolConfiguration
                {
                    TestCaseDataPoolConfigurationId =
                        reader.GetInt32(
                            reader.GetOrdinal(
                                "TestCaseDataPoolConfigurationId")),

                    TestCaseAssignmentId =
                        reader.GetInt32(
                            reader.GetOrdinal("TestCaseAssignmentId")),

                    EnvironmentId =
                        reader.GetInt32(
                            reader.GetOrdinal("EnvironmentId")),

                    PoolCode =
                        reader.GetString(
                            reader.GetOrdinal("PoolCode")),

                    ScenarioPath =
                        reader.GetString(
                            reader.GetOrdinal("ScenarioPath")),

                    UseDataPool =
                        reader.GetBoolean(
                            reader.GetOrdinal("UseDataPool"))
                });

            return rows.ToList();
        }

        public async Task<bool> ValidateExecutionAsync(
            int executionId,
            int testCaseAssignmentId,
            int environmentId)
        {
            if (executionId <= 0)
            {
                throw new ArgumentException(
                    "ExecutionId must be greater than zero.",
                    nameof(executionId));
            }

            if (testCaseAssignmentId <= 0)
            {
                throw new ArgumentException(
                    "TestCaseAssignmentId must be greater than zero.",
                    nameof(testCaseAssignmentId));
            }

            if (environmentId <= 0)
            {
                throw new ArgumentException(
                    "EnvironmentId must be greater than zero.",
                    nameof(environmentId));
            }

            var parameters = new[]
            {
                new SqlParameter(
                    "@ExecutionId",
                    SqlDbType.Int)
                {
                    Value = executionId
                },

                new SqlParameter(
                    "@TestCaseAssignmentId",
                    SqlDbType.Int)
                {
                    Value = testCaseAssignmentId
                },

                new SqlParameter(
                    "@EnvironmentId",
                    SqlDbType.Int)
                {
                    Value = environmentId
                }
            };

            var rows = await _db.ExecuteReaderAsync(
                "aut.usp_TestDataPoolExecutionValidate",
                parameters,
                reader => new
                {
                    ExecutionId = reader.GetInt32(
                        reader.GetOrdinal("ExecutionId")),

                    TestCaseAssignmentId = reader.GetInt32(
                        reader.GetOrdinal("TestCaseAssignmentId")),

                    EnvironmentId = reader.GetInt32(
                        reader.GetOrdinal("EnvironmentId")),

                    ExecutionStatusId = reader.GetInt32(
                        reader.GetOrdinal("ExecutionStatusId"))
                });

            return rows.Any(row =>
                row.ExecutionId == executionId &&
                row.TestCaseAssignmentId == testCaseAssignmentId &&
                row.EnvironmentId == environmentId &&
                row.ExecutionStatusId == 2);
        }

        public async Task<TestDataPoolReservationResult> ReserveAsync(
            int executionId,
            int testCaseAssignmentId,
            int environmentId,
            string poolCode,
            string scenarioPath)
        {
            if (executionId <= 0 ||
                testCaseAssignmentId <= 0 ||
                environmentId <= 0 ||
                string.IsNullOrWhiteSpace(poolCode) ||
                string.IsNullOrWhiteSpace(scenarioPath))
            {
                throw new ArgumentException(
                    "Valid execution, assignment, environment, pool and scenario are required.");
            }

            var parameters = new[]
            {
                new SqlParameter("@ExecutionId", SqlDbType.Int)
                {
                    Value = executionId
                },
                new SqlParameter("@TestCaseAssignmentId", SqlDbType.Int)
                {
                    Value = testCaseAssignmentId
                },
                new SqlParameter("@EnvironmentId", SqlDbType.Int)
                {
                    Value = environmentId
                },
                new SqlParameter("@PoolCode", SqlDbType.NVarChar, 100)
                {
                    Value = poolCode.Trim()
                },
                new SqlParameter("@ScenarioPath", SqlDbType.NVarChar, 300)
                {
                    Value = scenarioPath.Trim()
                }
            };

            var rows = await _db.ExecuteReaderAsync(
                "aut.usp_TestDataPoolRecordReserve",
                parameters,
                reader => new TestDataPoolReservationResult
                {
                    TestDataPoolReservationId =
                        reader.GetInt64(reader.GetOrdinal("TestDataPoolReservationId")),

                    TestDataPoolId =
                        reader.GetInt32(reader.GetOrdinal("TestDataPoolId")),

                    TestDataPoolRecordId =
                        reader.GetInt64(reader.GetOrdinal("TestDataPoolRecordId")),

                    ExecutionId =
                        reader.GetInt32(reader.GetOrdinal("ExecutionId")),

                    TestCaseAssignmentId =
                        reader.GetInt32(reader.GetOrdinal("TestCaseAssignmentId")),

                    PoolCode =
                        reader.GetString(reader.GetOrdinal("PoolCode")),

                    PoolType =
                        reader.GetString(reader.GetOrdinal("PoolType")),

                    ScenarioPath =
                        reader.GetString(reader.GetOrdinal("ScenarioPath")),

                    RecordKey =
                        reader.GetString(reader.GetOrdinal("RecordKey")),

                    DataJson =
                        reader.GetString(reader.GetOrdinal("DataJson")),

                    ReservationStatus =
                        reader.GetString(reader.GetOrdinal("ReservationStatus")),

                    IsExistingReservation =
                        reader.GetBoolean(reader.GetOrdinal("IsExistingReservation"))
                });

            return rows.FirstOrDefault()
                ?? throw new InvalidOperationException(
                    "Pool reservation returned no record.");
        }

        public async Task<TestDataPoolRecord> InsertRecordAsync(
            int testDataPoolId,
            string recordKey,
            string dataJson,
            Guid userId)
        {
            var parameters = new[]
            {
                new SqlParameter("@TestDataPoolId", SqlDbType.Int)
                {
                    Value = testDataPoolId
                },
                new SqlParameter("@RecordKey", SqlDbType.NVarChar, 200)
                {
                    Value = recordKey
                },
                new SqlParameter("@DataJson", SqlDbType.NVarChar, -1)
                {
                    Value = dataJson
                },
                new SqlParameter("@UserId", SqlDbType.UniqueIdentifier)
                {
                    Value = userId
                }
            };

            var rows = await _db.ExecuteReaderAsync(
                "aut.usp_TestDataPoolRecordInsert",
                parameters,
                reader => new TestDataPoolRecord
                {
                    TestDataPoolRecordId =
                        reader.GetInt64(reader.GetOrdinal("TestDataPoolRecordId")),
                    TestDataPoolId =
                        reader.GetInt32(reader.GetOrdinal("TestDataPoolId")),
                    RecordKey =
                        reader.GetString(reader.GetOrdinal("RecordKey")),
                    DataJson =
                        reader.GetString(reader.GetOrdinal("DataJson")),
                    Status =
                        reader.GetString(reader.GetOrdinal("Status")),
                    IsActive =
                        reader.GetBoolean(reader.GetOrdinal("IsActive"))
                });

            return rows.First();
        }

        public async Task<TestDataPoolRecord> UpdateRecordAsync(
            int testDataPoolId,
            long testDataPoolRecordId,
            string dataJson,
            Guid userId)
        {
            var parameters = new[]
            {
                new SqlParameter("@TestDataPoolRecordId", SqlDbType.BigInt)
                {
                    Value = testDataPoolRecordId
                },
                new SqlParameter("@TestDataPoolId", SqlDbType.Int)
                {
                    Value = testDataPoolId
                },
                new SqlParameter("@DataJson", SqlDbType.NVarChar, -1)
                {
                    Value = dataJson
                },
                new SqlParameter("@UserId", SqlDbType.UniqueIdentifier)
                {
                    Value = userId
                }
            };

            var rows = await _db.ExecuteReaderAsync(
                "aut.usp_TestDataPoolRecordUpdate",
                parameters,
                reader => new TestDataPoolRecord
                {
                    TestDataPoolRecordId =
                        reader.GetInt64(reader.GetOrdinal("TestDataPoolRecordId")),
                    TestDataPoolId =
                        reader.GetInt32(reader.GetOrdinal("TestDataPoolId")),
                    RecordKey =
                        reader.GetString(reader.GetOrdinal("RecordKey")),
                    DataJson =
                        reader.GetString(reader.GetOrdinal("DataJson")),
                    Status =
                        reader.GetString(reader.GetOrdinal("Status")),
                    IsActive =
                        reader.GetBoolean(reader.GetOrdinal("IsActive"))
                });

            return rows.First();
        }

        public async Task<TestDataPoolRecordDeleteResult> DeleteRecordAsync(
            int testDataPoolId,
            long testDataPoolRecordId,
            Guid userId)
        {
            var parameters = new[]
            {
                new SqlParameter("@TestDataPoolRecordId", SqlDbType.BigInt)
                {
                    Value = testDataPoolRecordId
                },
                new SqlParameter("@TestDataPoolId", SqlDbType.Int)
                {
                    Value = testDataPoolId
                },
                new SqlParameter("@UserId", SqlDbType.UniqueIdentifier)
                {
                    Value = userId
                }
            };

            var rows = await _db.ExecuteReaderAsync(
                "aut.usp_TestDataPoolRecordDelete",
                parameters,
                reader => new TestDataPoolRecordDeleteResult
                {
                    TestDataPoolRecordId =
                        reader.GetInt64(reader.GetOrdinal("TestDataPoolRecordId")),
                    IsDeleted =
                        reader.GetBoolean(reader.GetOrdinal("IsDeleted"))
                });

            return rows.First();
        }

        public async Task<TestDataPoolRecordPagedResult> GetRecordsPagedAsync(
            int testDataPoolId,
            int pageNumber,
            int pageSize,
            string? search)
        {
            if (testDataPoolId <= 0)
            {
                throw new ArgumentException(
                    "TestDataPoolId must be greater than zero.",
                    nameof(testDataPoolId));
            }

            pageNumber = Math.Max(1, pageNumber);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var result = new TestDataPoolRecordPagedResult
            {
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            var parameters = new[]
            {
                new SqlParameter("@TestDataPoolId", SqlDbType.Int)
                {
                    Value = testDataPoolId
                },

                new SqlParameter("@PageNumber", SqlDbType.Int)
                {
                    Value = pageNumber
                },

                new SqlParameter("@PageSize", SqlDbType.Int)
                {
                    Value = pageSize
                },

                new SqlParameter("@Search", SqlDbType.NVarChar, 200)
                {
                    Value = string.IsNullOrWhiteSpace(search)
                        ? DBNull.Value
                        : search.Trim()
                }
            };

            await _db.ExecuteMultipleReaderAsync(
                "aut.usp_TestDataPoolRecordGetPaged",
                parameters,
                async reader =>
                {
                    /*
                     * Result set 1:
                     * Total matching records.
                     */
                    if (await reader.ReadAsync())
                    {
                        result.TotalRecords =
                            reader.GetInt32(
                                reader.GetOrdinal("TotalRecords"));
                    }

                    /*
                     * Move to result set 2:
                     * Paginated pool records.
                     */
                    if (await reader.NextResultAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            result.Records.Add(
                                new TestDataPoolRecord
                                {
                                    TestDataPoolRecordId =
                                        reader.GetInt64(
                                            reader.GetOrdinal(
                                                "TestDataPoolRecordId")),

                                    TestDataPoolId =
                                        reader.GetInt32(
                                            reader.GetOrdinal(
                                                "TestDataPoolId")),

                                    RecordKey =
                                        reader.GetString(
                                            reader.GetOrdinal(
                                                "RecordKey")),

                                    DataJson =
                                        reader.GetString(
                                            reader.GetOrdinal(
                                                "DataJson")),

                                    Status =
                                        reader.GetString(
                                            reader.GetOrdinal(
                                                "Status")),

                                    IsActive =
                                        reader.GetBoolean(
                                            reader.GetOrdinal(
                                                "IsActive")),

                                    CreatedOn =
                                        reader.GetDateTime(
                                            reader.GetOrdinal(
                                                "CreatedOn")),

                                    LastModifiedOn =
                                        reader.IsDBNull(
                                            reader.GetOrdinal(
                                                "LastModifiedOn"))
                                            ? null
                                            : reader.GetDateTime(
                                                reader.GetOrdinal(
                                                    "LastModifiedOn"))
                                });
                        }
                    }
                });

            return result;
        }

        public async Task<TestDataPoolRecordResetResult> ResetStatusAsync(
            int testDataPoolId,
            long? testDataPoolRecordId,
            Guid userId)
        {
            if (testDataPoolId <= 0)
            {
                throw new ArgumentException(
                    "TestDataPoolId must be greater than zero.",
                    nameof(testDataPoolId));
            }

            if (testDataPoolRecordId.HasValue &&
                testDataPoolRecordId.Value <= 0)
            {
                throw new ArgumentException(
                    "Invalid TestDataPoolRecordId.",
                    nameof(testDataPoolRecordId));
            }

            var parameters = new[]
            {
                new SqlParameter(
                    "@TestDataPoolId",
                    SqlDbType.Int)
                {
                    Value = testDataPoolId
                },

                new SqlParameter(
                    "@TestDataPoolRecordId",
                    SqlDbType.BigInt)
                {
                    Value = testDataPoolRecordId.HasValue
                        ? testDataPoolRecordId.Value
                        : DBNull.Value
                },

                new SqlParameter(
                    "@UserId",
                    SqlDbType.UniqueIdentifier)
                {
                    Value = userId
                }
            };

            var rows = await _db.ExecuteReaderAsync(
                "aut.usp_TestDataPoolRecordResetStatus",
                parameters,
                reader => new TestDataPoolRecordResetResult
                {
                    TestDataPoolId =
                        reader.GetInt32(
                            reader.GetOrdinal("TestDataPoolId")),

                    TestDataPoolRecordId =
                        reader.IsDBNull(
                            reader.GetOrdinal("TestDataPoolRecordId"))
                            ? null
                            : reader.GetInt64(
                                reader.GetOrdinal("TestDataPoolRecordId")),

                    TotalRecords =
                        reader.GetInt32(
                            reader.GetOrdinal("TotalRecords")),

                    ResetRecords =
                        reader.GetInt32(
                            reader.GetOrdinal("ResetRecords")),

                    SkippedRecords =
                        reader.GetInt32(
                            reader.GetOrdinal("SkippedRecords"))
                });

            return rows.First();
        }
    }
}