# Production Hardening Notes

## Security Policies
- `AdminOnly`: Admin role only.
- `FamilyWrite`: Admin + FamilyManager.
- `FamilyRead`: Admin + FamilyManager + Viewer.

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
- Dashboard enabled at `/hangfire`.
- Recurring maintenance job scheduled daily at 02:00 UTC.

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
