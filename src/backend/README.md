# Backend

The backend is a .NET 10 solution. The API is in `FamilyTree.API`; domain, application, infrastructure, persistence, identity, and shared code are split into projects under `src/backend`.

## Requirements

- .NET 10 SDK
- SQL Server
- Redis

Docker Compose can provide SQL Server and Redis; see the [root README](../../README.md).

## Configure local development

The API requires a database connection, Redis connection, and JWT signing key. Keep these values outside source control. The checked-in `appsettings.Development.example.json` shows the expected JWT setting; you can also create the ignored `appsettings.Development.json`.

Recommended: use .NET user-secrets from the repository root:

```powershell
dotnet user-secrets init --project src/backend/FamilyTree.API/FamilyTree.API.csproj
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=FamilyTreeDB;Trusted_Connection=True;TrustServerCertificate=True;" --project src/backend/FamilyTree.API/FamilyTree.API.csproj
dotnet user-secrets set "ConnectionStrings:Redis" "localhost:6379" --project src/backend/FamilyTree.API/FamilyTree.API.csproj
dotnet user-secrets set "JwtSettings:SecretKey" "<replace-with-a-random-key-of-at-least-32-characters>" --project src/backend/FamilyTree.API/FamilyTree.API.csproj
```

Alternatively, copy `appsettings.Development.example.json` to `appsettings.Development.json` and add the connection strings and your own JWT key. Do not commit the resulting local file or real secret values.

## Run

From the repository root:

```powershell
dotnet restore FamilyTree.sln
dotnet run --project src/backend/FamilyTree.API/FamilyTree.API.csproj
```

The `FamilyTree.API` launch profile listens on `https://localhost:56082` and `http://localhost:56083`. If the development HTTPS certificate is not trusted, run `dotnet dev-certs https --trust`.

In Development, Swagger UI is served at the API root (`https://localhost:56082`). The versioned API base path is `/api/v1.0`; the health endpoint is `/health`.

At startup, the API applies pending EF Core migrations. Ensure the configured database is reachable before launching it.

## Build and test

```powershell
dotnet build FamilyTree.sln
dotnet test FamilyTree.sln
```

The test project is `FamilyTree.Tests`; it uses xUnit, Moq, and FluentAssertions.

## Related documentation

- [System documentation](../../docs/System-Documentation.md)
- [API examples](../../docs/API-Samples.md)
- [Production hardening](../../docs/Production-Hardening.md)
