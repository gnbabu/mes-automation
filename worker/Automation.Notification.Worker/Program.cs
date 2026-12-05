using Automation.Notification.Worker.Interfaces;
using Automation.Notification.Worker.Models;
using Automation.Notification.Worker.Repositories;
using Automation.Notification.Worker.Services;
using Automation.Notification.Worker.Workers;

using Microsoft.Extensions.Configuration;

using Serilog;

using Shared.Data;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Data.Repositories;
using Shared.Helpers;
using Shared.Options;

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
    ?? @"C:\Automation\Logs\NotificationWorker-.txt";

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
            rollingInterval: Serilog.RollingInterval.Day)
        .CreateLogger();

builder.Services.AddLogging(logging =>
{
    logging.ClearProviders();
    logging.AddSerilog();
});

//
// Configuration
//
builder.Services.Configure<DatabaseOptions>(builder.Configuration.GetSection("DatabaseNew"));

builder.Services.Configure<NotificationSettings>(
    builder.Configuration.GetSection(
        "NotificationSettings"));

builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection(
        "EmailSettings"));

builder.Services.Configure<DatabaseOptions>(
    builder.Configuration.GetSection(
        "Database"));

//
// Database
//

builder.Services.AddScoped<
    IDbConnectionFactory,
    SqlConnectionFactory>();

builder.Services.AddScoped<
    IDbExecutor,
    DbExecutor>();


// Still required by WorkerLogRepository
builder.Services.AddScoped<
    SqlDataAccessHelper>();
//
// Repositories
//

builder.Services.AddScoped<
    IEmailNotificationRepository,
    SqlEmailNotificationRepository>();

builder.Services.AddScoped<
    IInAppNotificationRepository,
    SqlInAppNotificationRepository>();

builder.Services.AddScoped<
    IWorkerLogRepository,
    WorkerLogRepository>();

//
// Services
//

builder.Services.AddScoped<
    INotificationTemplateService,
    NotificationTemplateService>();

builder.Services.AddScoped<
    IEmailService,
    EmailService>();

//
// Workers
//

builder.Services.AddHostedService<
    NotificationWorker>();

builder.Services.AddHostedService<
    HeartbeatWorker>();

var host = builder.Build();

host.Run();