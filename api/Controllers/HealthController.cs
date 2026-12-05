using Amazon.S3;
using Amazon.S3.Model;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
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

    private readonly IAmazonS3 _s3Client;

    public HealthController(
        IRabbitMqClient rmq,
        IConfiguration configuration,
        IWebHostEnvironment environment,
        IOptions<RabbitMqOptions> rbopt,
        IOptions<S3Options> s3opt,
        IAmazonS3 s3Client)
    {
        _rmq = rmq;
        _configuration = configuration;
        _environment = environment;
        _s3opt = s3opt.Value;
        _rbopt = rbopt.Value;
        _s3Client = s3Client;
    }

    [HttpGet]
    public async Task<IActionResult> GetHealthAsync()
    {
        string databaseStatus;
        string rabbitMqStatus;
        string s3Status;

        object databaseInfo;
        object rabbitMqInfo;
        object s3Info;

        try
        {
            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            await using var connection =
                new SqlConnection(connectionString);

            await connection.OpenAsync();

            await using var command =
                new SqlCommand(@"
                SELECT
                    @@SERVERNAME AS ServerName,
                    DB_NAME() AS DatabaseName,
                    SYSTEM_USER AS LoginName
            ", connection);

            await using var reader =
                await command.ExecuteReaderAsync();

            await reader.ReadAsync();

            databaseStatus = "Healthy";

            databaseInfo = new
            {
                Status = databaseStatus,
                Server = reader["ServerName"]?.ToString(),
                Database = reader["DatabaseName"]?.ToString(),
                Login = reader["LoginName"]?.ToString()
            };
        }
        catch (Exception ex)
        {
            databaseStatus = $"Failed: {ex.Message}";

            databaseInfo = new
            {
                Status = "Failed",
                Error = ex.Message,
                ExceptionType = ex.GetType().Name
            };
        }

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
            rabbitMqStatus = $"Failed: {ex.Message}";

            rabbitMqInfo = new
            {
                Status = "Failed",
                Error = ex.Message,
                ExceptionType = ex.GetType().Name,
                Host = _rbopt.HostName,
                Exchange = _rbopt.Exchange
            };
        }

        try
        {
            var responseS3 =
                await _s3Client.GetBucketLocationAsync(
                    new GetBucketLocationRequest
                    {
                        BucketName = _s3opt.BucketName
                    });

            s3Status = "Healthy";

            s3Info = new
            {
                Status = s3Status,
                Bucket = _s3opt.BucketName,
                Region = responseS3.Location?.Value
            };
        }
        catch (Exception ex)
        {
            s3Status = $"Failed: {ex.Message}";

            s3Info = new
            {
                Status = "Failed",
                Bucket = _s3opt.BucketName,
                Error = ex.Message,
                ExceptionType = ex.GetType().Name
            };
        }

        string overallStatus =
            databaseStatus.StartsWith("Healthy") &&
            rabbitMqStatus.StartsWith("Healthy") &&
            s3Status.StartsWith("Healthy")
                ? "Healthy"
                : "Degraded";

        string overallMessage =
            $"Database={databaseStatus}; " +
            $"RabbitMQ={rabbitMqStatus}; " +
            $"S3={s3Status}";

        try
        {
            var response = new
            {
                Status = overallStatus,

                Message = overallMessage,

                Application =
                    Assembly.GetExecutingAssembly()
                        .GetName()
                        .Name,

                Version =
                    Assembly.GetExecutingAssembly()
                        .GetName()
                        .Version?.ToString(),

                Environment =
                    _environment.EnvironmentName,

                AppSettingsFile =
                    _environment.EnvironmentName == "Production"
                        ? "appsettings.json"
                        : $"appsettings.{_environment.EnvironmentName}.json",

                MachineName =
                    Environment.MachineName,

                ServerTimeUtc =
                    DateTime.UtcNow,

                OperatingSystem =
                    Environment.OSVersion.ToString(),

                ProcessorCount =
                    Environment.ProcessorCount,

                WorkingSetMB =
                    Environment.WorkingSet / 1024 / 1024,

                CurrentDirectory =
                    Directory.GetCurrentDirectory(),

                Database = databaseInfo,

                RabbitMQ = rabbitMqInfo,

                S3 = s3Info
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                Status = "Failed",
                Message = "Failed while building health response",
                Error = ex.Message,
                ExceptionType = ex.GetType().Name,

                DatabaseStatus = databaseStatus,
                RabbitMqStatus = rabbitMqStatus,
                S3Status = s3Status
            });
        }
    }

}
