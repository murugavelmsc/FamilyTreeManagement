# Backend

The backend is a .NET 10 solution. The API is in `FamilyTree.API`; domain, application, infrastructure, persistence, identity, and shared code are split into projects under `backend/`.

## Requirements

- .NET 10 SDK
- SQL Server
- Redis

Docker Compose can provide SQL Server and Redis; see the [root README](../README.md).

## Configure local development

The API requires a database connection, Redis connection, and JWT signing key. Keep these values outside source control. The checked-in `appsettings.Development.example.json` shows the expected JWT setting; you can also create the ignored `appsettings.Development.json`.

Recommended: use .NET user-secrets from the repository root:

```powershell
dotnet user-secrets init --project backend/FamilyTree.API/FamilyTree.API.csproj
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=FamilyTreeDB;Trusted_Connection=True;TrustServerCertificate=True;" --project backend/FamilyTree.API/FamilyTree.API.csproj
dotnet user-secrets set "ConnectionStrings:Redis" "localhost:6379" --project backend/FamilyTree.API/FamilyTree.API.csproj
$key = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
dotnet user-secrets set "JwtSettings:SecretKey" $key --project backend/FamilyTree.API/FamilyTree.API.csproj
Remove-Variable key
```

Alternatively, copy `appsettings.Development.example.json` to `appsettings.Development.json` and add the connection strings and your own JWT key. Do not commit the resulting local file or real secret values.

### Provision the first platform administrator

The SQL seed scripts create platform roles but do not create an administrator account. For the first deployment only, provide these settings through a secret manager or environment variables:

```powershell
$env:BootstrapAdmin__Email = "admin@example.com"
$env:BootstrapAdmin__Password = "<unique-random-password-of-at-least-16-characters>"
$env:BootstrapAdmin__FirstName = "Platform"
$env:BootstrapAdmin__LastName = "Administrator"
```

The API creates this user with both `Admin` and `User` roles after migrations run, only when no Admin assignment exists. It will not promote an existing user. Remove all `BootstrapAdmin__*` values from the deployment immediately after the first administrator has been created. The password is hashed before it is stored; never put the password in source control or logs.

Run a single API instance during this one-time bootstrap. If an Admin already exists in the database, the supplied bootstrap values are ignored and a warning is logged.

If a JWT key or database credential has been exposed, rotate it in the deployment secret store and the corresponding JWT/database service, then restart all API instances. JWT rotation invalidates outstanding access tokens. Keep local Development secrets in git-ignored configuration or user-secrets.

## Run

From the repository root:

```powershell
dotnet restore backend/FamilyTree.sln
dotnet run --project backend/FamilyTree.API/FamilyTree.API.csproj
```

The `FamilyTree.API` launch profile listens on `https://localhost:56082` and `http://localhost:56083`. If the development HTTPS certificate is not trusted, run `dotnet dev-certs https --trust`.

In Development, Swagger UI is served at the API root (`https://localhost:56082`). The versioned API base path is `/api/v1.0`; the health endpoint is `/health`.

At startup, the API applies pending EF Core migrations. Ensure the configured database is reachable before launching it.

## Build and test

```powershell
dotnet build backend/FamilyTree.sln
dotnet test backend/FamilyTree.sln
```

The test project is `FamilyTree.Tests`; it uses xUnit, Moq, and FluentAssertions.

## Related documentation

- [System documentation](../docs/System-Documentation.md)
- [API examples](../docs/API-Samples.md)
- [Production hardening](../docs/Production-Hardening.md)
