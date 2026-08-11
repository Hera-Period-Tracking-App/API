using HeraApi.Data;
using HeraApi.Configuration;
using HeraApi.Contracts.Sync;
using HeraApi.Contracts.Auth;
using HeraApi.Middleware;
using HeraApi.Repositories;
using HeraApi.Services;
using HeraApi.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("Connection string 'Postgres' is not configured.");
var allowedCorsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("JWT settings are not configured.");

builder.Services.AddDbContext<HeraDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddCors(options =>
{
    options.AddPolicy("ApiCors", policy =>
    {
        if (allowedCorsOrigins.Length == 0)
        {
            policy.AllowAnyOrigin()
                .AllowAnyHeader()
                .AllowAnyMethod();

            return;
        }

        policy.WithOrigins(allowedCorsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "HeraApi",
        Version = "v1"
    });
    options.OperationFilter<AnonymousOperationFilter>();

    var jwtSecurityScheme = new OpenApiSecurityScheme
    {
        BearerFormat = "JWT",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = JwtBearerDefaults.AuthenticationScheme,
        Description = "Enter a valid JWT bearer token.",
        Reference = new OpenApiReference
        {
            Id = JwtBearerDefaults.AuthenticationScheme,
            Type = ReferenceType.SecurityScheme
        }
    };

    options.AddSecurityDefinition(jwtSecurityScheme.Reference.Id, jwtSecurityScheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [jwtSecurityScheme] = []
    });
});
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),
            ClockSkew = TimeSpan.Zero
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddScoped<DatabaseInfoService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IEncryptedSyncRepository, EncryptedSyncRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IEncryptedSyncRequestMapper, EncryptedSyncRequestMapper>();
builder.Services.AddScoped<IEncryptedSyncService, EncryptedSyncService>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<HeraDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.UseSwagger(options =>
{
    options.RouteTemplate = "api-docs/{documentName}/openapi.json";
});
app.UseSwaggerUI(options =>
{
    options.RoutePrefix = "api-docs";
    options.SwaggerEndpoint("/api-docs/v1/openapi.json", "HeraApi v1");
});
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseCors("ApiCors");
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<AuthorizationResponseMiddleware>();

app.MapGet("/", () => Results.Ok(new
{
    service = "HeraApi",
    status = "running"
}))
.WithName("GetServiceStatus")
.WithSummary("Get API status")
.WithDescription("Returns a basic health/status payload for the HeraApi service.")
.Produces(StatusCodes.Status200OK);

app.MapGet("/api/database/ping", async (DatabaseInfoService databaseInfoService, CancellationToken cancellationToken) =>
{
    var result = await databaseInfoService.GetServerInfoAsync(cancellationToken);
    return Results.Ok(result);
})
.WithName("PingDatabase")
.WithSummary("Ping the database")
.WithDescription("Opens the configured database connection and returns database/server information.")
.Produces<HeraApi.Models.DatabasePingResponse>(StatusCodes.Status200OK)
.ProducesProblem(StatusCodes.Status500InternalServerError);

app.MapPost("/api/auth/signup", async (SignupRequest request, IAuthService authService, CancellationToken cancellationToken) =>
{
    var result = await authService.SignupAsync(request, cancellationToken);
    return Results.Ok(result);
})
.WithName("Signup")
.WithSummary("Create a sync account")
.WithDescription("Creates an optional backend account used only for encrypted sync. Returns a JWT access token that can be used immediately for protected sync endpoints.")
.AllowAnonymous()
.Produces<HeraApi.Contracts.Auth.AuthResponse>(StatusCodes.Status200OK)
.ProducesProblem(StatusCodes.Status400BadRequest);

app.MapPost("/api/auth/login", async (HttpContext httpContext, LoginRequest request, IAuthService authService, ILogger<Program> logger, CancellationToken cancellationToken) =>
{
    var result = await authService.LoginAsync(request, cancellationToken);
    if (result is null)
    {
        // Log failed login attempt with email and remote IP to help debugging bad credentials
        logger.LogWarning("Failed login attempt for {Email} from {RemoteIp}", request.Email, httpContext.Connection.RemoteIpAddress);

        return Results.Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Unauthorized",
            detail: "The email or password is incorrect.");
    }

    logger.LogInformation("Successful login for {Email} from {RemoteIp}", request.Email, httpContext.Connection.RemoteIpAddress);
    return Results.Ok(result);
})
.WithName("Login")
.WithSummary("Log in to a sync account")
.WithDescription("Authenticates an existing backend sync account and returns a JWT bearer token. The app can use this token to upload and download encrypted sync records.")
.AllowAnonymous()
.Produces<HeraApi.Contracts.Auth.AuthResponse>(StatusCodes.Status200OK)
.ProducesProblem(StatusCodes.Status401Unauthorized)
.ProducesProblem(StatusCodes.Status400BadRequest);

app.MapPut("/api/account", async (ClaimsPrincipal user, UpdateAccountRequest request, IAuthService authService, CancellationToken cancellationToken) =>
{
    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (string.IsNullOrWhiteSpace(userId))
    {
        return Results.Unauthorized();
    }

    var result = await authService.UpdateAccountAsync(userId, request, cancellationToken);
    return Results.Ok(result);
})
.RequireAuthorization()
.WithName("UpdateAccount")
.WithSummary("Edit the current account")
.WithDescription("""
Updates the authenticated user's account.

- `currentPassword` is required to authorize the change.
- Set `email` to change the account email.
- Set `newPassword` to change the password.
- If the email changes, the response includes a fresh JWT with updated claims.
""")
.Produces<HeraApi.Contracts.Auth.AuthResponse>(StatusCodes.Status200OK)
.ProducesProblem(StatusCodes.Status400BadRequest)
.ProducesProblem(StatusCodes.Status401Unauthorized);

app.MapDelete("/api/account", async (ClaimsPrincipal user, [FromBody] DeleteAccountRequest request, IAuthService authService, CancellationToken cancellationToken) =>
{
    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (string.IsNullOrWhiteSpace(userId))
    {
        return Results.Unauthorized();
    }

    await authService.DeleteAccountAsync(userId, request, cancellationToken);
    return Results.NoContent();
})
.RequireAuthorization()
.WithName("DeleteAccount")
.WithSummary("Delete the current account")
.WithDescription("""
Deletes the authenticated user's account.

- `currentPassword` is required to confirm deletion.
- Associated encrypted sync records are deleted with the user.
""")
.Produces(StatusCodes.Status204NoContent)
.ProducesProblem(StatusCodes.Status400BadRequest)
.ProducesProblem(StatusCodes.Status401Unauthorized);

app.MapGet("/api/sync", async (ClaimsPrincipal user, string? cursor, string? deviceId, IEncryptedSyncService encryptedSyncService, CancellationToken cancellationToken) =>
{
    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (string.IsNullOrWhiteSpace(userId))
    {
        return Results.Unauthorized();
    }

    var result = await encryptedSyncService.GetAsync(userId, cursor, deviceId, cancellationToken);
    return Results.Ok(result);
})
.RequireAuthorization()
.WithName("PullSyncChanges")
.WithSummary("Download encrypted sync changes")
.WithDescription("""
Downloads encrypted sync records for the authenticated user.

- `cursor` is an optional checkpoint returned by a previous sync response. Send it to receive only newer server-side changes.
- `deviceId` is optional. When provided, the server excludes changes last written by that same device to reduce echoing the caller's own uploads.
- Deleted items are returned as tombstones with `isDeleted = true`.
""")
.Produces<HeraApi.Contracts.Sync.EncryptedSyncPullResponse>(StatusCodes.Status200OK)
.ProducesProblem(StatusCodes.Status400BadRequest)
.ProducesProblem(StatusCodes.Status401Unauthorized);

app.MapPost("/api/sync", async (ClaimsPrincipal user, EncryptedSyncRequest request, IEncryptedSyncService encryptedSyncService, ILogger<Program> logger, CancellationToken cancellationToken) =>
{
    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (string.IsNullOrWhiteSpace(userId))
    {
        return Results.Unauthorized();
    }

    // Log a summary of the incoming sync payload to help debug bad requests (no sensitive data)
    logger.LogInformation("Incoming sync upload for user {UserId} device={DeviceId} counts: userSettings={UserSettingsCount}, cycles={CyclesCount}, notes={NotesCount}, appSettings={AppSettingsCount}",
        userId,
        request.DeviceId,
        request.UserSettings.Count,
        request.Cycles.Count,
        request.Notes.Count,
        request.AppSettings.Count);

    try
    {
        var result = await encryptedSyncService.SaveAsync(userId, request, cancellationToken);
        return Results.Ok(result);
    }
    catch (InvalidOperationException)
    {
        // let ExceptionHandlingMiddleware log and produce a 400, but add context here as well
        logger.LogWarning("Encrypted sync SaveAsync threw InvalidOperationException for user {UserId}", userId);
        throw;
    }
    catch (Exception ex)
    {
        // Log unexpected exceptions with payload summary and rethrow so the global handler returns 500
        logger.LogError(ex, "Unexpected error handling sync upload for user {UserId}", userId);
        throw;
    }
})
.RequireAuthorization()
.WithName("PushSyncChanges")
.WithSummary("Upload encrypted sync changes")
.WithDescription("""
Uploads encrypted sync records for the authenticated user.

- `deviceId` identifies the device that produced the changes and is stored with each sync record.
- Each item includes `updatedAtUtc`, which is used for conflict resolution.
- The server stores ciphertext only and does not inspect decrypted domain data.
- To delete an entity, send a tombstone item with `isDeleted = true` and `ciphertext = null`.
- Conflict rule: newer `updatedAtUtc` wins. Older or same-timestamp conflicting writes are ignored and counted in the response.
""")
.Produces<HeraApi.Contracts.Sync.EncryptedSyncResponse>(StatusCodes.Status200OK)
.ProducesProblem(StatusCodes.Status400BadRequest)
.ProducesProblem(StatusCodes.Status401Unauthorized);

app.Run();
