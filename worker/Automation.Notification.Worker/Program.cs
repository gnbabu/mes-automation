using Automation.Notification.Worker.Interfaces;
using Automation.Notification.Worker.Models;
using Automation.Notification.Worker.Repositories;
using Automation.Notification.Worker.Services;
using Automation.Notification.Worker.Workers;
using Serilog;
using Shared.Data;
using Shared.Common;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Data.Repositories;
using Shared.Helpers;
using Shared.Options;

var environmentName =
    Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
    ?? "Production";

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "Automation Notification Worker Service";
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

var logPath = builder.Configuration["Serilog:LogPath"];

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

builder.Services.AddMemoryCache();
builder.Services.AddSecretsManagerHelper(builder.Configuration);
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

builder.Services.Configure<S3Options>(
    builder.Configuration.GetSection("S3"));

builder.Services.Configure<DatabaseOptions>(
    builder.Configuration.GetSection(
        "Database"));

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection("RabbitMq"));

builder.Services.AddSingleton<
    IRabbitMqClient,
    RabbitMqClientRepository>();


builder.Services.AddSingleton<IS3Storage, S3StorageRepository>();
builder.Services.AddSingleton<ILocalStorage, LocalStorageRepository>();

builder.Services.AddScoped<IDocumentRepository,
    SqlDocumentRepository>();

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

builder.Services.AddScoped<
    IWorkflowReportRepository,
    SqlWorkflowReportRepository>();

builder.Services.AddScoped<
    IWorkflowReportRenderer,
    WorkflowReportRenderer>();

builder.Services.AddScoped<
    IWorkflowReportService,
    WorkflowReportService>();

//
// Workers
//

builder.Services.AddHostedService<
    WorkflowReportDispatchPublisher>();

builder.Services.AddHostedService<
    NotificationWorker>();

builder.Services.AddHostedService<
    HeartbeatWorker>();

builder.Services.AddHostedService<
    WorkflowReportWorker>();

var host = builder.Build();

host.Run();