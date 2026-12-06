using FamilyTree.API.Middleware;
using FamilyTree.API.Services;
using FamilyTree.Application.Behaviors;
using FamilyTree.Application.Authorization;
using FamilyTree.Application.Interfaces;
using FamilyTree.Application.Mappings;
using FamilyTree.Infrastructure;
using FamilyTree.Infrastructure.Data;
using FamilyTree.Infrastructure.Services;
using Asp.Versioning;
using FluentValidation;
using Hangfire;
using Hangfire.SqlServer;
using MediatR;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using System.Text;
using System.Threading.RateLimiting;
using System.Security.Claims;
using Microsoft.Data.SqlClient;
using System.Reflection;
using Hangfire.Dashboard;

var builder = WebApplication.CreateBuilder(args);

// Serilog Configuration
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.File("logs/app-log-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<FamilyBackgroundJobs>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<IFamilyAccessService, FamilyAccessService>();
builder.Services.AddScoped<FamilyAccessFilter>();
builder.Services.AddScoped<InitialAdminProvisioner>();

// Add AutoMapper
builder.Services.AddAutoMapper(typeof(MappingProfile));

// Add MediatR and FluentValidation
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(MappingProfile).Assembly);
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
});
builder.Services.AddValidatorsFromAssembly(typeof(MappingProfile).Assembly);

// Add Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = jwtSettings["SecretKey"];
if (string.IsNullOrWhiteSpace(secretKey) || Encoding.UTF8.GetByteCount(secretKey) < 32)
{
    throw new InvalidOperationException(
        "JwtSettings:SecretKey is missing or shorter than 32 bytes. Set it outside source control, " +
        "for example with 'dotnet user-secrets set JwtSettings:SecretKey <random value>' or the " +
        "JwtSettings__SecretKey environment variable.");
}
var issuer = jwtSettings["Issuer"] ?? "FamilyTree.API";
var audience = jwtSettings["Audience"] ?? "FamilyTree.Client";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey ?? "")),
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidIssuer = issuer,
        ValidAudience = audience,
        ValidateLifetime = true
    };
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var userIdValue = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var securityStamp = context.Principal?.FindFirstValue("security_stamp");
            if (!Guid.TryParse(userIdValue, out var userId) || string.IsNullOrEmpty(securityStamp))
            {
                context.Fail("The access token is no longer valid.");
                return;
            }

            var dbContext = context.HttpContext.RequestServices.GetRequiredService<FamilyTreeDbContext>();
            var isCurrent = await dbContext.Users.AsNoTracking()
                .AnyAsync(user => user.Id == userId && user.IsActive && user.SecurityStamp == securityStamp,
                    context.HttpContext.RequestAborted);
            if (!isCurrent)
                context.Fail("The access token is no longer valid.");
        }
    };
});

// Add Authorization
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    // Family-level permissions are enforced by FamilyAccessFilter (per family, per request).
    // The JWT carries platform roles only, so family role names must not be used in policies.
});

// API versioning
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
});
builder.Services.AddEndpointsApiExplorer();

// Add CORS
var configuredCorsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
var allowedCorsOrigins = configuredCorsOrigins
    .Concat(new[]
    {
        "http://localhost:5173",
        "http://127.0.0.1:5173",
        "http://localhost:5174",
        "http://127.0.0.1:5174"
    })
    .Where(origin => !string.IsNullOrWhiteSpace(origin))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReact", builder =>
    {
        builder.WithOrigins(allowedCorsOrigins)
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

builder.Services.AddControllers();
builder.Services.AddHttpClient("FamilyAI", client => client.Timeout = TimeSpan.FromSeconds(45));

// Distributed caching using Redis
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
    options.InstanceName = "FamilyTree:";
});

// Background jobs using Hangfire
builder.Services.AddHangfire(config =>
{
    config.UseSimpleAssemblyNameTypeSerializer();
    config.UseRecommendedSerializerSettings();
    config.UseSqlServerStorage(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        new SqlServerStorageOptions
        {
            CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
            SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
            QueuePollInterval = TimeSpan.Zero,
            UseRecommendedIsolationLevel = true,
            DisableGlobalLocks = true
        });
});
builder.Services.AddHangfireServer();

// Health checks
builder.Services
    .AddHealthChecks()
    .AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy());

// Rate limiting
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var path = context.Request.Path.Value ?? string.Empty;
        var isSensitiveAuthEndpoint =
            path.Contains("/auth/register", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/auth/login", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/auth/forgot-password", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/auth/reset-password", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/auth/resend-verification", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/auth/verify-email", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/auth/change-password", StringComparison.OrdinalIgnoreCase);
        var userId = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var partitionKey = isSensitiveAuthEndpoint
            ? $"auth:{clientIp}"
            : context.User.Identity?.IsAuthenticated == true && !string.IsNullOrWhiteSpace(userId)
                ? $"user:{userId}"
                : $"ip:{clientIp}";
        var permitLimit = isSensitiveAuthEndpoint ? 10 : 120;

        return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromMinutes(1),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });
});

// OpenTelemetry
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("FamilyTree.API"))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddOtlpExporter())
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddRuntimeInstrumentation()
        .AddHttpClientInstrumentation()
        .AddOtlpExporter());

// ============== ENHANCED SWAGGER/OPENAPI CONFIGURATION ==============
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Family Tree Management API",
        Version = "v1",
        Description = @"
# Family Tree Management System API

## Overview
A comprehensive RESTful API for managing family trees, including persons, relationships, families, and documents.

## Features
- **Authentication & Authorization**: JWT-based authentication with role-based access control
- **Family Management**: Create, read, update, and delete family records
- **Person Management**: Manage individual persons with detailed information
- **Relationship Tracking**: Define and query complex family relationships
- **Document Storage**: Upload and manage family documents
- **Family Tree Visualization**: Generate hierarchical family tree structures

## Authorization Roles
- **Admin**: Platform administrator (administration and audit endpoints, access to every family)
- **User**: Every registered user. Access to a family comes from ownership or a family share
  (FamilyOwner, FamilyAdmin, Editor, Contributor, Viewer, Guest), checked on every request

## Getting Started
1. Register a new user account via /api/v1/Auth/register
2. Login to receive a JWT token via /api/v1/Auth/login
3. Click the 'Authorize' button and enter: Bearer {your-token}
4. Start exploring the API endpoints!
        ",
        Contact = new OpenApiContact
        {
            Name = "Family Tree Support",
            Email = "support@familytree.com"
        },
        License = new OpenApiLicense
        {
            Name = "MIT License",
            Url = new Uri("https://opensource.org/licenses/MIT")
        }
    });

    // Add JWT Authentication to Swagger
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = @"JWT Authorization header using the Bearer scheme. 
                      
Enter 'Bearer' [space] and then your token in the text input below.

Example: 'Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...'",
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        BearerFormat = "JWT",
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecuritySchemeReference("Bearer", document),
            new List<string>()
        }
    });

    // Include XML comments if available
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
    }

    // Additional Swagger options
    c.DescribeAllParametersInCamelCase();
    c.CustomSchemaIds(type => type.FullName);
});

var app = builder.Build();

var recurringJobManager = app.Services.GetRequiredService<IRecurringJobManager>();
recurringJobManager.AddOrUpdate<FamilyBackgroundJobs>("generate-thumbnails", jobs => jobs.GenerateThumbnails(), Cron.Hourly);
recurringJobManager.AddOrUpdate<FamilyBackgroundJobs>("birthday-notifications", jobs => jobs.SendBirthdayNotifications(), Cron.Hourly);
// Hourly so each family's local date is reached in its own time zone; the unique occurrence key prevents repeats.
recurringJobManager.AddOrUpdate<FamilyBackgroundJobs>("anniversary-notifications", jobs => jobs.SendAnniversaryNotifications(CancellationToken.None), Cron.Hourly);
recurringJobManager.AddOrUpdate<FamilyBackgroundJobs>("rebuild-family-tree-cache", jobs => jobs.RebuildFamilyTreeCache(), Cron.Hourly);
recurringJobManager.AddOrUpdate<FamilyBackgroundJobs>("scheduled-family-backups", jobs => jobs.CreateScheduledFamilyBackups(CancellationToken.None), Cron.Daily);
recurringJobManager.AddOrUpdate<FamilyBackgroundJobs>("purge-expired-documents", jobs => jobs.PurgeExpiredDocuments(CancellationToken.None), Cron.Daily);
recurringJobManager.AddOrUpdate<FamilyBackgroundJobs>("rebuild-person-search-index", jobs => jobs.RebuildSearchIndex(CancellationToken.None), Cron.Daily);

// Swagger is for development only unless Swagger:Enabled is set explicitly.
var swaggerEnabled = app.Environment.IsDevelopment() || builder.Configuration.GetValue<bool>("Swagger:Enabled");
if (swaggerEnabled)
{
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Family Tree Management API v1");
    c.RoutePrefix = string.Empty; // Set Swagger UI at the app's root
    c.DocumentTitle = "Family Tree API Documentation";
    c.DefaultModelsExpandDepth(2);
    c.DefaultModelRendering(Swashbuckle.AspNetCore.SwaggerUI.ModelRendering.Example);
    c.DisplayRequestDuration();
    c.EnableDeepLinking();
    c.EnableFilter();
    c.ShowExtensions();
});
}

app.UseHttpsRedirection();

// Shared request/response debug logging for all API calls
app.UseMiddleware<RequestResponseLoggingMiddleware>();

// Apply CORS policy
app.UseCors("AllowReact");
app.UseSerilogRequestLogging();

// Global exception handling middleware
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
// Hangfire Dashboard with simple authorization
app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = new[] { new HangfireAuthorizationFilter() }
});

app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications");
app.MapHealthChecks("/health");
if (swaggerEnabled)
{
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}

// Database Migration with Error Handling
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<FamilyTreeDbContext>();
        var pendingMigrations = context.Database.GetPendingMigrations();

        if (pendingMigrations.Any())
        {
            Log.Information("Applying {Count} pending migrations: {Migrations}",
                pendingMigrations.Count(), string.Join(", ", pendingMigrations));
            context.Database.Migrate();
            Log.Information("Database migrations applied successfully");
        }
        else
        {
            Log.Information("Database is up to date. No pending migrations.");
        }

        await services.GetRequiredService<InitialAdminProvisioner>().ProvisionAsync();
    }
    catch (Exception ex)
    {
        Log.Error(ex, "An error occurred while migrating the database");

        if (app.Environment.IsDevelopment())
        {
            Log.Warning("In development mode - consider running: dotnet ef database drop --force && dotnet ef database update");
        }

        throw;
    }
}

try
{
    Log.Information("Starting Family Tree API at {Time}", DateTime.UtcNow);
    if (swaggerEnabled)
        Log.Information("Swagger UI is enabled at the application root.");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
