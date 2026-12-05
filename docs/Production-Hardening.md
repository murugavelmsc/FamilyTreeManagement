# Production Hardening Notes

## Security Policies
- `AdminOnly`: platform `Admin` role. Used by the administration and audit-log controllers.
- Family permissions are not policies. `FamilyAccessFilter` checks the user's access level for the family on every request (404 for no access, 403 for too low a level). The JWT carries platform roles (`Admin`, `User`) and a security stamp only.

## Secrets and Configuration
- `JwtSettings:SecretKey` is empty in `appsettings.json` and the API refuses to start without a value of at least 32 bytes. Set it with `dotnet user-secrets`, an environment variable (`JwtSettings__SecretKey`) or a secret store.
- Docker Compose reads `SA_PASSWORD` and `JWT_SECRET_KEY` from `docker/.env` (copy `docker/.env.example`). Do not commit `.env`.
- Swagger is enabled only in Development, or when `Swagger:Enabled` is `true`.
- The Hangfire dashboard at `/hangfire` is open to a signed-in `Admin`; in Development it is also open to requests from the same machine.

## Caching Strategy
Output cache policies configured in Program:
- `FamiliesList`: vary by pagination/search/sort query params, 2 min TTL.
- `PersonsList`: vary by pagination/search/sort/familyId, 2 min TTL.
- `FamilyTree`: vary by family route param, 30 sec TTL.
- `DocumentsList`: vary by pagination/person/search params, 2 min TTL.
- `DocumentById`: vary by id route param, 2 min TTL.

Redis is configured as distributed cache backend using `ConnectionStrings:Redis`.

## Closure Table Decision
The current ancestry queries use indexed `PersonRelationship` traversal with visited-node protection, and family-tree responses are cached in Redis. No `PersonAncestor` closure table is enabled yet because this repository has no profiling evidence that traversal is the bottleneck.

Introduce `PersonAncestor(AncestorId, DescendantId, Depth)` only after production profiling shows ancestry queries remain slow after indexing and tree-cache tuning. The rollout should backfill existing paths, maintain rows transactionally when parent relationships change, and compare query latency/storage/write cost before making it the default read model.

## Hangfire
- Dashboard at `/hangfire` (see Secrets and Configuration for who can open it).
- Recurring jobs: thumbnails (hourly), birthday notifications (hourly), anniversary notifications (hourly), family-tree cache placeholder (hourly).

## Database Provisioning (Code-first)
1. Add migration:
   `dotnet ef migrations add <Name> --project src/backend/FamilyTree.Infrastructure/FamilyTree.Infrastructure.csproj --startup-project src/backend/FamilyTree.API/FamilyTree.API.csproj --context FamilyTreeDbContext --output-dir Data/Migrations`
2. Generate SQL script:
   `dotnet ef migrations script --project src/backend/FamilyTree.Infrastructure/FamilyTree.Infrastructure.csproj --startup-project src/backend/FamilyTree.API/FamilyTree.API.csproj --context FamilyTreeDbContext -o database/03-ef-initial-migration.sql`

## Residual Package Warnings
Current NuGet advisories still report warnings for:
- AutoMapper 13.0.1 (high)
- OpenTelemetry exporter 1.11.2 (moderate)

These were upgraded where possible without breaking runtime contracts. Revisit after validating compatible non-vulnerable versions in your release branch.
