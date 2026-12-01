using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using AradhyaMotor.Api.Data;
using AradhyaMotor.Api.Domain;
using AradhyaMotor.Api.Infrastructure;
using AradhyaMotor.Api.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// ---------------- Database ----------------
// Hosts like Render provide DATABASE_URL (postgres://user:pass@host:port/db); it takes priority.
var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
var connectionString = !string.IsNullOrWhiteSpace(databaseUrl)
    ? ConnectionStrings.FromDatabaseUrl(databaseUrl)
    : config.GetConnectionString("Default")
      ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured. See README.md (user-secrets / environment variables).");
builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString));

// ---------------- Services ----------------
builder.Services.Configure<StorageOptions>(config.GetSection("Storage"));
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<IImageStorage, LocalImageStorage>();
builder.Services.AddScoped<IPasswordHasher<AdminUser>, PasswordHasher<AdminUser>>();
builder.Services.AddScoped<IActivityLogger, ActivityLogger>();
builder.Services.AddScoped<ISettingsService, SettingsService>();
builder.Services.AddScoped<IVehicleService, VehicleService>();
builder.Services.AddScoped<IEnquiryService, EnquiryService>();
builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddControllers(o =>
        // Validation error keys use the JSON (camelCase) property names the React app sends.
        o.ModelMetadataDetailsProviders.Add(new Microsoft.AspNetCore.Mvc.ModelBinding.Metadata.SystemTextJsonValidationMetadataProvider()))
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
    });

builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
{
    ctx.ProblemDetails.Extensions.Remove("traceId");
    ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.Configure<ApiBehaviorOptions>(o =>
{
    // Consistent validation error shape (ValidationProblemDetails) with a friendly title.
    o.InvalidModelStateResponseFactory = ctx =>
    {
        var problem = new ValidationProblemDetails(ctx.ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Please correct the highlighted fields.",
        };
        return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
    };
});

// ---------------- Data protection (cookie encryption keys) ----------------
var keysPath = config["DataProtection:KeysPath"];
var dp = builder.Services.AddDataProtection().SetApplicationName("AradhyaMotor");
if (!string.IsNullOrWhiteSpace(keysPath)) dp.PersistKeysToFileSystem(new DirectoryInfo(keysPath));

// ---------------- Authentication: HttpOnly cookie ----------------
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "am_admin";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;
        o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing")
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        o.ExpireTimeSpan = TimeSpan.FromHours(12);
        o.SlidingExpiration = true;
        o.Events = new CookieAuthenticationEvents
        {
            // API: answer with status codes instead of redirecting to a login page.
            OnRedirectToLogin = ctx => { ctx.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; },
            OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; },
            // Reject cookies for deactivated users or after a password change.
            OnValidatePrincipal = async ctx =>
            {
                var id = ctx.Principal?.GetAdminId();
                var stamp = ctx.Principal?.FindFirst(ClaimsExtensions.SecurityStampClaim)?.Value;
                var db = ctx.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var user = id is null ? null : await db.AdminUsers.AsNoTracking()
                    .Where(u => u.Id == id).Select(u => new { u.IsActive, u.SecurityStamp, u.Role }).FirstOrDefaultAsync();
                if (user is null || !user.IsActive || user.SecurityStamp != stamp || user.Role != Roles.Admin)
                {
                    ctx.RejectPrincipal();
                    await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                }
            },
        };
    });
builder.Services.AddAuthorization();

// ---------------- Rate limiting ----------------
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.ContentType = "application/problem+json";
        await ctx.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too many attempts. Please wait a few minutes and try again.",
        }, cancellationToken: ct);
    };
    static string Ip(HttpContext c) => c.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    o.AddPolicy("login", c => RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => new FixedWindowRateLimiterOptions
    {
        PermitLimit = config.GetValue("RateLimits:LoginPerMinute", 5),
        Window = TimeSpan.FromMinutes(1),
    }));
    o.AddPolicy("enquiry", c => RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => new FixedWindowRateLimiterOptions
    {
        PermitLimit = config.GetValue("RateLimits:EnquiriesPer10Minutes", 5),
        Window = TimeSpan.FromMinutes(10),
    }));
});

// ---------------- CORS (React dev server) ----------------
var corsOrigins = config.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");
builder.Services.AddResponseCaching();
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

var app = builder.Build();

// ---------------- CLI: dotnet run -- create-admin <username> <email> <password> ----------------
if (args.Length > 0 && args[0] == "create-admin")
{
    if (args.Length < 4)
    {
        Console.Error.WriteLine("Usage: dotnet run -- create-admin <username> <email> <password>");
        return 1;
    }
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    await DatabaseSeeder.UpsertAdminAsync(scope.ServiceProvider, args[1], args[2], args[3]);
    Console.WriteLine($"Admin '{args[1]}' created/updated.");
    return 0;
}

// ---------------- Migrate + seed ----------------
if (config.GetValue("Database:MigrateOnStartup", true))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DatabaseSeeder.SeedAsync(scope.ServiceProvider, config, app.Logger);
}

// ---------------- Pipeline ----------------
app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing"))
{
    app.UseHsts();
    // The platform health check calls /health over plain HTTP inside the network.
    app.UseWhen(c => !c.Request.Path.StartsWithSegments("/health"), b => b.UseHttpsRedirection());
}

app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h.XContentTypeOptions = "nosniff";
    h.XFrameOptions = "DENY";
    h["Referrer-Policy"] = "strict-origin-when-cross-origin";
    h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    await next();
});

// Uploaded vehicle photos.
var storage = app.Services.GetRequiredService<IImageStorage>();
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(storage.RootPath),
    RequestPath = "/uploads",
    OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = "public,max-age=2592000,immutable",
});

// Built React app (frontend `npm run build` writes into wwwroot).
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors();
app.UseRateLimiter();
app.UseResponseCaching();
app.UseAuthentication();

// CSRF defence in depth: on top of SameSite=Strict cookies, unsafe admin requests must carry a
// custom header, which a cross-site form post cannot add without a CORS preflight.
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.StartsWithSegments("/api/admin")
        && !HttpMethods.IsGet(ctx.Request.Method) && !HttpMethods.IsHead(ctx.Request.Method) && !HttpMethods.IsOptions(ctx.Request.Method)
        && ctx.Request.Headers["X-Requested-With"] != "XMLHttpRequest")
    {
        ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
        await ctx.Response.WriteAsJsonAsync(new ProblemDetails { Status = 400, Title = "Missing X-Requested-With header." });
        return;
    }
    await next();
});

app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

// SPA fallback for client-side routes; unknown /api and /uploads paths stay 404.
app.MapFallback(async ctx =>
{
    var path = ctx.Request.Path;
    var index = Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "index.html");
    if (path.StartsWithSegments("/api") || path.StartsWithSegments("/uploads") || !File.Exists(index))
    {
        ctx.Response.StatusCode = StatusCodes.Status404NotFound;
        await ctx.Response.WriteAsJsonAsync(new ProblemDetails { Status = 404, Title = "Not found." });
        return;
    }
    ctx.Response.ContentType = "text/html; charset=utf-8";
    ctx.Response.Headers.CacheControl = "no-cache";
    await ctx.Response.SendFileAsync(index);
});

app.Run();
return 0;

public partial class Program;
