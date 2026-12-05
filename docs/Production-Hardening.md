# Production Hardening Notes

## Security Policies
- `AdminOnly`: platform `Admin` role. Used by the administration and audit-log controllers.
- Family permissions are not policies. `FamilyAccessFilter` checks the user's access level for the family on every request (404 for no access, 403 for too low a level). The JWT carries platform roles (`Admin`, `User`) and a security stamp only.

## Secrets and Configuration
- `JwtSettings:SecretKey` is empty in `appsettings.json` and the API refuses to start without a value of at least 32 bytes. Set it with `dotnet user-secrets`, an environment variable (`JwtSettings__SecretKey`) or a secret store.
- Docker Compose reads `SA_PASSWORD` and `JWT_SECRET_KEY` from `docker/.env` (copy `docker/.env.example`). Do not commit `.env`.
- `database/02-seed-data.sql` does not create an administrator account. Provision the first Admin with temporary `BootstrapAdmin__*` deployment secrets as documented in the backend README, then remove those settings.
- If an administrator account was created from an older seed script, disable or remove that account and revoke its sessions in the existing database; changing the seed script does not alter an already-provisioned database.
- Rotate any previously exposed JWT/database credentials in the corresponding service and deployment secret store; do not replace them with values committed to configuration files.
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
- Recurring jobs: thumbnails (hourly), birthday notifications (hourly), anniversary notifications (hourly), family-tree cache placeholder (hourly), deleted-document retention (daily; disabled unless configured), and SQL Server full-text index population (daily).


## Account Security and Messaging
- New registrations are unverified when SMTP is registered; sign-in is denied until the one-time verification token is redeemed. Verification tokens expire after 24 hours and are stored only as SHA-256 hashes.
- Password reset tokens expire after 30 minutes, are single-use, and are stored only as hashes. Password reset/change rotates the security stamp and revokes active refresh tokens.
- Five consecutive invalid password attempts trigger a 15-minute lockout. Rate limiting is also applied to login and password-recovery endpoints.
- Configure `Email:Smtp:Host`, `Email:Smtp:Port`, `Email:Smtp:From`, `Email:Smtp:Username`, `Email:Smtp:Password`, and `Email:Smtp:EnableSsl` through deployment secrets. Without SMTP, registration remains pending verification; use the resend-verification endpoint after SMTP is available.
- Notification preferences are exposed at `/api/v1.0/user-preferences/notifications`. Birthday and anniversary jobs honor the per-user reminder switches. Email delivery uses SMTP and the email preference. SignalR delivery honors the push preference; an external mobile/web push provider is not configured by this repository.

## File Scanning and Retention
- Document and media uploads are scanned before storage using ClamAV's TCP INSTREAM protocol. The scanner fails closed if `MalwareScanning:ClamAv:Host` is missing, unreachable, or returns an unexpected response. Deploy ClamAV and configure its host/port before enabling uploads.
- Soft-deleted documents are purged in batches of 100 only when `DocumentRetention:Enabled=true`. Set `DocumentRetention:DeletedDocumentRetentionDays` (1–3650 days). Blob deletion is performed before the database row is hard-deleted; a storage failure leaves the record available for retry.
- Retention applies to deleted document versions and their blobs. Define a separate legal-hold and media-retention policy before extending automatic purge to other asset types.

## Search and Reports
- Global search filters candidate records in SQL rather than loading every person into memory. SQL Server full-text indexing is created conditionally when the SQL Server Full-Text Search feature is installed.
- Set `Search:UseSqlServerFullText=true` only after verifying that the `Persons` full-text index exists. Otherwise leave it false and the relational SQL fallback is used.
- Family PDF reports are available at `GET /api/v1.0/reports/family/{familyId}/pdf` and enforce family access and person visibility rules. Review QuestPDF's Community License eligibility for the organization; configure an appropriate QuestPDF license before commercial production use if the organization does not qualify.
- The SQL Server integration test uses Testcontainers and Docker. CI sets `RUN_SQLSERVER_INTEGRATION_TESTS=true`; local runs can do the same when Docker is available.

## Database Provisioning (Code-first)
1. Add migration:
   `dotnet ef migrations add <Name> --project backend/FamilyTree.Infrastructure/FamilyTree.Infrastructure.csproj --startup-project backend/FamilyTree.API/FamilyTree.API.csproj --context FamilyTreeDbContext --output-dir Data/Migrations`
2. Generate SQL script:
   `dotnet ef migrations script --project backend/FamilyTree.Infrastructure/FamilyTree.Infrastructure.csproj --startup-project backend/FamilyTree.API/FamilyTree.API.csproj --context FamilyTreeDbContext -o database/03-ef-initial-migration.sql`

## Residual Package Warnings
Current NuGet advisories still report warnings for:
- AutoMapper 13.0.1 (high)
- OpenTelemetry exporter 1.11.2 (moderate)

These were upgraded where possible without breaking runtime contracts. Revisit after validating compatible non-vulnerable versions in your release branch.
