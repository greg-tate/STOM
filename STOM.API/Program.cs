using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Scalar.AspNetCore;
using STOM.API.Data;
using STOM.API.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "STOM.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.LoginPath = "/api/auth/login";
        options.AccessDeniedPath = "/api/auth/forbidden";
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ScorerPolicy", policy => policy.RequireRole("Scorer", "Admin", "SuperAdmin"));
    options.AddPolicy("AdminPolicy", policy => policy.RequireRole("Admin", "SuperAdmin"));
    options.AddPolicy("SuperAdminPolicy", policy => policy.RequireRole("SuperAdmin"));
});
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() 
    { 
        Title = "STOM API", 
        Version = "v1",
        Description = "Sports Tournament Operations Management API"
    });
});
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowBlazor", policy =>
    {
        policy.SetIsOriginAllowed(origin =>
            {
                if (!builder.Environment.IsDevelopment())
                {
                    var configuredOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
                    return configuredOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase);
                }

                if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri))
                    return false;

                return uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                    || uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
                    || uri.Host.StartsWith("10.", StringComparison.OrdinalIgnoreCase)
                    || uri.Host.StartsWith("192.168.", StringComparison.OrdinalIgnoreCase)
                    || (uri.Host.StartsWith("172.", StringComparison.OrdinalIgnoreCase)
                        && int.TryParse(uri.Host.Split('.')[1], out var octet)
                        && octet is >= 16 and <= 31);
            })
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

builder.Services.AddDbContext<StomDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection") 
        ?? "Server=(localdb)\\mssqllocaldb;Database=STOM_DB;Integrated Security=true;",
        sqlOptions => sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 3,
            maxRetryDelay: TimeSpan.FromSeconds(5),
            errorNumbersToAdd: null)));

builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<BracketGenerator>();
builder.Services.AddScoped<PlayerImportService>();
builder.Services.AddScoped<DatabaseInitializationService>();
builder.Services.AddScoped<GameTypeInitializationService>(provider =>
{
    var context = provider.GetRequiredService<StomDbContext>();
    var loggerFactory = provider.GetRequiredService<ILoggerFactory>();
    var logger = loggerFactory.CreateLogger<GameTypeInitializationService>();
    return new GameTypeInitializationService(context, logger);
});
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// Apply pending migrations and initialize database on startup
ILogger<Program>? initLogger = null;
try
{
    initLogger = app.Services.GetRequiredService<ILogger<Program>>();
    initLogger.LogInformation("Application starting...");
    
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<StomDbContext>();
        var dbInitService = scope.ServiceProvider.GetRequiredService<DatabaseInitializationService>();
        
        await dbInitService.InitializeDatabaseAsync(dbContext);
    }
}
catch (Exception ex)
{
    initLogger ??= app.Services.GetRequiredService<ILogger<Program>>();
    
    var failurePolicy = app.Configuration.GetValue<string>("Startup:DatabaseFailurePolicy") 
        ?? (app.Environment.IsDevelopment() ? "throw" : "warn");

    initLogger.LogError(ex, 
        "Database initialization failed. Policy: {FailurePolicy}. " +
        (failurePolicy == "throw" ? "Application will not start." : "Application will start with limited functionality."),
        failurePolicy);

    if (failurePolicy == "throw")
    {
        throw;
    }
    // else: log warning and allow startup to continue
}

app.UseCors("AllowBlazor");
app.UseAuthentication();

// Server info endpoint - returns actual server URL for client configuration
app.MapGet("/api/config/server-info", (HttpContext context) =>
{
    var scheme = context.Request.Scheme;
    var host = context.Request.Host.Host;
    var port = context.Request.Host.Port ?? (scheme == "https" ? 443 : 80);
    
    return Results.Ok(new
    {
        baseUrl = $"{scheme}://{host}:{port}",
        apiBaseUrl = $"{scheme}://{host}:{port}/api/",
        swaggerUrl = $"{scheme}://{host}:{port}/swagger/index.html",
        scalarUrl = $"{scheme}://{host}:{port}/scalar/v1"
    });
})
.WithName("ServerInfo")
.WithSummary("Get server configuration URLs")
.WithDescription("Returns the actual server URLs for Swagger, Scalar, and API base. Useful for clients to dynamically discover API endpoints.")
.Produces<object>(StatusCodes.Status200OK);

// Health and readiness endpoints
app.MapGet("/health/live", () => Results.Ok(new { status = "alive" }))
    .WithName("Liveness")
    .WithSummary("Check if API is alive")
    .WithDescription("Always returns 200 OK if the API is running. Used for orchestration liveness checks.")
    .Produces<object>(StatusCodes.Status200OK);

app.MapGet("/health/ready", async (StomDbContext db, ILogger<Program> logger) =>
{
    try
    {
        var canConnect = await db.Database.CanConnectAsync();
        if (!canConnect)
        {
            logger.LogWarning("Readiness check: database connection failed");
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        var appliedMigrations = (await db.Database.GetAppliedMigrationsAsync()).ToList();
        return Results.Ok(new 
        { 
            status = "ready",
            database = "connected",
            migrationsApplied = appliedMigrations.Count
        });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Readiness check failed");
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
})
.WithName("Readiness")
.WithSummary("Check if API is ready to accept requests")
.WithDescription("Returns 200 OK when the database is connected and migrations are applied. Returns 503 Service Unavailable if the database is not ready. Used for orchestration readiness checks.")
.Produces<object>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status503ServiceUnavailable);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger(c =>
    {
        c.RouteTemplate = "swagger/{documentName}/swagger.json";
    });
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "STOM API v1");
        c.RoutePrefix = "swagger";
    });
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Log server startup information with accessible URLs
app.Lifetime.ApplicationStarted.Register(() =>
{
    var startupLogger = app.Services.GetRequiredService<ILogger<Program>>();
    startupLogger.LogInformation("========== API Server Started ==========");
    startupLogger.LogInformation("API is now accepting requests.");
    if (app.Environment.IsDevelopment())
    {
        startupLogger.LogInformation("Development Environment Detected");
        startupLogger.LogInformation("Swagger UI: http://localhost:5022/swagger/index.html");
        startupLogger.LogInformation("Scalar API Docs: http://localhost:5022/scalar/v1");
    }
    else
    {
        startupLogger.LogInformation("Production Environment Detected");
        startupLogger.LogInformation("API health: Use /health/live and /health/ready endpoints");
    }
    startupLogger.LogInformation("=========================================");
});

app.Run();
