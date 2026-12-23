using Amazon.S3;
using Amazon.S3.Model;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.WsTrust;
using Org.BouncyCastle.Ocsp;
using Shared.Common;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Options;
using System.Reflection;
using System.Text;

namespace AutomationAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;
    private readonly S3Options _s3opt;
    private readonly RabbitMqOptions _rbopt;

    private readonly IRabbitMqClient _rmq;
    private readonly ILoginCredentialStore _credentialStore;

    private readonly IAmazonS3 _s3Client;

    public HealthController(
        IRabbitMqClient rmq,
        IConfiguration configuration,
        IWebHostEnvironment environment,
        IOptions<RabbitMqOptions> rbopt,
        IOptions<S3Options> s3opt,
        IAmazonS3 s3Client,
        ILoginCredentialStore credentialStore)
    {
        _rmq = rmq;
        _configuration = configuration;
        _environment = environment;
        _s3opt = s3opt.Value;
        _rbopt = rbopt.Value;
        _s3Client = s3Client;
        _credentialStore = credentialStore;
    }

    [HttpGet]
    public async Task<IActionResult> GetHealthAsync(
        CancellationToken cancellationToken)
    {
        string databaseStatus;
        string rabbitMqStatus;
        string s3Status;

        object databaseInfo;
        object rabbitMqInfo;
        object s3Info;

        /*
         * DATABASE HEALTH
         */
        try
        {
            var connectionString =
                _configuration.GetConnectionString(
                    "DefaultConnection");

            await using var connection =
                new SqlConnection(connectionString);

            await connection.OpenAsync(cancellationToken);

            await using var command =
                new SqlCommand(@"
                SELECT
                    @@SERVERNAME AS ServerName,
                    DB_NAME() AS DatabaseName,
                    SYSTEM_USER AS LoginName
            ", connection);

            await using var reader =
                await command.ExecuteReaderAsync(cancellationToken);

            await reader.ReadAsync(cancellationToken);

            databaseStatus = "Healthy";

            databaseInfo = new
            {
                Status = databaseStatus,
                Server = reader["ServerName"]?.ToString(),
                Database = reader["DatabaseName"]?.ToString(),
                Login = reader["LoginName"]?.ToString()
            };
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            databaseStatus = "Failed";

            databaseInfo = new
            {
                Status = databaseStatus,
                Error = ex.Message,
                ExceptionType = ex.GetType().Name
            };
        }

        /*
         * RABBITMQ HEALTH
         */
        try
        {
            await _rmq.HealthCheckAsync();

            rabbitMqStatus = "Healthy";

            rabbitMqInfo = new
            {
                Status = rabbitMqStatus,
                Exchange = _rbopt.Exchange,
                Host = _rbopt.HostName
            };
        }
        catch (Exception ex)
        {
            rabbitMqStatus = "Failed";

            rabbitMqInfo = new
            {
                Status = rabbitMqStatus,
                Error = ex.Message,
                ExceptionType = ex.GetType().Name,
                Host = _rbopt.HostName,
                Exchange = _rbopt.Exchange
            };
        }

        /*
         * S3 HEALTH
         */
        if (!_s3opt.Enabled)
        {
            s3Status = "Disabled";

            s3Info = new
            {
                Status = s3Status,
                Message = "S3 storage is disabled."
            };
        }
        else
        {
            var checks = new List<object>();
            var s3Healthy = true;

            string bucketStatus;
            string? bucketRegion = null;
            string? bucketError = null;

            /*
             * CHECK BUCKET ACCESSIBILITY
             */
            try
            {
                if (string.IsNullOrWhiteSpace(_s3opt.BucketName))
                {
                    throw new InvalidOperationException(
                        "S3:BucketName is not configured.");
                }

                var response =
                    await _s3Client.GetBucketLocationAsync(
                        new GetBucketLocationRequest
                        {
                            BucketName = _s3opt.BucketName
                        },
                        cancellationToken);

                bucketStatus = "Healthy";
                bucketRegion = response.Location?.Value;
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                bucketStatus = "Failed";
                bucketError = ex.Message;
                s3Healthy = false;
            }

            /*
             * STORAGE PREFIXES
             */
            var prefixes = new Dictionary<string, string?>
            {
                ["UserPhoto"] =
                    _s3opt.SubBucketNameUserPhoto,

                ["ExecutionScreenshot"] =
                    _s3opt.SubBucketNameExecutionScreenshot,

                ["TestSuiteIncoming"] =
                    _s3opt.SubBucketNameIncomingTestSuite
            };

            foreach (var prefix in prefixes)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var checkName = prefix.Key;
                var configuredPrefix = prefix.Value;

                if (string.IsNullOrWhiteSpace(configuredPrefix))
                {
                    s3Healthy = false;

                    checks.Add(new
                    {
                        Name = checkName,
                        Status = "Failed",
                        Error = "Storage prefix is not configured."
                    });

                    continue;
                }

                var objectKey =
                    $"{configuredPrefix.Trim('/')}/" +
                    $"health-check/{Guid.NewGuid():N}.txt";

                var uploadStatus = "NotTested";
                var downloadStatus = "NotTested";
                var deleteStatus = "NotTested";

                string? uploadError = null;
                string? downloadError = null;
                string? deleteError = null;

                string? uploadErrorCode = null;
                string? downloadErrorCode = null;
                string? deleteErrorCode = null;

                var objectCreated = false;

                var content =
                    "Automation Portal S3 Health Check";

                /*
                 * TEST UPLOAD
                 */
                try
                {
                    await using var stream =
                        new MemoryStream(
                            Encoding.UTF8.GetBytes(content));

                    await _s3Client.PutObjectAsync(
                        new PutObjectRequest
                        {
                            BucketName = _s3opt.BucketName,
                            Key = objectKey,
                            InputStream = stream,
                            ContentType = "text/plain"
                        },
                        cancellationToken);

                    uploadStatus = "Healthy";
                    objectCreated = true;
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (AmazonS3Exception ex)
                {
                    uploadStatus = "Failed";
                    uploadError = ex.Message;
                    uploadErrorCode = ex.ErrorCode;
                    s3Healthy = false;
                }
                catch (Exception ex)
                {
                    uploadStatus = "Failed";
                    uploadError = ex.Message;
                    s3Healthy = false;
                }

                /*
                 * TEST DOWNLOAD
                 */
                if (objectCreated)
                {
                    try
                    {
                        using var response =
                            await _s3Client.GetObjectAsync(
                                new GetObjectRequest
                                {
                                    BucketName = _s3opt.BucketName,
                                    Key = objectKey
                                },
                                cancellationToken);

                        using var reader =
                            new StreamReader(response.ResponseStream);

                        var downloadedContent =
                            await reader.ReadToEndAsync(
                                cancellationToken);

                        if (downloadedContent != content)
                        {
                            throw new InvalidDataException(
                                "Downloaded content does not match uploaded content.");
                        }

                        downloadStatus = "Healthy";
                    }
                    catch (OperationCanceledException)
                        when (cancellationToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (AmazonS3Exception ex)
                    {
                        downloadStatus = "Failed";
                        downloadError = ex.Message;
                        downloadErrorCode = ex.ErrorCode;
                        s3Healthy = false;
                    }
                    catch (Exception ex)
                    {
                        downloadStatus = "Failed";
                        downloadError = ex.Message;
                        s3Healthy = false;
                    }
                }

                /*
                 * TEST DELETE / CLEANUP
                 *
                 * Only delete the unique health-check object.
                 * A failed PutObject can occasionally leave
                 * an object behind, so attempt cleanup even
                 * when upload was unsuccessful.
                 */
                try
                {
                    await _s3Client.DeleteObjectAsync(
                        new DeleteObjectRequest
                        {
                            BucketName = _s3opt.BucketName,
                            Key = objectKey
                        },
                        CancellationToken.None);

                    deleteStatus = "Healthy";
                }
                catch (AmazonS3Exception ex)
                {
                    deleteStatus = "Failed";
                    deleteError = ex.Message;
                    deleteErrorCode = ex.ErrorCode;
                    s3Healthy = false;
                }
                catch (Exception ex)
                {
                    deleteStatus = "Failed";
                    deleteError = ex.Message;
                    s3Healthy = false;
                }

                /*
                 * PREFIX RESULT
                 */
                var prefixHealthy =
                    uploadStatus == "Healthy" &&
                    downloadStatus == "Healthy" &&
                    deleteStatus == "Healthy";

                if (!prefixHealthy)
                {
                    s3Healthy = false;
                }

                checks.Add(new
                {
                    Name = checkName,
                    Prefix = configuredPrefix,
                    Status =
                        prefixHealthy ? "Healthy" : "Failed",

                    Upload = new
                    {
                        Status = uploadStatus,
                        ErrorCode = uploadErrorCode,
                        Error = uploadError
                    },

                    Download = new
                    {
                        Status = downloadStatus,
                        ErrorCode = downloadErrorCode,
                        Error = downloadError
                    },

                    Delete = new
                    {
                        Status = deleteStatus,
                        ErrorCode = deleteErrorCode,
                        Error = deleteError
                    }
                });
            }

            s3Status =
                s3Healthy ? "Healthy" : "Failed";

            s3Info = new
            {
                Status = s3Status,
                Enabled = true,
                Bucket = _s3opt.BucketName,
                ConfiguredRegion = _s3opt.Region,

                BucketAccess = new
                {
                    Status = bucketStatus,
                    Region = bucketRegion,
                    Error = bucketError
                },

                StorageChecks = checks
            };
        }

        /*
         * AWS SECRETS MANAGER HEALTH
         */
        string secretsStatus;
        object secretsInfo;

        var createStatus = "NotTested";
        var readStatus = "NotTested";
        var updateStatus = "NotTested";
        var deleteStatus2 = "NotTested";

        string? secretsError = null;
        string? cleanupError = null;

        string? secretId = null;

        var prefix2 =
            _configuration["CredentialStorage:Prefix"];

        if (string.IsNullOrWhiteSpace(prefix2))
        {
            secretsStatus = "Failed";

            secretsInfo = new
            {
                Status = secretsStatus,
                Error = "CredentialStorage:Prefix2 is not configured."
            };
        }
        else
        {
            var secretName =
                $"{prefix2.TrimEnd('/')}/health-check/{Guid.NewGuid():N}";

            var initialPassword =
                $"health-{Guid.NewGuid():N}";

            var updatedPassword =
                $"health-{Guid.NewGuid():N}";

            try
            {
                /*
                 * STEP 1: CREATE SECRET
                 */
                var secret = new LoginUserSecret
                {
                    Password = initialPassword,
                    TotpSecret = null
                };

                secretId = await _credentialStore.CreateAsync(
                    secretName,
                    secret);

                createStatus = "Healthy";

                /*
                 * STEP 2: READ SECRET
                 */
                var retrievedSecret =
                    await _credentialStore.GetAsync(secretId);

                if (retrievedSecret?.Password != initialPassword)
                {
                    throw new InvalidOperationException(
                        "Retrieved secret does not match created secret.");
                }

                readStatus = "Healthy";

                /*
                 * STEP 3: UPDATE SECRET
                 */
                var updatedSecret = new LoginUserSecret
                {
                    Password = updatedPassword,
                    TotpSecret = null
                };

                await _credentialStore.UpdateAsync(
                    secretId,
                    updatedSecret);

                /*
                 * Verify updated value.
                 */
                var verifiedSecret =
                    await _credentialStore.GetAsync(secretId);

                if (verifiedSecret?.Password != updatedPassword)
                {
                    throw new InvalidOperationException(
                        "Updated secret verification failed.");
                }

                updateStatus = "Healthy";
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                secretsError = ex.Message;
            }
            finally
            {
                /*
                 * STEP 4: DELETE TEMPORARY SECRET
                 *
                 * Always attempt cleanup if creation succeeded.
                 */
                if (!string.IsNullOrWhiteSpace(secretId))
                {
                    try
                    {
                        await _credentialStore.DeleteAsync(secretId);

                        deleteStatus2 = "Healthy";
                    }
                    catch (Exception ex)
                    {
                        deleteStatus2 = "Failed";
                        cleanupError = ex.Message;
                    }
                }
            }

            secretsStatus =
                createStatus == "Healthy" &&
                readStatus == "Healthy" &&
                updateStatus == "Healthy" &&
                deleteStatus2 == "Healthy"
                    ? "Healthy"
                    : "Failed";

            secretsInfo = new
            {
                Status = secretsStatus,
                Create = createStatus,
                Read = readStatus,
                Update = updateStatus,
                Delete = deleteStatus2,
                Error = secretsError,
                CleanupError = cleanupError
            };
        }


        /*
         * OVERALL HEALTH
         */
        var overallStatus =
            databaseStatus == "Healthy" &&
            rabbitMqStatus == "Healthy" &&
            (s3Status == "Healthy" ||
             s3Status == "Disabled") &&
            secretsStatus == "Healthy"
                ? "Healthy"
                : "Degraded";

        var overallMessage =
            $"Database={databaseStatus}; " +
            $"RabbitMQ={rabbitMqStatus}; " +
            $"S3={s3Status}; " +
            $"SecretsManager={secretsStatus}";

        /*
         * BUILD RESPONSE
         */
        var assembly =
            Assembly.GetExecutingAssembly().GetName();

        var responseBody = new
        {
            Status = overallStatus,
            Message = overallMessage,

            Application = assembly.Name,
            Version = assembly.Version?.ToString(),

            Environment = _environment.EnvironmentName,

            AppSettingsFile =
                _environment.EnvironmentName == "Production"
                    ? "appsettings.json"
                    : $"appsettings.{_environment.EnvironmentName}.json",

            MachineName = Environment.MachineName,
            ServerTimeUtc = DateTime.UtcNow,

            OperatingSystem =
                Environment.OSVersion.ToString(),

            ProcessorCount = Environment.ProcessorCount,

            WorkingSetMB =
                Environment.WorkingSet / 1024 / 1024,

            CurrentDirectory =
                Directory.GetCurrentDirectory(),

            Database = databaseInfo,
            RabbitMQ = rabbitMqInfo,
            S3 = s3Info,
            SecretsManager = secretsInfo
        };

        return Ok(responseBody);
    }

}
