using Automation.Cleanup.Worker.Interfaces;
using Automation.Cleanup.Worker.Models;
using Automation.Cleanup.Worker.Repositories;
using Automation.Cleanup.Worker.Services;
using Automation.Cleanup.Worker.Workers;

using Serilog;

using Shared.Helpers;

var environmentName =
    Environment.GetEnvironmentVariable("EnvironmentName")
    ?? "DEV";

var builder = Host.CreateApplicationBuilder(args);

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

//
// Logging
//

var logPath =
    builder.Configuration["Logging:Serilog"]
    ?? @"C:\Automation\Logs\CleanupWorker-.txt";

var logDirectory =
    Path.GetDirectoryName(logPath);

if (!string.IsNullOrWhiteSpace(logDirectory))
{
    Directory.CreateDirectory(logDirectory);
}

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

//
// Configuration
//

builder.Services.Configure<CleanupSettings>(
    builder.Configuration.GetSection(
        "CleanupSettings"));

//
// Database
//

builder.Services.AddScoped<
    SqlDataAccessHelper>();

//
// Repositories
//

builder.Services.AddScoped<
    ICleanupRepository,
    CleanupRepository>();

builder.Services.AddScoped<
    IWorkerLogRepository,
    WorkerLogRepository>();

//
// Services
//

builder.Services.AddScoped<
    ICleanupService,
    CleanupService>();

builder.Services.AddScoped<
    CleanupCacheService>();

//
// Worker
//

builder.Services.AddHostedService<
    CleanupWorker>();

var host = builder.Build();

host.Run();