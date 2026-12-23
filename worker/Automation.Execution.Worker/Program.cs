using Automation.Execution.Worker.Helpers;
using Automation.Execution.Worker.Interfaces;
using Automation.Execution.Worker.Models;
using Automation.Execution.Worker.Repositories;
using Automation.Execution.Worker.Services;
using Automation.Execution.Worker.TestRunner;
using Automation.Execution.Worker.Workers;
using Serilog;
using Shared.Common;
using Shared.Data.Interfaces;
using Shared.Data.Repositories;
using Shared.Options;

//
// NUnit CHILD PROCESS MODE
//
// When the Execution Worker launches itself with
// --nunit-child, execute NUnit without starting
// the Windows service or RabbitMQ consumers.
//
if (args.Length == 2 &&
    string.Equals(
        args[0],
        "--nunit-child",
        StringComparison.OrdinalIgnoreCase))
{
    Environment.ExitCode =
        await NUnitChildProcess.RunAsync(args[1]);

    return;
}


var environmentName =
    Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
    ?? "Production";

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "Automation Execution Worker Service";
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
// Configuration
//

builder.Services.Configure<TestExecutionSettings>(
    builder.Configuration.GetSection(
        "TestExecutionSettings"));

builder.Services.Configure<TestRuntimeSettings>(
    builder.Configuration.GetSection(
        "TestRuntime"));

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(
        "RabbitMq"));

builder.Services.AddMemoryCache();
builder.Services.AddSecretsManagerHelper(builder.Configuration);

//
// Database
//

builder.Services.AddScoped<
    SqlDataAccessHelper>();

//
// Repositories
//

builder.Services.AddScoped<
    ITestCaseAssignmentRepository,
    TestCaseAssignmentRepository>();

builder.Services.AddScoped<
    ITestCaseExecutionQueueRepository,
    TestCaseExecutionQueueRepository>();

builder.Services.AddScoped<
    ITestCaseExecutionLogRepository,
    TestCaseExecutionLogRepository>();

builder.Services.AddScoped<
    IWorkerLogRepository,
    WorkerLogRepository>();

//
// Services
//

builder.Services.AddScoped<
    ServiceTokenGenerator>();

builder.Services.AddScoped<
    ITestRunner,
    NUnitEngineTestRunner>();

builder.Services.AddScoped<
    IExecutionRepository,
    ExecutionRepository>();

builder.Services.AddSingleton<
    IRabbitMqClient,
    RabbitMqClientRepository>();

builder.Services.AddScoped<
    IWorkflowExecutionService,
    WorkflowExecutionService>();
//
// Worker
//

builder.Services.AddHostedService<
    ImmediateExecutionWorker>();
if (builder.Configuration.GetValue<bool>(
    "ExecutionDispatch:Enabled", false))
{
    builder.Services
        .AddHostedService<ExecutionDispatchPublisher>();
}
if (builder.Configuration.GetValue<bool>(
    "WorkflowReconciliation:Enabled", false))
{
    builder.Services
        .AddHostedService<WorkflowReconciliationWorker>();
}
builder.Services.AddHostedService<
    HeartbeatWorker>();

var host = builder.Build();

host.Run();