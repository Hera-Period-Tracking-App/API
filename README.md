# HeraApi

Backend API for optional account-based encrypted sync.

The mobile app can work fully offline with local SQLCipher storage. This backend is only required when a user chooses to create an account and sync encrypted data across devices.

## Overview

- Platform: ASP.NET Core minimal API
- Database: SQLite
- Auth: JWT bearer tokens
- Docs: Swagger UI at `/api-docs`
- Sync model: backend stores ciphertext only

The backend does not need access to decrypted cycle, note, or settings data. It stores encrypted sync records per authenticated user.

## Main Features

- `POST /api/auth/signup`
  Creates an optional sync account and returns a JWT.

- `POST /api/auth/login`
  Logs in to an existing sync account and returns a JWT.

- `GET /api/sync`
  Downloads encrypted sync changes for the authenticated user.

- `POST /api/sync`
  Uploads encrypted sync changes for the authenticated user.

- `GET /api/database/ping`
  Returns basic SQLite connection information.

## Auth Flow

1. The app works locally without any backend account.
2. When the user enables sync, the app calls signup or login.
3. The backend returns a JWT bearer token.
4. The app sends `Authorization: Bearer <token>` on sync requests.
5. Sync records are isolated by `UserId`.

## Encrypted Sync Model

The backend stores sync records in a normalized encrypted form:

- `UserId`
- `EntityType`
- `EntityId`
- `Ciphertext`
- `IsDeleted`
- `UpdatedAtUtc`
- `ReceivedAtUtc`
- `OriginDeviceId`

The backend does not inspect decrypted content.

### Tombstones

Deletes are propagated using tombstones.

To delete an item, the client sends:

- `isDeleted = true`
- `ciphertext = null`

This allows other devices to learn that the item was deleted instead of accidentally restoring it during later syncs.

## Sync Behavior

### Upload

`POST /api/sync` accepts a grouped encrypted payload:

- `deviceId`
- `userSettings[]`
- `cycles[]`
- `notes[]`
- `appSettings[]`

Each item contains:

- `id`
- `ciphertext`
- `updatedAtUtc`
- `isDeleted`
- optional `originDeviceId`

### Download

`GET /api/sync` supports:

- `cursor`
- `deviceId`

`cursor` is a checkpoint used for incremental sync. It tells the server to return only changes after the last downloaded position.

Current cursor format:

```text
<receivedAtUtcTicks>:<recordId>
```

`deviceId` can be sent on download so the server can exclude changes that were last written by the same device.

### Conflict Rule

Conflict resolution is timestamp-based:

- newer `updatedAtUtc` wins
- older updates are ignored
- equal timestamp + same content is ignored
- equal timestamp + different content is treated as a conflict and ignored

## Swagger

Swagger UI:

```text
/api-docs
```

OpenAPI JSON:

```text
/api-docs/v1/openapi.json
```

Use the Swagger `Authorize` button with the JWT returned by signup or login to test protected sync endpoints.

## Local Development

### Prerequisites

- .NET 10 SDK
- `dotnet-ef` tool

### Run locally

```bash
dotnet run --project HeraApi/HeraApi.csproj
```

Default local SQLite connection string:

```text
Data Source=hera.db
```

The app applies EF Core migrations automatically on startup with `Database.Migrate()`.

### Migrations

Create a new migration after changing the EF Core model:

```bash
dotnet ef migrations add <MigrationName> --project HeraApi/HeraApi.csproj --startup-project HeraApi/HeraApi.csproj
```

Apply migrations manually:

```bash
dotnet ef database update --project HeraApi/HeraApi.csproj --startup-project HeraApi/HeraApi.csproj
```

The initial migration already exists under `HeraApi/Migrations`.

### JWT Settings

JWT configuration is stored in `HeraApi/appsettings.json`.

Replace the default secret before using this outside development:

```json
"Jwt": {
  "Issuer": "HeraApi",
  "Audience": "HeraApi.Client",
  "SecretKey": "CHANGE_THIS_TO_A_LONG_RANDOM_SECRET_KEY_AT_LEAST_32_CHARS",
  "ExpirationMinutes": 60
}
```

## Docker

Run with Docker Compose:

```bash
docker compose up --build
```

The container uses:

- API port: `8080`
- SQLite file path: `/app/data/hera.db`
- named volume: `sqlite-data`

### SQLite browser

The optional, read-only SQLite browser is available only on the local machine. Start it with:

```bash
docker compose --profile tools up -d sqlite-web
```

Then open `http://localhost:8081`. It shares the API's database volume but cannot modify the database.

## Important Note About Schema Changes

The app now uses EF Core migrations on startup instead of `EnsureCreated()`.

That means:

- a brand new database file will be created and migrated automatically
- existing databases can be upgraded through migrations instead of being recreated

If you already have a database created from an older pre-migration version of the project, you may still need to recreate it once so the migration history starts from a clean state.

## Project Structure

- `HeraApi/Contracts`
  API request/response contracts
- `HeraApi/Configuration`
  configuration classes such as JWT options
- `HeraApi/Data`
  EF Core `DbContext`
- `HeraApi/Models`
  persistence models
- `HeraApi/Repositories`
  data access
- `HeraApi/Services`
  auth, sync, diagnostics, and shared logic
