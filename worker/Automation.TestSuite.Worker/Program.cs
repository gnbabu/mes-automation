using Automation.TestSuite.Worker.Interfaces;
using Automation.TestSuite.Worker.Models;
using Automation.TestSuite.Worker.Repositories;
using Automation.TestSuite.Worker.Services;
using Automation.TestSuite.Worker.Services.Interfaces;
using Automation.TestSuite.Worker.Workers;
using Serilog;
using Shared.Common;
using Shared.Data;
using Shared.Data.Interfaces;
using Shared.Data.Repositories;
using Shared.Helpers;
using Shared.Options;
using RollingInterval = Serilog.RollingInterval;

var environmentName =
    Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
    ?? "Production";

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "Automation TestSuite Worker Service";
});

builder.Configuration
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile(
        "appsettings.json",
        optional: false,
        reloadOnChange: true)
    .AddJsonFile(
        $"appsettings.{environmentName}.json",
        optional: true,
        reloadOnChange: true)
    .AddEnvironmentVariables();

var logPath =
    builder.Configuration["Serilog:LogPath"];

Log.Logger =
    new LoggerConfiguration()
        .WriteTo.Console()
        .WriteTo.File(
            logPath,
            rollingInterval: RollingInterval.Day)
        .CreateLogger();

builder.Services.AddLogging(logging =>
{
    logging.ClearProviders();
    logging.AddSerilog();
});

builder.Services.Configure<DatabaseOptions>(builder.Configuration.GetSection("DatabaseNew"));

builder.Services.Configure<TestSuiteSettings>(
    builder.Configuration.GetSection("TestSuiteSettings"));

builder.Services.Configure<S3Options>(
    builder.Configuration.GetSection("S3"));

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection("RabbitMQ"));

builder.Services.Configure<WorkerOptions>(
    builder.Configuration.GetSection("Worker"));

builder.Services.AddMemoryCache();
builder.Services.AddSecretsManagerHelper(builder.Configuration);

builder.Services.AddSingleton<IDbConnectionFactory, SqlConnectionFactory>();
builder.Services.AddSingleton<IDbExecutor, DbExecutor>();

builder.Services.AddSingleton<IRabbitMqClient, RabbitMqClientRepository>();

builder.Services.AddSingleton<IS3Storage, S3StorageRepository>();
builder.Services.AddSingleton<ILocalStorage, LocalStorageRepository>();

builder.Services.AddScoped<IDocumentRepository,
    SqlDocumentRepository>();

//
// S3 storage
//
builder.Services.Configure<S3Options>(
    builder.Configuration.GetSection("S3"));

builder.Services.AddSingleton<
    IS3Storage,
    S3StorageRepository>();

builder.Services.AddScoped<SqlDataAccessHelper>();

builder.Services.AddScoped<ITestSuiteRepository,
                           TestSuiteRepository>();

builder.Services.AddScoped<ITestSuiteExtractionService,
                           TestSuiteExtractionService>();

builder.Services.AddScoped<ITestSuiteValidationService,
                           TestSuiteValidationService>();

builder.Services.AddScoped<ITestSuiteActivationService,
                           TestSuiteActivationService>();

builder.Services.AddScoped<ITestSuiteArchiveService,
                           TestSuiteArchiveService>();

builder.Services.AddHostedService<TestSuiteExtractionWorker>();

builder.Services.AddHostedService<BulkTestSuiteImportWorker>();

builder.Services.AddScoped<
    IWorkerLogRepository,
    WorkerLogRepository>();

builder.Services.Configure<HostOptions>(options =>
{
    options.ShutdownTimeout = TimeSpan.FromSeconds(30);
});

var host = builder.Build();

try
{
    host.Run();
}
catch (OperationCanceledException)
{
    // ✅ Normal Windows Service stop
}
catch (Exception ex)
{
    // ✅ Do NOT touch host.Services here
    // The container may already be disposed

    try
    {
        // Optional: write directly to stderr or event log
        Console.Error.WriteLine(
            $"Fatal host error: {ex}");
    }
    finally
    {
        Environment.Exit(1); // ✅ Signal failure to SCM
    }
}
