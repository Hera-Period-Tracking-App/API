using HeraApi.Data;
using HeraApi.Contracts.Sync;
using HeraApi.Contracts.Auth;
using HeraApi.Configuration;
using HeraApi.Middleware;
using HeraApi.Repositories;
using HeraApi.Services;
using HeraApi.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Sqlite")
    ?? throw new InvalidOperationException("Connection string 'Sqlite' is not configured.");
var allowedCorsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

EnsureSqliteDirectoryExists(connectionString);

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("JWT settings are not configured.");

builder.Services.AddDbContext<HeraDbContext>(options =>
    options.UseSqlite(connectionString));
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
    await BootstrapExistingDatabaseAsync(dbContext);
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
.WithDescription("Returns a basic health/status payload for the HeraApi service.");

app.MapGet("/api/database/ping", async (DatabaseInfoService databaseInfoService, CancellationToken cancellationToken) =>
{
    var result = await databaseInfoService.GetServerInfoAsync(cancellationToken);
    return Results.Ok(result);
})
.WithName("PingDatabase")
.WithSummary("Ping the SQLite database")
.WithDescription("Opens the configured SQLite database connection and returns database/server information.");

app.MapPost("/api/auth/signup", async (SignupRequest request, IAuthService authService, CancellationToken cancellationToken) =>
{
    var result = await authService.SignupAsync(request, cancellationToken);
    return Results.Ok(result);
})
.WithName("Signup")
.WithSummary("Create a sync account")
.WithDescription("Creates an optional backend account used only for encrypted sync. Returns a JWT access token that can be used immediately for protected sync endpoints.");

app.MapPost("/api/auth/login", async (LoginRequest request, IAuthService authService, CancellationToken cancellationToken) =>
{
    var result = await authService.LoginAsync(request, cancellationToken);
    return result is null
        ? Results.Unauthorized()
        : Results.Ok(result);
})
.WithName("Login")
.WithSummary("Log in to a sync account")
.WithDescription("Authenticates an existing backend sync account and returns a JWT bearer token. The app can use this token to upload and download encrypted sync records.");

app.MapGet("/api/sync", async (ClaimsPrincipal user, string? cursor, string? deviceId, IEncryptedSyncService encryptedSyncService, CancellationToken cancellationToken) =>
{
    var userIdClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdClaim, out var userId))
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
""");

app.MapPost("/api/sync", async (ClaimsPrincipal user, EncryptedSyncRequest request, IEncryptedSyncService encryptedSyncService, CancellationToken cancellationToken) =>
{
    var userIdClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdClaim, out var userId))
    {
        return Results.Unauthorized();
    }

    var result = await encryptedSyncService.SaveAsync(userId, request, cancellationToken);
    return Results.Ok(result);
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
""");

app.Run();

static void EnsureSqliteDirectoryExists(string connectionString)
{
    var dataSource = new SqliteConnectionStringBuilder(connectionString).DataSource;
    if (string.IsNullOrWhiteSpace(dataSource))
    {
        return;
    }

    var fullPath = Path.GetFullPath(dataSource);
    var directory = Path.GetDirectoryName(fullPath);

    if (!string.IsNullOrWhiteSpace(directory))
    {
        Directory.CreateDirectory(directory);
    }
}

static async Task BootstrapExistingDatabaseAsync(HeraDbContext dbContext)
{
    const string initialMigrationId = "20260608203551_InitialCreate";
    const string productVersion = "10.0.0";

    await using var connection = (SqliteConnection)dbContext.Database.GetDbConnection();
    await connection.OpenAsync();

    var historyExists = await TableExistsAsync(connection, "__EFMigrationsHistory");
    if (historyExists)
    {
        return;
    }

    var usersExists = await TableExistsAsync(connection, "Users");
    var syncRecordsExists = await TableExistsAsync(connection, "EncryptedSyncRecords");

    if (!usersExists && !syncRecordsExists)
    {
        return;
    }

    if (!usersExists || !syncRecordsExists)
    {
        throw new InvalidOperationException(
            "The existing SQLite database contains a partial pre-migration schema. " +
            "Delete the database file or volume and let the app recreate it, or repair the schema manually before startup.");
    }

    await using var createHistoryCommand = connection.CreateCommand();
    createHistoryCommand.CommandText = """
        CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
            "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
            "ProductVersion" TEXT NOT NULL
        );
        """;
    await createHistoryCommand.ExecuteNonQueryAsync();

    await using var insertHistoryCommand = connection.CreateCommand();
    insertHistoryCommand.CommandText = """
        INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
        VALUES ($migrationId, $productVersion);
        """;
    insertHistoryCommand.Parameters.AddWithValue("$migrationId", initialMigrationId);
    insertHistoryCommand.Parameters.AddWithValue("$productVersion", productVersion);
    await insertHistoryCommand.ExecuteNonQueryAsync();
}

static async Task<bool> TableExistsAsync(SqliteConnection connection, string tableName)
{
    await using var command = connection.CreateCommand();
    command.CommandText = """
        SELECT COUNT(*)
        FROM "sqlite_master"
        WHERE "name" = $tableName AND "type" = 'table';
        """;
    command.Parameters.AddWithValue("$tableName", tableName);

    var result = (long)(await command.ExecuteScalarAsync() ?? 0L);
    return result > 0;
}
