# Kinship — Family Tree Management

Kinship is a family archive for building family trees and preserving the people, relationships, places, events, photos, and documents that make up a family's history.

## What’s included

- Family and member profiles, relationships, generations, and interactive family trees
- Family timelines, calendars, maps, photos, and document management
- Search, reports, sharing, import/export, and administration tools
- ASP.NET Core API with JWT authentication, EF Core migrations, background jobs, and SignalR notifications
- React and TypeScript web application with responsive navigation

## Technology

| Area | Stack |
| --- | --- |
| API | .NET 10, ASP.NET Core, MediatR, FluentValidation |
| Data | SQL Server, Entity Framework Core, Redis |
| Web | React 19, TypeScript, Vite, Material UI, Redux Toolkit |
| Visualization | React Flow, Dagre, Leaflet |
| Operations | Docker Compose, Serilog, OpenTelemetry |
| Tests | xUnit, Moq, FluentAssertions |

## Run locally

### Requirements

- .NET 10 SDK
- Node.js 20 or later and npm
- Docker Desktop with Docker Compose, or local SQL Server and Redis instances

### Start the API and data services with Docker

Copy the example environment file and set both values. Use a strong SQL Server password and a random JWT key of at least 32 characters. Keep `docker/.env` private; it is ignored by Git.

PowerShell:

```powershell
Copy-Item docker/.env.example docker/.env
notepad docker/.env
```

Start SQL Server, Redis, and the API:

```powershell
docker compose --env-file docker/.env -f docker/docker-compose.yml up --build sqlserver redis api
```

The API listens at `http://localhost:5000`; in Development, its Swagger UI is at the root URL. The API applies pending EF Core migrations on startup. SQL Server and Redis are available on ports `1433` and `6379`.

### Start the web application

In a second terminal:

```powershell
Set-Location frontend/family-tree-ui
npm ci
$env:VITE_API_BASE_URL = "http://localhost:5000/api/v1.0"
npm run dev
```

Open [http://localhost:5173](http://localhost:5173). Set `VITE_API_BASE_URL` before starting Vite; it is compiled into the web application. For a locally running API, the default is `https://localhost:56082/api/v1.0`.

The Compose file also defines an Nginx UI container, but its current image build uses the frontend's default API URL rather than the Compose API address. For local development, use the Vite server command above so the browser can connect to `localhost:5000`.

To stop the containers, press `Ctrl+C` or run:

```powershell
docker compose --env-file docker/.env -f docker/docker-compose.yml down
```

### Run the API directly

Start SQL Server and Redis separately, then follow the local configuration steps in the [backend guide](backend/README.md). The API launch profile uses `https://localhost:56082` and `http://localhost:56083`.

## Build and test

From the repository root:

```powershell
dotnet restore backend/FamilyTree.sln
dotnet build backend/FamilyTree.sln
dotnet test backend/FamilyTree.sln
```

Build the web application:

```powershell
Set-Location frontend/family-tree-ui
npm ci
npm run build
```

See the [frontend guide](frontend/family-tree-ui/README.md) for Vite configuration and production builds.

## Repository map

```text
database/                       SQL schema and supporting scripts
docker/                         Compose definition and environment template
docs/                           API, system, and production documentation
backend/                        API, domain, application, infrastructure, tests, and solution
frontend/family-tree-ui/        React application
```

## Documentation

- [Backend development](backend/README.md)
- [Backend solution](backend/FamilyTree.sln)
- [Frontend development](frontend/family-tree-ui/README.md)
- [System documentation](docs/System-Documentation.md)
- [Detailed feature and API reference](docs/Family_Tree_Management_Documentation.md)
- [API examples](docs/API-Samples.md)
- [Production hardening](docs/Production-Hardening.md)
- [AI assistant setup and privacy](docs/AI-Features.md)

## Configuration and security

- Never commit credentials, private keys, or real `.env` files.
- For local API secrets, use .NET user-secrets or an ignored `appsettings.Development.json`; see the backend guide.
- Keep Docker secrets in `docker/.env`, based on `docker/.env.example`.
- The example settings and local ports are for development. Configure production secrets, origins, TLS, storage, and observability for your deployment.
