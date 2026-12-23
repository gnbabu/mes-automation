using Amazon.S3;
using AutomationAPI.Repositories;
using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.Services;
using AutomationAPI.Repositories.TestRunner;
using AutomationAPI.Repositories.Workers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Shared.Common;
using Shared.Data;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Data.Repositories;
using Shared.Data.Services;
using Shared.Options;
using System.Text;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

const string PortalJwtScheme = "PortalJwt";
const string EntraScheme = "Entra";

var configuration = builder.Configuration;


// ------------------------------
// CORS
// ------------------------------
builder.Services.AddCors(options =>
{
    options.AddPolicy(
        "AllowAll",
        policy =>
        {
            policy
                .AllowAnyOrigin()
                .AllowAnyMethod()
                .AllowAnyHeader();
        });
});


// ------------------------------
// Serilog Logging
// ------------------------------

var logPath =
    builder.Configuration["Serilog:LogPath"]
    ?? "Logs/automation-api-.log";

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override(
        "Microsoft",
        Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override(
        "System",
        Serilog.Events.LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(
        logPath,
        rollingInterval: Serilog.RollingInterval.Day,
        retainedFileCountLimit: 30,
        shared: true)
    .CreateLogger();

builder.Logging.ClearProviders();

builder.Services.AddSerilog(
    Log.Logger,
    dispose: true);


// ------------------------------
// Controllers / API
// ------------------------------
builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();


// ------------------------------
// AWS
// ------------------------------
builder.Services.AddAWSService<IAmazonS3>();


// ------------------------------
// Shared Infrastructure
// ------------------------------
builder.Services.AddMemoryCache();

builder.Services.AddSecretsManagerHelper(
    configuration);

builder.Services.AddSingleton<IConfiguration>(
    configuration);

builder.Services.AddSingleton<
    IS3Storage,
    S3StorageRepository>();

builder.Services.AddSingleton<ILocalStorage, LocalStorageRepository>();

builder.Services.AddSingleton<
    IRabbitMqClient,
    RabbitMqClientRepository>();


// ------------------------------
// Database
// ------------------------------
builder.Services.Configure<DatabaseOptions>(
    configuration.GetSection("DatabaseNew"));

builder.Services.AddScoped<
    IDbConnectionFactory,
    SqlConnectionFactory>();

builder.Services.AddScoped<
    IDbExecutor,
    DbExecutor>();

builder.Services.AddScoped<
    SqlDataAccessHelper>();


// ------------------------------
// Application Repositories
// ------------------------------
builder.Services.AddScoped<
    IUserRepository,
    UserRepository>();

builder.Services.AddScoped<
    IAutomationRepository,
    AutomationRepository>();

builder.Services.AddScoped<
    ITestDataRepository,
    TestDataRepository>();

builder.Services.AddScoped<
    ITestSuitesRepository,
    TestSuitesRepository>();

builder.Services.AddScoped<
    ITestScreenshotRepository,
    TestScreenshotRepository>();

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
    IReleaseRepository,
    ReleaseRepository>();

builder.Services.AddScoped<
    IEnvironmentRepository,
    EnvironmentRepository>();

builder.Services.AddScoped<
    ILoginUserRepository,
    LoginUserRepository>();

builder.Services.AddScoped<
    IRecurringScheduleRepository,
    RecurringScheduleRepository>();

builder.Services.AddScoped<
    IActivityLogRepository,
    ActivityLogRepository>();

builder.Services.AddScoped<
    ITestSuiteRepository,
    TestSuiteRepository>();

builder.Services.AddScoped<
    IDashboardRepository,
    DashboardRepository>();

builder.Services.AddScoped<
    IExecutionRepository,
    ExecutionRepository>();

builder.Services.AddScoped<
    IEmailNotificationRepository,
    SqlEmailNotificationRepository>();

builder.Services.AddScoped<
    IInAppNotificationRepository,
    SqlInAppNotificationRepository>();

builder.Services.AddScoped<
    ITestCaseRepository,
    TestCaseRepository>();

builder.Services.AddScoped<
    IReleaseManagementRepository,
    ReleaseManagementRepository>();

builder.Services.AddScoped<
    INavigationRepository,
    NavigationRepository>();

builder.Services.AddScoped<
    IDocumentRepository,
    SqlDocumentRepository>();

builder.Services.AddScoped<
    IExecutionScreenshotRepository,
    ExecutionScreenshotRepository>();

builder.Services.AddScoped<
    IExecutionVideoRepository,
    ExecutionVideoRepository>();


// ------------------------------
// Application Services
// ------------------------------
builder.Services.AddScoped<
    IAuthService,
    AuthService>();

builder.Services.AddScoped<
    TestDataService>();

builder.Services.AddScoped<
    IReleaseFileService,
    ReleaseFileService>();

builder.Services.AddScoped<
    IReleaseReadinessService,
    ReleaseReadinessService>();

builder.Services.AddScoped<
    IActivityLogService,
    ActivityLogService>();

builder.Services.AddScoped<
    INotificationService,
    NotificationService>();

builder.Services.AddScoped<
    INavigationService,
    NavigationService>();

builder.Services.AddScoped<
    ITestRunner,
    NUnitEngineTestRunner>();

builder.Services.AddScoped<LoginAliasAssignmentStatusService>();

builder.Services.AddScoped<
    ServiceTokenGenerator>();

builder.Services.AddScoped<
    ITestDataPoolRepository,
    TestDataPoolRepository>();

builder.Services.AddDataProtection();

var credentialProvider =
    builder.Configuration[
        "CredentialStorage:Provider"];

if (string.Equals(
    credentialProvider,
    "Local",
    StringComparison.OrdinalIgnoreCase))
{

    builder.Services.AddScoped<
        ILoginCredentialStore,
        LocalLoginCredentialStore>();
}
else if (string.Equals(
    credentialProvider,
    "AWS",
    StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<
        ILoginCredentialStore,
        AwsLoginCredentialStore>();
}
else
{
    throw new InvalidOperationException(
        "CredentialStorage:Provider must be AWS or Local.");
}

builder.Services.AddHttpClient<
    IGraphProfileService,
    GraphProfileService>();

// ------------------------------
// Options
// ------------------------------
builder.Services.Configure<TestSuiteSettings>(
    configuration.GetSection(
        "TestSuiteSettings"));

builder.Services.Configure<S3Options>(
    configuration.GetSection(
        "S3"));

builder.Services.Configure<RabbitMqOptions>(
    configuration.GetSection(
        "RabbitMQ"));

builder.Services.Configure<
    ExecutionScreenshotDocumentOptions>(
        configuration.GetSection(
            "Documents:ExecutionScreenshot"));

builder.Services.Configure<
    NotificationSettings>(
        configuration.GetSection(
            "NotificationSettings"));

builder.Services.Configure<CredentialStorageOptions>(
    builder.Configuration.GetSection(
        CredentialStorageOptions.SectionName));

// ------------------------------
// Hosted Services
// ------------------------------
builder.Services.AddHostedService<
    ExploreCacheWarmupWorker>();


// ------------------------------
// Authentication Configuration
// ------------------------------

// Existing Automation Portal JWT
var portalJwtIssuer =
    configuration["JWTKey:ValidIssuer"]
    ?? throw new InvalidOperationException(
        "JWTKey:ValidIssuer is not configured.");

var portalJwtAudience =
    configuration["JWTKey:ValidAudience"]
    ?? throw new InvalidOperationException(
        "JWTKey:ValidAudience is not configured.");

var portalJwtSecret =
    configuration["JWTKey:Secret"]
    ?? throw new InvalidOperationException(
        "JWTKey:Secret is not configured.");


// Microsoft Entra
var entraTenantId =
    configuration["AzureAd:TenantId"]
    ?? throw new InvalidOperationException(
        "AzureAd:TenantId is not configured.");

var entraClientId =
    configuration["AzureAd:ClientId"]
    ?? throw new InvalidOperationException(
        "AzureAd:ClientId is not configured.");

var entraScope =
    configuration["AzureAd:Scope"]
    ?? throw new InvalidOperationException(
        "AzureAd:Scope is not configured.");

var entraAuthority =
    $"https://login.microsoftonline.com/" +
    $"{entraTenantId}/v2.0";

var entraIssuer =
    $"https://login.microsoftonline.com/" +
    $"{entraTenantId}/v2.0";


// ------------------------------
// Authentication
// ------------------------------
builder.Services
    .AddAuthentication(options =>
    {
        // Portal JWT remains the default for
        // all existing [Authorize] endpoints.
        options.DefaultAuthenticateScheme =
            PortalJwtScheme;

        options.DefaultChallengeScheme =
            PortalJwtScheme;
    })

    // ------------------------------------------
    // Automation Portal JWT
    // ------------------------------------------
    .AddJwtBearer(
        PortalJwtScheme,
        options =>
        {
            options.SaveToken = true;

            options.RequireHttpsMetadata =
                !builder.Environment.IsDevelopment();

            options.TokenValidationParameters =
                new TokenValidationParameters
                {
                    ValidateIssuer = true,

                    ValidateAudience = true,

                    ValidateIssuerSigningKey = true,

                    ValidateLifetime = true,

                    ValidIssuer =
                        portalJwtIssuer,

                    ValidAudience =
                        portalJwtAudience,

                    IssuerSigningKey =
                        new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(
                                portalJwtSecret)),

                    ClockSkew =
                        TimeSpan.Zero
                };
        })

    // ------------------------------------------
    // Microsoft Entra access token
    // ------------------------------------------
    .AddJwtBearer(
        EntraScheme,
        options =>
        {
            options.Authority =
                entraAuthority;

            options.Audience =
                entraClientId;

            options.RequireHttpsMetadata =
                true;

            // Keep native Entra claim names:
            // oid, tid, preferred_username, scp.
            options.MapInboundClaims =
                false;

            options.SaveToken =
                false;

            options.TokenValidationParameters =
                new TokenValidationParameters
                {
                    ValidateIssuer = true,

                    ValidateAudience = true,

                    ValidateIssuerSigningKey = true,

                    ValidateLifetime = true,

                    ValidIssuer =
                        entraIssuer,

                    ValidAudience =
                        entraClientId,

                    ClockSkew =
                        TimeSpan.FromMinutes(2),

                    NameClaimType =
                        "name",

                    RoleClaimType =
                        "roles"
                };
        });


// ------------------------------
// Authorization
// ------------------------------
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(
        "EntraSso",
        policy =>
        {
            policy.AddAuthenticationSchemes(
                EntraScheme);

            policy.RequireAuthenticatedUser();

            policy.RequireAssertion(context =>
            {
                var scopes =
                    context.User
                        .FindFirst("scp")
                        ?.Value;

                if (string.IsNullOrWhiteSpace(
                    scopes))
                {
                    return false;
                }

                return scopes
                    .Split(
                        ' ',
                        StringSplitOptions
                            .RemoveEmptyEntries)
                    .Contains(
                        entraScope,
                        StringComparer
                            .OrdinalIgnoreCase);
            });
        });
});


// ------------------------------
// Swagger
// ------------------------------
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc(
        "v1",
        new OpenApiInfo
        {
            Title = "Automation API",
            Version = "v1"
        });

    c.AddSecurityDefinition(
        "Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",

            Type =
                SecuritySchemeType.ApiKey,

            Scheme = "Bearer",

            BearerFormat = "JWT",

            In =
                ParameterLocation.Header,

            Description =
                "Enter 'Bearer' followed by your token."
        });

    c.AddSecurityRequirement(
        new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference =
                        new OpenApiReference
                        {
                            Type =
                                ReferenceType.SecurityScheme,

                            Id =
                                "Bearer"
                        }
                },

                Array.Empty<string>()
            }
        });
});


// ------------------------------
// Build
// ------------------------------
var app = builder.Build();
app.UseSerilogRequestLogging();

// ------------------------------
// HTTP Pipeline
// ------------------------------
app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();

app.UseHttpMethodOverride();

app.UseRouting();

app.UseCors(
    "AllowAll");

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();