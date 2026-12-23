using Automation.Schedule.Worker.Helpers;
using Automation.Schedule.Worker.Interfaces;
using Automation.Schedule.Worker.Repositories;
using Automation.Schedule.Worker.Workers;
using Serilog;
using Shared.Common;
using Shared.Data.Interfaces;
using Shared.Data.Repositories;
using Shared.Options;

var environmentName =
    Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
    ?? "Production";

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "Automation Schedule Worker Service";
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

//
// Database
//

builder.Services.AddScoped<
    SqlDataAccessHelper>();

//
// RabbitMQ Configuration
//

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection("RabbitMq"));


builder.Services.AddMemoryCache();
builder.Services.AddSecretsManagerHelper(builder.Configuration);

//
// RabbitMQ
//

builder.Services.AddSingleton<
    IRabbitMqClient,
    RabbitMqClientRepository>();

//
// Repositories
//

builder.Services.AddScoped<
    IExecutionScheduleRepository,
    ExecutionScheduleRepository>();

builder.Services.AddScoped<
    IWorkerLogRepository,
    WorkerLogRepository>();

//
// Worker
//

builder.Services.AddHostedService<
    SchedulerWorker>();

var host = builder.Build();

host.Run();