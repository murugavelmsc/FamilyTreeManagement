# Family Tree Management System Documentation

> **How to read this revision (5 December 2026, checked against the GitHub repository)**
>
> | Tag | Meaning |
> |---|---|
> | *(no tag)* | Carried over from the original document |
> | **[FIX]** | A rule that was incorrect, conflicting or unclear, now corrected |
> | **[NEW]** | A rule that was missing |
> | **[CODE]** | What the repository does today, which may differ from the required rule |
>
> **[FIX]** and **[NEW]** items describe **required behaviour**; the tags do not say whether the code does it. What the code does today was checked against the repository and is recorded in **section 15**. Where a sentence is marked **[CODE]**, it describes what the code actually does, as read from the source. Numeric limits are proposed defaults and should be configurable. Choices that need your approval are listed in section 16.

## 1. System Summary

The system manages family records, genealogical relationships, marriages, documents, media, locations, family events, sharing, notifications, reporting, and administration.

### Technology Stack

| Area | Technology |
|---|---|
| API | ASP.NET Core 10, API versioning, Swagger/OpenAPI |
| Architecture | Clean Architecture, CQRS with MediatR |
| Validation | FluentValidation |
| Mapping | AutoMapper |
| Data | Entity Framework Core 10, SQL Server |
| Authentication | JWT bearer tokens, BCrypt password hashing |
| Authorization | Role and permission policies |
| Background work | Hangfire with SQL Server storage |
| Caching | Redis and ASP.NET output caching |
| Real-time updates | SignalR notification hub |
| Observability | Serilog, OpenTelemetry, health checks |
| Frontend | React 19, TypeScript, Redux Toolkit, Material UI |
| Visualization | React Flow, Dagre, React Leaflet |
| File handling | Azure Blob Storage abstraction; local/development configuration |
| Testing | xUnit, Moq, FluentAssertions, EF Core InMemory |

**[FIX]** .NET 8 support ended on 10 November 2026. **[CODE]** All backend projects already target `net10.0` (LTS, supported until 14 November 2028).

## 2. Implemented Frontend Features

| Feature | Route | Main functionality |
|---|---|---|
| Login | `/login` | Authenticated login, JWT storage, logout |
| Dashboard | `/dashboard` | Family metrics, gender/generation/location summaries, anniversaries, family growth |
| Family management | `/families` | Create, view, update, and delete family records |
| Members | `/persons` | Search and manage person profiles and family membership |
| Family tree | `/tree` | Visual family graph, ancestor/descendant views, person and relationship interaction |
| Generations | `/generations` | View ancestor or descendant generations for a selected person |
| Relationships | `/relationships` | Create, confirm, view, update, and delete relationships |
| Timeline and events | `/timeline`, `/calendar` | View family timeline and manage/display family events |
| Marriages | `/marriages` | Create, update, and list marriage records |
| Media gallery | `/media` | View, upload, associate, and manage family media |
| Documents | `/documents` | Upload, list, and download person documents |
| Locations | `/locations` | Manage locations and location types |
| Family map | `/family-map` | Display geocoded family locations |
| Reports | `/reports` | Generate visible report data and print/save reports |
| Import/export | `/import-export` | GEDCOM/JSON/CSV/Excel-oriented import and export operations |
| Global search | `/search` | Search across family, person, relationship, and event data |
| Family sharing | `/sharing` | Share families with users and set access levels |
| Notifications | `/notifications` | Load, mark as read, and delete notifications |
| Administration | `/administration` | Users, roles, permissions, relationship types, event types, and local settings |
| Language | Navigation bar | English, Tamil, and Hindi application labels |

### Required Screens **[NEW]**

| Screen | Purpose |
|---|---|
| `/register`, `/verify-email` | Account creation and email verification |
| `/forgot-password`, `/reset-password` | Password recovery |
| `/profile` | Change password, time zone, notification preferences |
| `/invitations/:token` | Accept or decline a family invitation |

## 3. Backend Feature Areas

### Authentication and Identity

- Registration creates an active user.
- **[FIX]** Registration assigns only the platform role `User`. It grants no access to any family. This replaces the global `Viewer` assignment. If the role is missing, registration fails with a logged error; roles are seeded at startup.
- Login normalizes email addresses and verifies the password.
- **[CODE]** Registration checks for an existing email using the raw request value, before trimming and lower-casing, so it relies on the database collation. Normalize first.
- Login rejects inactive users and invalid credentials.
- JWT contains user ID, email, name, and assigned roles.
- API routes require authentication unless explicitly public.
- **[NEW]** Email is trimmed, compared case-insensitively and unique.
- **[NEW]** Password: at least 12 characters, common or breached passwords rejected, at most 72 bytes (the BCrypt limit; reject, never truncate). **[CODE]** The validator requires 8 characters, one uppercase letter and one digit. It has no upper limit and no common-password check.
- **[NEW]** Email must be verified before the user can accept invitations or share a family.
- **[NEW]** Five failed logins lock the account for 15 minutes. Login and password-reset responses do not reveal whether an email exists.
- **[NEW]** Access tokens last 15 minutes. Refresh tokens last 7 days, are stored hashed, rotate on each use and sit in an `HttpOnly`, `Secure`, `SameSite` cookie. Reuse of an old refresh token revokes the whole session.
- **[NEW]** Logout revokes the refresh token. Password change or reset, deactivation and platform role change revoke all sessions. A security stamp is checked so that old access tokens stop working immediately.
- **[NEW]** Reset and verification tokens are single-use, stored hashed and expire (reset: 30 minutes; verification: 24 hours).
- **[NEW]** Family access levels are not stored in the JWT. They are checked on every request.
- **[CODE]** Implemented. The JWT holds user ID, email, name, platform roles and a `security_stamp` claim, which is compared with the database on every request. Access tokens last 15 minutes (`JwtSettings:ExpiresMinutes`). The refresh token is delivered in an `HttpOnly`, `Secure`, `SameSite=Lax` cookie scoped to `/api/v1.0/Auth`, stored as a SHA-256 hash, rotated on every use, and the whole session is revoked if a used token is presented again. Logout revokes the presented token.

### Families

- Family code is generated or provided.
- Families support name, description, origin, country, region, privacy, and owner fields.
- Family deletion and person deletion use soft-delete behavior.
- Family list and detail operations are paginated or filtered where supported.
- **[NEW]** Name is required (maximum 150 characters). Code is unique, case-insensitive and never reused, even after deletion.
- **[NEW]** Any verified user can create a family. The family and the creator's `FamilyOwner` access are saved in one transaction.
- **[NEW]** A family always has an owner. The owner cannot leave or be removed without transferring ownership first.
- **[NEW]** `IsPrivate = true`: only users with access can find or view the family. `IsPrivate = false`: any signed-in user receives `Guest` access.
- **[NEW]** Only the owner (or a platform Admin) can delete or restore a family. Deletion marks family-scoped records with one deletion batch ID; restore recovers only that batch.
- **[NEW]** A person who also belongs to another family is not deleted with the family. Their primary family must be reassigned first.
- **[CODE]** `POST /Families/{id}/transfer-ownership` is owner- or Admin-only. `POST /Families/{id}/restore` restores one deletion batch. The owner is `Families.OwnerId`; a `FamilySharings` row can never hold `FamilyOwner`.
- **[CODE]** Each family has a `TimeZoneId` (default `UTC`) that the notification jobs use.

### Persons

- A person belongs to a primary family and may have birth, original, and membership family associations.
- Persons support alternate names, biography, education, occupation, addresses, documents, media, and locations.
- Privacy flags can hide birth dates, phone, email, address, documents, or profile details.
- Person visibility supports Public, FamilyOnly, Restricted, and Private values.
- **[NEW]** First name and primary family are required. Gender may be `Unknown`.
- **[NEW]** Birth and death dates cannot be in the future. Death cannot precede birth. A lifespan over 120 years produces a warning.
- **[NEW]** Dates carry a precision: Exact, MonthYear, YearOnly, Approximate or Unknown. Date checks run only as far as the precision allows.
- **[NEW]** `IsDeceased` records a death whose date is unknown. A death date sets it to true. A person not marked deceased is treated as living for privacy.
- **[NEW]** Each person has exactly one primary membership, matching `Persons.FamilyId`.
- **[NEW]** A matching name and birth date in the same family produces a duplicate warning before saving.
- **[NEW]** Deleting a person hides their relationships, marriages and derived events. Restore brings them back. Both actions are audited.
- **[CODE]** `GET /Persons/lifecycle-check` reports possible duplicates and a lifespan over 120 years. Creating a person with a matching name and birth date throws `PossibleDuplicatePersonException` until the duplicate is confirmed. `Persons` keeps both `IsAlive` and `IsDeceased`; `IsDeceased` is the rule, and `IsAlive` is set to match. There is no `LinkedUserId`, so the "linked user" in the Private visibility rule cannot be applied yet.

#### Visibility Rules **[NEW]**

| Visibility | Who can see the profile |
|---|---|
| Public | Guest and above |
| FamilyOnly | Viewer, Contributor, Editor, FamilyAdmin, FamilyOwner |
| Restricted | Editor, FamilyAdmin, FamilyOwner |
| Private | FamilyAdmin, FamilyOwner, and the user linked to that person |

- A hidden person appears in the tree as "Private person" with no personal data, so the structure stays intact.
- Visibility and privacy flags apply everywhere: API, tree, search, dashboard, map, reports, exports and notifications.
- Hidden fields are removed on the server, not just hidden in the frontend.
- For a person in several families, access comes from the user's highest level among those families. Documents and media follow the family that owns them.

### Relationships

- Relationships require two different people.
- Duplicate relationships are prevented.
- A relationship may include type, start date, end date, and notes.
- Self-relationships are rejected.
- Duplicate and reverse-duplicate relationship entries are filtered for relationship queries.

#### Storage Rule **[FIX]**

Store only the basic links. Calculate every other relationship from them.

| Category | Subtype | Direction |
|---|---|---|
| ParentChild | Biological, Adoptive, Step, Foster | `PersonId` = **parent**, `RelatedPersonId` = **child** |
| Spouse | Not stored as a relationship. Read from `Marriages` | Symmetric |
| Sibling | FullSibling, HalfSibling, UnknownSibling; used only when parents are not recorded | Symmetric; lower ID stored first |
| Legacy | Unclassified historical rows; never written or traversed by current commands | Not used |

| User enters | Stored as |
|---|---|
| A is the father or mother of B | ParentChild (A → B) |
| A is the son or daughter of B | ParentChild (B → A) |
| A is the husband or wife of B | A marriage record |
| A is the brother or sister of B | Record the shared parents; if unknown, Sibling (A, B) |
| Grandparent, uncle, cousin, in-law and others | Not stored; add the missing basic links |

- Labels such as Father, Daughter or GrandMotherInLaw are derived from the path and the person's gender. Unknown gender shows Parent, Child, Spouse or Sibling.
- Never swap the direction of a ParentChild record during normalization.
- **[CODE]** `RelationshipNormalizer` does this. Father, Mother, Parent, AdoptiveParent, StepFather/StepMother and Guardian store (from → to). Son, Daughter, Child, AdoptedChild, StepChild and FosterChild store (to → from). Husband, Wife, Spouse and Partner are rejected; create a marriage instead. Uncle, Cousin and other derived labels are rejected.

#### Validation **[NEW]**

| Check | Result |
|---|---|
| Either person is missing or deleted | Block |
| User lacks edit access to either person | Block |
| Same pair, category and subtype already active | Block |
| Proposed child is already an ancestor of the parent | Block (cycle) |
| More than two biological parents | Block |
| Child born on or before the parent's birth date | Block |
| Child born after the biological mother's death | Block |
| Child born more than 10 months after the biological father's death | Warn |
| Parent younger than 13, mother older than 55, or father older than 80 at the birth | Warn |
| Pair is both biological/adoptive parent-child and sibling or spouse | Block |
| End date before start date | Block |

Warnings require explicit confirmation, which is audited.

**[CODE]** Enforced today: missing person, end date before start date, child not born after the parent, more than two biological parents, cycles, and duplicates. **Not enforced:** user edit access to both people at rule level (the family filter checks the people in the request), death-date checks, parent age warnings, parent-child that is also sibling or spouse. The setting `Validation:RequireParentBirthBeforeChildBirth` exists in `appsettings.json` but `CreateRelationshipCommandHandler` does not read it; the birth rule is always applied.

#### Confirmation Workflow **[CODE]**

There is no persisted `Pending`, `Confirmed` or `Rejected` status. `POST /Relationships/person/{personId}/confirm-relationships` is a bulk create: the user confirms suggested links in the UI and each one is created as a normal relationship, skipping duplicates. Contributors create links directly. If you want an approval step, add a status column and make Contributor entries `Pending` (decision 4 in section 16).

### Generation Logic

- Ancestor generation traverses parent relationships upward.
- Descendant generation traverses parent-to-child relationships downward.
- Generation depth is capped to protect large graphs.
- The family network combines generation-based ancestor and descendant information.
- The person-tree graph supports Ancestors, Descendants, and Both directions.
- **[NEW]** The selected person is generation 0. Default depth is 5; maximum is 10.
- **[NEW]** Track visited people to stop cycles. A person reached by two paths appears once, at the shortest distance, with all links.
- **[NEW]** Biological and adoptive links are followed by default. Step and foster links can be switched on.

#### Derived Relationships **[FIX]**

| Relationship | Calculation |
|---|---|
| Full sibling | Shares two biological or adoptive parents |
| Half sibling | Shares exactly one biological or adoptive parent |
| Step sibling | Child of a parent's spouse, with no shared parent |
| Grandparent / grandchild | Parent of parent / child of child |
| Uncle or aunt | Sibling of a parent (from shared grandparents or a stored sibling link) |
| Nephew or niece | Child of a sibling |
| First cousin | Child of an uncle or aunt, excluding self and own siblings |
| Current / former spouse | Active / ended marriage |
| In-law | Spouse's parent or sibling, sibling's spouse, or child's spouse |

Every result excludes the selected person and removes duplicates. Cousins no longer depend on sibling links being entered by hand.

### Marriages

- **[FIX]** Both participants must exist. A participant whose primary family differs from the selected family receives a `Marriage` membership in the same transaction; an earlier membership is restored instead of duplicated. **[CODE]** Implemented.
- Marriage participants must be different people.
- Marriage date must not precede either participant's birth date.
- Only one active marriage is allowed for a participant pair.
- **[FIX]** Marriage type records the ceremony: CommonLaw, Religious, Civil, Other or Unknown. First and second marriage are calculated from date order.
- End reasons include Divorce, Widowed, Annulment, and Separation.
- **[NEW]** An active marriage has no end date and no end reason. An end date requires a reason; the date may be unknown when only the reason is known.
- **[NEW]** Marriage date cannot be in the future or after either participant's death. End date cannot precede the marriage date or follow the first death.
- **[NEW]** Periods for the same pair cannot overlap.
- **[NEW]** By default a person can have only one active marriage. A family setting may allow more.
- **[NEW]** Marriage between ancestor and descendant, or between full or half siblings, is blocked. Cousin marriage is allowed.
- **[NEW]** A participant under 18 on the marriage date produces a warning that must be confirmed (historical records).
- **[NEW]** Recording a death ends that person's active marriages as `Widowed` on the death date. Correcting the death reverses only those automatic changes.
- **[NEW]** A marriage automatically supplies the spouse link and the marriage or divorce event. Users do not enter them again.
- **[CODE]** Enforced today: different people, both exist, marriage date not before either birth date, no second active marriage for the same pair. Update checks only the birth date. **Not enforced:** end date with reason, future or after-death dates, overlapping periods, one active marriage per person, close-relative block, under-18 warning, automatic widowhood on death, generated marriage events.

### Family Events and Timeline

- Events have family, optional person, optional location, event type, date, title, and description.
- Event person and location must belong to the event family context.
- Events can be queried by family, person, timeline, or event type.
- Birth, marriage, divorce, death, graduation, migration, employment, military service, anniversary, reunion, and custom event types are supported.
- **[NEW]** Birth, death, marriage and divorce events are generated from person and marriage records, are read-only and are never duplicated.
- **[NEW]** A manual personal event cannot precede the person's birth. After death, only Anniversary and Other are allowed.
- **[NEW]** Future dates are allowed only for FamilyReunion, Anniversary and Other.
- **[NEW]** Timeline results are ordered by date, then creation time, and respect person visibility.

### Locations and Map

- Locations support address components, coordinates, dates, and location type.
- Migration map data is derived from family locations.
- A location may be associated with a person and/or used by family events.
- **[FIX]** Every location has a `FamilyId`, so family ownership can be checked.
- **[FIX]** `Locations.PersonId` is the only person-location association, and residence dates stay on `Locations`. **[CODE]** Implemented; no `PersonLocations` table exists in the EF model. A location with no person is a family place.
- **[NEW]** Latitude is -90 to 90 and longitude -180 to 180; provide both or neither. End date cannot precede start date.
- **[NEW]** Migration paths are ordered by residence start date. Undated entries are not connected.
- **[NEW]** Viewers and Guests see living persons' locations at city level only. Hidden addresses never appear on the map.

### Documents

- Documents support version grouping, version numbers, access levels, descriptions, content type, size, and current-version state.
- Supported access levels are FamilyOnly, EditorsOnly, and Private.
- Uploaded files are stored through `IBlobStorageService`.
- Document preview and download require access validation.
- **[FIX]** Deleting a document requires FamilyAdmin or FamilyOwner of that family, or a platform Admin.
- **[NEW]** Access: `FamilyOnly` = Viewer and above; `EditorsOnly` = Editor and above; `Private` = uploader, FamilyAdmin, FamilyOwner and the linked user. Guests have no document access. Person privacy flags can restrict further.
- **[NEW]** Allowed by default: PDF, JPG, PNG, DOCX; maximum 25 MB. Verify file content, not only the extension. Scan for malware.
- **[NEW]** The server generates storage names. Download links are short-lived.
- **[NEW]** A new upload creates a new version in one transaction. Numbers are never reused. Exactly one version is current. Deleting it promotes the latest remaining version.
- **[NEW]** An optional expiry date drives document-expiry notifications.
- **[NEW]** Deleted files are retained for 30 days, then purged.
- **[CODE]** Delete needs `FamilyAdmin` or above (family filter). Versioning, `IsCurrent` and per-person `HideDocuments` are implemented. **Not found:** file type or size checks, malware scan, `ExpiryDate`, a 30-day purge, and a filtered unique index for one current version.

### Media

- Media supports family/person association, media type, file metadata, thumbnail path, view count, and uploader.
- Media types include profile, family, wedding, childhood, video, audio, document scan, certificate, and other.
- **[NEW]** Media uses the same access levels as documents, plus `Public` for Guest viewing.
- **[NEW]** Proposed limits: image 10 MB, audio 50 MB, video 500 MB. Accept only listed content types.
- **[NEW]** A linked person must belong to the media's family. A person has at most one active profile photo.
- **[NEW]** Contributors may edit or delete only their own uploads.
- **[CODE]** Media has no access level or size limit. Upload needs `Contributor`; edit and delete need `Editor`, so the "own uploads" rule for Contributors is not applied. `ThumbnailPath` is never filled (the job only counts media).

### Sharing

- Families can be shared by user ID.
- Access levels include FamilyOwner, FamilyAdmin, Editor, Contributor, Viewer, and Guest.
- Sharing supports expiry dates and notes.
- Duplicate family/user shares are unique.
- **[NEW]** Only FamilyOwner and FamilyAdmin can share. A FamilyAdmin can grant only Editor or lower and cannot change an owner or another admin.
- **[NEW]** Users cannot change their own access. `FamilyOwner` is assigned only by ownership transfer.
- **[NEW]** Sharing again updates the existing record, restoring it if it was revoked.
- **[NEW]** Expiry must be in the future (stored in UTC). Expired or revoked access stops immediately, including cached responses and SignalR messages.
- **[NEW]** Invitations by email are single-use, expire after 7 days and can be accepted only by that verified email.
- **[CODE]** Implemented in `FamilySharingController`: only `FamilyOwner` and `FamilyAdmin` manage sharing; nobody changes their own access; `FamilyOwner` cannot be assigned or removed here; an admin cannot grant or change admin or owner. Sharing again restores a deleted row. **Not implemented:** invitations, a rule that expiry must be in the future, and email verification.

### Notifications

- Notifications contain user, type, title, message, related entity, read state, and date.
- Notification types cover birthdays, anniversaries, events, members, updates, sharing, invitations, relationships, and document expiry.
- Users can list, list unread, mark read, and delete notifications.
- SignalR provides real-time notification delivery.
- **[FIX]** Send only to users with active access to the family who may see the related person and field. Never broadcast to all users.
- **[NEW]** Users can read, update and delete only their own notifications.
- **[NEW]** One notification per user, type, related entity and occurrence date, even if a job reruns.
- **[NEW]** Dates are evaluated in the family's configured time zone. A 29 February date is observed on 28 February in non-leap years.
- **[NEW]** Users can switch notification types off.

### Audit Logging

- Audit records capture action, entity, entity ID, old/new values, user, IP address, user agent, and change date.
- Actions include Create, Update, Delete, Restore, Export, and Import.
- Audit data can be queried by user or entity.
- **[NEW]** Record logins, failed logins, access changes, ownership transfers and confirmed warnings.
- **[NEW]** Never log passwords, hashes or tokens. Audit records cannot be edited.
- **[NEW]** Platform Admin sees all records; FamilyOwner and FamilyAdmin see only their family's.
- **[CODE]** `AuditLogsController` is `AdminOnly`, so family owners and admins cannot see their own family's records. `AuditAction` has no login, failed-login or access-change values.

### Dashboard, Search and Reports **[NEW]**

- Include only records the user is allowed to see; exclude deleted records.
- Ages and upcoming dates use the family time zone. A 29 February date is observed on 28 February in non-leap years.
- Search needs at least 2 characters and returns 20 results per page (maximum 100).
- Search covers alternate names, including Tamil and Hindi text (store as Unicode `nvarchar`).

### Administration

- Administrators can list users and roles.
- Administrators can activate/deactivate users.
- Administrators can assign/remove role assignments.
- Administrators can list/create relationship types.
- Event types and permissions are available to the administration UI.
- Local UI settings are stored in browser local storage.
- **[NEW]** An administrator cannot deactivate themselves, and the last active Admin cannot be removed or deactivated.
- **[CODE]** The first Admin can be provisioned from temporary `BootstrapAdmin__*` deployment secrets after migrations. The SQL seed creates roles only and does not create an admin user.
- **[CODE]** Administration and audit endpoints use the `AdminOnly` policy. Deactivation and role changes update the user's security stamp, so existing access tokens stop working.
- **[FIX]** Built-in relationship and event types cannot be edited or deleted. A custom relationship type is a label mapped to a basic category. A type in use can be deactivated but not deleted.

## 4. Database Table Structure

Common columns on domain entities:

| Column | Purpose |
|---|---|
| Id | GUID primary key |
| CreatedDate | Record creation timestamp |
| UpdatedDate | Last modification timestamp |
| CreatedBy | Creator identity |
| ModifiedBy | Modifier identity |
| IsDeleted | Soft-delete marker |
| RowVersion | Concurrency token |

### Core Tables

| Table | Key fields | Relationships |
|---|---|---|
| `Families` | FamilyId/Id, FamilyName, FamilyCode, Description, Origin, Country, Region, IsPrivate, OwnerId | One-to-many with persons, marriages, media, sharing |
| `Persons` | FamilyId, BirthFamilyId, OriginalFamilyId, names, gender, birth/death, privacy fields | Belongs to family; has addresses, documents, locations, media, names, memberships |
| `Relationships` | PersonId, RelatedPersonId, RelationshipType, Category, Subtype, StartDate, EndDate, Notes | **[CODE]** The active relationship table (entity `PersonRelationship`). Parent is `PersonId`, child is `RelatedPersonId` |
| `Addresses` | PersonId, AddressLine1/2, City, State, Country, PostalCode | Many addresses per person |
| `Documents` | PersonId, name/type, file path, content type, size, version group, version number, access level | Many versions per document group |
| `Users` | Email, password hash, first/last name, IsActive | Many-to-many roles through UserRoles |
| `Roles` | Name, Description | Many-to-many users through UserRoles |
| `UserRoles` | UserId, RoleId | Unique pair |

### Core Module Tables

| Table | Key fields | Relationships |
|---|---|---|
| `Marriages` | FamilyId, Person1Id, Person2Id, dates, place, type, end reason, notes | Family and two persons |
| `Locations` | FamilyId, PersonId, location and address fields, coordinates, residence dates, location type | Family and optional person association |
| `FamilyEvents` | FamilyId, PersonId, LocationId, EventType, date, title, description | Family, optional person/location |
| `Media` | FamilyId, PersonId, file metadata, thumbnail, size, uploaded by, view count | Family and optional person |
| `Notifications` | UserId, type, title, message, entity references, read state, date | One user |
| `AuditLogs` | UserId, action, entity name/id, old/new values, IP, user agent, date | Optional user |
| `FamilySharings` | FamilyId, SharedWithUserId, access level, expiry, notes | Family and user |

### Normalized/Specialized Tables

| Table | Purpose |
|---|---|
| `PersonNames` | Multiple/alternate person names and name type |
| `PersonFamilyMemberships` | Person/family membership type, date range, primary flag (one primary per person) |
| `RelationshipTypes` | Relationship type catalog used with the `Relationships` table |
| `RefreshTokens` | **[CODE]** Hashed refresh tokens with session ID, expiry, revoke time and replacement hash |
| `EventTypes`, `Permissions` | Exist only in `database/*.sql`. No EF entity maps them; the API serves event types and permissions from code catalogs |
| `PersonRelationships`, `PersonLocations`, `FamilyUsers` | Not in the EF model. Retired; do not create or read them |

### Source of Truth **[FIX]**

Overlapping tables must not be written independently. **[CODE]** The code already uses a single source for each:

| Data | Use | Do not use |
|---|---|---|
| Person relationships | `Relationships` (Category, Subtype) | `PersonRelationships` |
| Person locations | `Locations.PersonId` | `PersonLocations` |
| Family access | `Families.OwnerId` for the owner; `FamilySharings` for everyone else | `FamilyUsers` |
| Spouses | `Marriages` | Spouse rows in `Relationships` |

An unclassified legacy row keeps `Category = Legacy` and is ignored.

### Schema Additions **[NEW]**

Status is from the migrations and the EF model.

| Table | Add | Status |
|---|---|---|
| `Users` | SecurityStamp | Done |
| `Users` | EmailConfirmed, FailedLoginCount, LockoutEnd, TimeZone | Not done |
| `Families` | TimeZoneId, DeletionBatchId | Done |
| `Families` | AllowMultipleActiveMarriages | Not done |
| `Persons` | IsDeceased, DateOfBirthPrecision, DateOfDeathPrecision, DeletionBatchId | Done |
| `Persons` | LinkedUserId | Not done |
| `Relationships` | Category, Subtype | Done |
| `Relationships` | Status, ConfirmedBy, ConfirmedDate | Not done (no workflow) |
| `Locations` | FamilyId | Done |
| `Notifications` | OccurrenceDate | Done |
| `RefreshTokens` | UserId, SessionId, TokenHash, ExpiresAt, RevokedAt, ReplacedByTokenHash | Done |
| `Documents` | ExpiryDate | Not done |
| `Media` | AccessLevel | Not done |
| `FamilyEvents` | SourceType, SourceId | Not done |
| `AuditLogs` | FamilyId | Not done |
| `Marriages` | EndedAutomatically | Not done |
| `UserTokens`, `FamilyInvitations`, `NotificationPreferences`, `ImportJobs` | New tables | Not done |

### Important Constraints and Indexes

- Unique family code.
- Unique normalized user email.
- Unique role name.
- Unique user-role pair.
- Unique family-user share pair.
- **[FIX]** Filtered unique relationship on (PersonId, RelatedPersonId, Category, Subtype) for active rows with `Category > 0`. **[CODE]** Implemented.
- Relationship normalization rejects person A equal to person B.
- Document versions are unique per document group and version number.
- Soft-delete query filters are applied to core entities.
- Indexes support family/person lookup, relationship lookup, family events, notifications, media, audit history, and location lookup.
- **[NEW]** One current version per document group (filtered unique index). **[CODE]** Not done; only (DocumentGroupId, VersionNumber) is unique.
- **[NEW]** Unique notification on (UserId, type, related entity, occurrence date), including soft-deleted rows. **[CODE]** Implemented as a filtered unique index; one primary membership per person is also a filtered unique index.
- **[NEW]** Check constraints for date order and coordinate ranges. **[CODE]** Not done; the rules live only in handlers.
- **[NEW]** Unique indexes ignore soft-deleted rows only where reuse is intended. Family code, email, document version numbers and notification keys are never reused.

## 5. Enums and Value Catalog

| Enum | Values |
|---|---|
| Gender | Unknown (0), Male, Female, Other **[CODE]** |
| RelationshipType | 41 values, Father (1) through Sibling (41). **[FIX]** Input and display labels only; the stored meaning comes from category and subtype |
| RelationshipCategory **[CODE]** | Legacy (0), ParentChild (1), Sibling (2). Spouses come from `Marriages` |
| RelationshipSubtype **[CODE]** | Biological, Adoptive, Step, Foster, FullSibling, HalfSibling, UnknownSibling |
| RelationshipStatus **[NEW]** | Pending, Confirmed, Rejected. Not in the code (see section 3) |
| DatePrecision **[NEW]** | Exact, MonthYear, YearOnly, Approximate, Unknown |
| EventType | Birth, Marriage, Divorce, Death, Graduation, Migration, Employment, MilitaryService, Anniversary, FamilyReunion, Other |
| MarriageType **[FIX]** | CommonLaw (3), Religious (4), Civil (5), Other (6), Unknown (7). Old values 1 and 2 were migrated to Unknown **[CODE]** |
| MarriageEndReason | Divorce, Widowed, Annulment, Separation |
| MediaType | ProfilePhoto, FamilyPhoto, WeddingPhoto, ChildhoodPhoto, Video, Audio, DocumentScan, Certificate, Other |
| NotificationType | Birthday, Anniversary, FamilyEventReminder, NewMember, FamilyUpdate, SharedWithYou, Other, RelationshipUpdate, DocumentExpiry, FamilyInvitation |
| DocumentAccessLevel | FamilyOnly, EditorsOnly, Private |
| MediaAccessLevel **[NEW]** | Public, FamilyOnly, EditorsOnly, Private. Not in the code |
| PersonVisibility | Public, FamilyOnly, Restricted, Private |
| MembershipType | Birth, Lineage, Marriage, Adoption, StepFamily, Household, Other |
| NameType | BirthName, MaidenName, MarriedName, PreviousName, PreferredName, Alias |
| AuditAction | Create, Update, Delete, Restore, Export, Import. **[NEW]** Login, LoginFailed, AccessChange are not in the code |
| FamilyAccessLevel | FamilyOwner (1), FamilyAdmin (2), Editor (3), Contributor (4), Viewer (5), Guest (6). Aliases `Owner` and `Admin` exist. A lower number means more access |
| UserRole **[CODE]** | Same six values plus aliases `Admin = FamilyOwner` and `FamilyManager = FamilyAdmin`. Avoid it: the platform role named `Admin` is a different thing |

**[NEW]** Give every enum member an explicit number and never renumber stored values. Add new values at the end. When migrating, convert old `FirstMarriage` and `SecondMarriage` rows to `Unknown` before removing those values.

## 6. Authorization Model

| Role | Intended access |
|---|---|
| FamilyOwner | Full family ownership and management |
| FamilyAdmin | Family administration and member/relationship management |
| Editor | Edit family, persons, relationships, media, documents, and tree |
| Contributor | Create persons, relationships, media, documents, and family content |
| Viewer | Read family/person/tree/document/media content |
| Guest | Limited read access |
| Admin | Administrative alias/full access |
| FamilyManager | Administrative alias for family management |

### Evaluation Rules **[FIX]**

- Platform roles are `Admin` and `User`. `FamilyOwner` to `Guest` are **per-family** access levels.
- `FamilyManager` is a legacy alias of `FamilyAdmin` for one family, never a platform-wide role.
- Allow a request only if the user is a platform Admin, or has active access to the record's family with the required permission **and** passes the record's visibility rule.
- Find the family from the stored record, not from an ID supplied by the client.
- No access returns 404, so records are not revealed. Access without the permission returns 403.

### Enforced Access Levels **[CODE]**

Access is enforced by `FamilyAccessFilter` on controllers, not by the permission catalog. It finds the family from the route, body or stored record. No access returns 404; too low a level returns 403. A platform `Admin` skips the filter. A lower access number means more access, and the level shown is the minimum.

| Action | Minimum level |
|---|---|
| Any read (GET) | Guest, then person visibility and hide flags apply |
| Create a family | Any signed-in user (no filter) |
| Update a family | Editor |
| Delete, restore or transfer a family | FamilyOwner (checked in the handler) |
| Create a person, address, document, marriage, event, media or relationship | Contributor |
| Update a person, address, document, marriage, event, media or relationship | Editor |
| Delete a person, address or document | FamilyAdmin |
| Delete a marriage, event, media or relationship | Editor |
| Create, update or delete a location | Editor |
| Import data | Editor |
| Export data | FamilyAdmin |
| Share a family or change sharing | FamilyOwner or FamilyAdmin (checked in the controller) |
| Administration and audit logs | Platform `Admin` |

The `PermissionCatalog` policies (`Family.View` and the others), `FamilyWrite` and `FamilyRead` are registered in `Program.cs` but no controller uses them. They require family role names in the JWT, which only holds platform roles. Remove them or switch to the filter so there is one rule.

### Permission Matrix **[NEW]**

Required behaviour. Where it differs from the table above, the table above is what the code does.


O = FamilyOwner, A = FamilyAdmin, E = Editor, C = Contributor, V = Viewer, G = Guest. "Own" = records the user created. "Limited" = Public items only.

| Permission | O | A | E | C | V | G |
|---|---|---|---|---|---|---|
| `Family.View` | Yes | Yes | Yes | Yes | Yes | Limited |
| `Family.Update` | Yes | Yes | Yes | No | No | No |
| `Family.Delete` **[NEW]** | Yes | No | No | No | No | No |
| `Member.Invite` | Yes | Yes | No | No | No | No |
| `Member.Remove` | Yes | Yes | No | No | No | No |
| `Person.View` | Yes | Yes | Yes | Yes | Yes | Limited |
| `Person.Create` | Yes | Yes | Yes | Yes | No | No |
| `Person.Update` | Yes | Yes | Yes | Own | No | No |
| `Person.Delete` | Yes | Yes | No | No | No | No |
| `Relationship.View` **[NEW]** | Yes | Yes | Yes | Yes | Yes | Limited |
| `Relationship.Create` | Yes | Yes | Yes | Pending | No | No |
| `Relationship.Update` | Yes | Yes | Yes | Own pending | No | No |
| `Relationship.Delete` | Yes | Yes | Yes | Own pending | No | No |
| `Media.View` | Yes | Yes | Yes | Yes | Yes | Limited |
| `Media.Upload` | Yes | Yes | Yes | Yes | No | No |
| `Media.Delete` | Yes | Yes | Yes | Own | No | No |
| `Document.View` | Yes | Yes | Yes | Yes | Yes | No |
| `Document.Upload` | Yes | Yes | Yes | Yes | No | No |
| `Document.Delete` **[NEW]** | Yes | Yes | No | No | No | No |
| `FamilyTree.View` | Yes | Yes | Yes | Yes | Yes | Limited |
| `FamilyTree.Edit` | Yes | Yes | Yes | No | No | No |
| `Marriage.Manage` **[NEW]** | Yes | Yes | Yes | No | No | No |
| `Event.Manage` **[NEW]** | Yes | Yes | Yes | Own | No | No |
| `Location.Manage` **[NEW]** | Yes | Yes | Yes | Own | No | No |
| `Data.Import` **[NEW]** | Yes | Yes | No | No | No | No |
| `Data.Export` **[NEW]** | Yes | Yes | No | No | No | No |
| `Audit.View` **[NEW]** | Yes | Yes | No | No | No | No |

Viewing is always further limited by visibility and document/media access levels.

## 7. API Surface

| Controller | Main endpoints |
|---|---|
| `AuthController` | Register, login, refresh, logout **[CODE]** |
| `FamiliesController` | Create, get, list, search, update, delete, restore, transfer ownership **[CODE]** |
| `PersonsController` | Person CRUD/search plus restore, lifecycle-check, ancestors, descendants, generations, network, siblings, spouse, cousins |
| `RelationshipsController` | Relationship CRUD/types plus add-related, add-child, confirm-relationships, person, family tree, ancestors, descendants, hierarchy |
| `AddressesController` | Address CRUD by person |
| `DocumentsController` | Upload, preview, download, versions, CRUD, person filtering |
| `FamilyEventsController` | Event CRUD, family/person filtering, timeline, event type |
| `MarriagesController` | Marriage CRUD and family/person/spouse queries |
| `LocationsController` | Location CRUD, person/type queries, migration map |
| `MediaController` | Media CRUD/upload and family/person/type queries |
| `NotificationsController` | List, unread, mark read, delete |
| `FamilySharingController` | Share/list/update/remove/check access |
| `ImportExportController` | Excel template, family export/import by format |
| `DashboardController` | Dashboard metrics |
| `SearchController` | Global family search |
| `AuditLogsController` | User/entity audit queries |
| `AdministrationController` | Users, roles, role assignment, relationship types, event types, permissions |

**[CODE]** The rate limiter already names `/auth/forgot-password` and `/auth/reset-password`, but those endpoints do not exist yet.

All API routes use API version `v1.0`, for example:

`/api/v1.0/Persons`

### Required Endpoints **[NEW]**

| Controller | Add |
|---|---|
| `AuthController` | Verify email, forgot/reset password, change password (refresh and logout exist) |
| `FamiliesController` | None (restore and transfer exist) |
| `PersonsController` | None (restore and lifecycle-check exist) |
| `RelationshipsController` | Confirm and reject, only if you add the approval status |
| `FamilySharingController` | Invite, accept, decline, cancel invitation |
| `NotificationsController` | Get/update preferences |
| `ImportExportController` | Import preview, job status, error report |

### Response Rules **[NEW]**

| Status | Use |
|---|---|
| 400 | Validation failure, with field errors |
| 401 | Missing or invalid sign-in |
| 403 | Signed in, but permission is missing |
| 404 | Not found, or no access to the family |
| 409 | Duplicate or concurrency conflict |
| 422 | Warning that needs confirmation |
| 429 | Rate limit exceeded |

Errors use Problem Details format. Lists return 20 items per page (maximum 100).

## 8. CQRS and Service Logic

- Commands use MediatR for creates, updates, deletes, registration, login, sharing, notifications, and uploads.
- Queries use MediatR for lists, detail lookups, tree construction, search, generation, dashboard, and audit data.
- Validation behavior runs FluentValidation before command handlers.
- Unit of Work exposes repositories and save operations.
- AutoMapper converts entities to DTOs.
- Current-user service supplies request identity for auditing and authorization context.
- Cache output policies cache family/person/document/tree responses.
- Redis provides distributed family cache support.
- Soft deletion is enforced with EF Core query filters.
- Concurrency is supported through row version fields.
- **[NEW]** A shared authorization behaviour checks family access for every command **and** query. **[CODE]** Not present. The check is an MVC action filter on controllers, so it does not cover jobs or code that calls handlers directly. Some handlers add their own checks (family delete, ownership transfer, person restore).
- **[NEW]** Related changes (death and widowhood, marriage and membership, document versions, ownership transfer, import) run in one transaction.
- **[FIX]** Cache keys vary by user or effective access. A response for one user is never served to another with different access. **[CODE]** Partial: family-tree cache keys include the user; other cached responses do not.
- **[FIX]** Clear affected family, person and tree caches after every successful change, including access changes. **[CODE]** Partial: relationship, marriage and sharing handlers invalidate the family cache; not every mutation does.
- **[NEW]** Updates send `RowVersion`; a mismatch returns 409 and the user reloads before saving.
- **[NEW]** Query filters do not check permissions. Any query that ignores filters (restore, audit) needs its own authorization.

## 9. Scheduled and Background Jobs

Hangfire is configured with SQL Server storage and registers recurring jobs at application startup.

| Job | Schedule in code | Current behavior | Required behavior |
|---|---|---|---|
| `generate-thumbnails` | Hourly | Counts media items and writes completion logging | **[FIX]** Queue on upload; hourly retry for missing thumbnails |
| `birthday-notifications` | Hourly | **[CODE]** Uses each family's time zone; living, visible people only; recipients from family access, share expiry and visibility; one notification per user and local date; 29 February on 28 February in non-leap years | Done |
| `anniversary-notifications` | **Daily** | **[CODE]** Same recipient and visibility rules, both spouses living, active marriages | **[FIX]** Run hourly. A daily run in UTC misses the local date for most time zones |
| `rebuild-family-tree-cache` | Hourly | Logs only | **[FIX]** Remove once caches are cleared on every change |
| `rebuild-search-index` | Not scheduled | The method remains but does nothing | Keep unscheduled until a provider exists |
| `event-reminders` **[NEW]** | Not present | None | Remind 7 days and 1 day before an event |
| `document-expiry` **[NEW]** | Not present | None | Remind 30 days and 7 days before expiry |
| `cleanup` **[NEW]** | Not present | None | Purge expired tokens, invitations and files past retention |

**[NEW]** Jobs must be safe to rerun, retry with a limit, log failures and use only data the recipient may see.

Additional callable background operations:

| Operation | Status |
|---|---|
| GEDCOM import processing | Validates file and family; import parsing is not fully implemented |
| Family report generation | Counts family members and logs report request |
| Family PDF generation | Placeholder; PDF provider is not configured |
| Thumbnails | Placeholder; actual thumbnail generation is not fully implemented |

## 10. Infrastructure and Cross-Cutting Features

- Global exception middleware.
- Request/response logging middleware.
- Hangfire dashboard `/hangfire`.
- Health endpoint `/health`.
- Swagger UI at the application root. **[CODE]** It is enabled in every environment, not only development. Restrict it in production.
- **[FIX]** API rate limiting: 120 requests per minute per fixed window, counted per user (per IP when anonymous). Sign-in and reset endpoints: 10 per minute per IP.
- CORS allowlist for configured React origins.
- JWT validation checks issuer, audience, signing key, and lifetime.
- Redis distributed cache; Redis failures are tolerated in cache consumers.
- OpenTelemetry tracing and metrics with OTLP export.
- Serilog console and rolling file logging.
- **[FIX]** Run database migrations as a deployment step. If a migration fails, stop the release; do not serve traffic on a partial schema. **[CODE]** Partial: the API still migrates at startup, but stops if a migration fails.
- Blob storage supports Azure or development connection configuration.
- SignalR notification hub at `/hubs/notifications`.
- **[NEW]** `/hangfire` is limited to platform Admins. Public health output shows no internal details. **[CODE]** In production the dashboard allows any signed-in user, and in development everyone. `Program.cs` uses its own `HangfireAuthFilter`; `Middleware/HangfireAuthorizationFilter.cs` is a second, unused copy.
- **[NEW]** Logs exclude passwords, tokens and personal data in request or response bodies.
- **[NEW]** The SignalR hub requires authentication and sends only to the intended user.
- **[NEW]** Keep secrets outside source control; require HTTPS; back up the database and files and test restoring them.
- **[CODE]** `appsettings.json` contains a JWT signing key, and `docker/docker-compose.yml` contains a database password and the JWT key. Treat them as exposed now that the repository is public: generate new values, load them from environment variables or a secret store, and remove them from the files.
- **[CODE]** Project layout: `FamilyTree.Infrastructure` excludes its `Data` folder from compilation and `FamilyTree.Persistence` compiles those files through a link. Migrations therefore sit in two folders (`Infrastructure/Data/Migrations` and `Persistence/FamilyTree/Infrastructure/Data/Migrations`) but build into one assembly. `FamilyTree.Identity` and `FamilyTree.Shared` contain no code. Consolidate when convenient.
- **[CODE]** `docs/Production-Hardening.md` and the Swagger description still describe the old `FamilyWrite`/`FamilyRead` and `Viewer` roles. Update them.

## 11. Frontend State and Integration

- **[FIX]** Redux Toolkit holds the access token (in memory), email, and user ID. The refresh token stays in the secure cookie. **[CODE]** The access token, email and user ID are stored in `localStorage` (`family-tree-token` and others), so a script injected into the page can read the token. Keep the token in memory and sign in again through the refresh cookie after a reload.
- Axios attaches bearer tokens through a request interceptor.
- **[FIX]** On 401, try one refresh. If it fails, clear authentication state and redirect to login. A 403 shows "no permission" and keeps the user signed in. **[CODE]** The one-shared-refresh-and-retry flow is implemented. A "no permission" message for 403 was not checked.
- **[FIX]** API base URL comes from environment configuration; `https://localhost:56082/api/v1.0` is for development only. **[CODE]** Implemented through `VITE_API_BASE_URL`.
- **[CODE]** The family page lets an owner or admin set the family time zone. The missing screens listed in section 2 (register, verify, reset, profile, invitations) are not built.
- Frontend routes are centralized in `App.tsx`.
- English, Tamil, and Hindi navigation labels are supported.
- Language and compact-navigation preferences use browser local storage.
- Administration tabs share one API-backed management page.
- React Flow and Dagre generate the visual family tree layout.
- React Leaflet displays map locations.
- **[NEW]** Hide actions the user cannot perform; the server still enforces every rule.
- **[NEW]** Show field errors, warning confirmations and concurrency conflicts clearly.
- **[NEW]** Refresh affected lists and the tree after changes.
- **[NEW]** Translate validation messages as well as navigation labels.

## 12. Data Import and Export

- Excel template download and family Excel import/export are represented.
- Import/export controller supports GEDCOM, JSON, CSV, and Excel-oriented formats.
- Seed and migration SQL scripts exist for schema, normalization, RBAC, and search indexes.
- Import/export completeness should be confirmed against provider implementation before production use.

### Import Rules **[NEW]**

**[CODE]** Export requires `FamilyAdmin` and import requires `Editor`. Whether the import preview, one transaction and duplicate protection exist was not checked.


1. Check permission, file type and size (default 20 MB).
2. Parse into a preview that lists new records, possible duplicates and errors. Save nothing yet.
3. Apply the same person, relationship and marriage rules as manual entry.
4. Import the confirmed data in one transaction; any failure rolls back everything.
5. Report results and write an audit record. Re-uploading the same file must not create duplicates.

GEDCOM mapping: `INDI` → person; `FAM` `HUSB`/`WIFE` → spouses, with a marriage when `MARR` is present; `FAM` `CHIL` → parent-child links; `BIRT`, `DEAT`, `DIV` → dates and events. Preserve partial dates and report unsupported tags.

### Export Rules **[NEW]**

- Apply visibility and privacy flags.
- Neutralize spreadsheet formulas in CSV and Excel values.
- Use UTF-8 so Tamil and Hindi text is preserved.
- Audit every export.

## 13. Deployment

The repository includes Docker and Docker Compose configuration.

| Component | Purpose |
|---|---|
| API Dockerfile | Builds/runs the ASP.NET Core API |
| Frontend Dockerfile | Builds/runs the React application |
| Docker Compose | Coordinates application services |
| Azure pipeline | Builds and publishes CI/CD assets |
| SQL Server | Primary relational database |
| Redis | Distributed cache |
| Azure Blob Storage | Document/media storage |
| Hangfire SQL Server storage | Job scheduling and execution |

## 14. Testing and Verification

Current automated coverage includes:

- Ancestor generation tests.
- Descendant generation tests.
- Authentication handler tests.
- Command and validator tests.
- Controller tests.
- Document command handler tests.
- Relationship graph edge cases.
- Relationship query tests.
- Query handler coverage tests.
- Command handler coverage tests.
- **[CODE]** Added since: documented core behaviour, family access filter, person and family lifecycle, and remaining system-fix tests (relationship normalization, marriage memberships, locations, refresh-token rotation, anniversary reminders). They run on EF Core InMemory. Tests were not run for this review.

Recommended verification matrix:

| Area | Required checks |
|---|---|
| Authentication | Registration, login, inactive user, invalid password, token roles, **lockout, refresh reuse, revocation, reset expiry** |
| Families | CRUD, soft delete, family code uniqueness, owner access, **ownership transfer, restore** |
| Persons | CRUD, birth family/original family, privacy, alternate names, **partial dates, each visibility level** |
| Relationships | Duplicate, self, reverse duplicate, active date range, **direction, cycles, parent limits, pending workflow** |
| Derived relationships **[NEW]** | Full, half and step siblings; uncles and aunts; cousins without stored sibling links; in-laws |
| Marriages | Participant family, birth date, active marriage, end state, **death handling, close relatives** |
| Documents | Upload, version, access level, preview/download, delete, **file validation, concurrent versions** |
| Sharing | Duplicate share, expiry, access levels, **escalation attempts, invitations** |
| Notifications | Create, unread filter, mark read, delete, **recipients, no duplicates, time zone, 29 February** |
| Generations | Ancestor/descendant depth, cycles, missing persons |
| Administration | Role assignment/removal, active state, relationship type uniqueness, **last Admin** |
| API | Authentication, authorization, pagination, cache, rate limiting, **cross-family access** |
| Import/export **[NEW]** | Rollback, duplicates, Unicode, privacy filtering |

**[NEW]** EF Core InMemory does not enforce SQL Server constraints, filtered indexes or real transactions. Add integration tests against SQL Server for those rules.

## 15. Known Implementation Boundaries

- Background thumbnail generation is currently counting media rather than generating thumbnails.
- GEDCOM processing validates input but does not fully parse/import content.
- PDF/report generation is not fully implemented.
- Search-index rebuilding is currently a placeholder.
- Redis and blob storage require infrastructure availability for production behavior.
- Event relationship-type administration is catalog-backed rather than custom CRUD-backed.
- The frontend bundle may require code splitting for large production deployments.
- Package license and vulnerability warnings should be resolved before production release.

### Verified Implementation Status **[CODE]**

Read from the source in the GitHub repository on 5 December 2026. The code was not built, the tests were not run, and no database was used. "Open" means the rule is not in the code; "Partial" means some of it is.

| Requirement | Status | What the code does |
|---|---|---|
| .NET 10 LTS | Done | All projects target `net10.0` |
| Registration gives platform `User` role only | Done | Fails with a logged error if the role is missing. The `SeedPlatformUserRole` migration must be applied |
| Relationship direction and normalization | Done | `RelationshipNormalizer`; spouses come from marriages; legacy rows isolated |
| Cycle, two-parent and birth-order checks | Done | In `CreateRelationshipCommandHandler` |
| Other relationship checks (deaths, ages, conflicts) | Open | Not enforced |
| Derived siblings and cousins | Done | Siblings from shared parents plus stored sibling links; cousins through the parents' siblings, including shared grandparents |
| Marriage membership for a spouse from another family | Done | Same transaction; old membership restored |
| Other marriage rules | Open | See the marriage section |
| Location family ownership and single person link | Done | `Locations.FamilyId` and `Locations.PersonId` |
| Single source of truth for each kind of data | Done | No parallel tables in the EF model |
| Filtered unique relationship, primary membership, notification key | Done | Filtered unique indexes |
| Unused permission policies | Done in patch | Removed from `Program.cs`; only `AdminOnly` remains |
| Per-family authorization | Partial | `FamilyAccessFilter` on 10 controllers; not on jobs or direct handler calls |
| Document delete needs `FamilyAdmin` | Done | Through the filter |
| Notification recipients and visibility | Done | Birthday and anniversary jobs |
| Hourly time-zone birthday and anniversary jobs | Done | Anniversary job changed to hourly in the fix patch; an unknown family time zone now falls back to UTC |
| Refresh-token rotation, reuse detection, logout | Done | Cookie, hashed, rotated; whole session revoked on reuse |
| Security stamp checked on every request | Done | Role change and deactivation change the stamp |
| Email verification, lockout, password reset and change | Open | Not in the code |
| Password policy (12 characters, common passwords) | Done in patch | 12 characters, at most 72 bytes, common passwords and password equal to email rejected. Lockout and reset remain open |
| Rate limiting (120 a minute, 10 a minute for sign-in) | Done | Counted per user, or per IP when anonymous |
| Access token kept in memory | Done in patch | Was in `localStorage`. Now memory only; the session is restored from the refresh cookie on reload; old stored tokens are removed |
| One refresh and retry on 401 | Done | Shared in-flight refresh |
| API base URL from environment | Done | `VITE_API_BASE_URL` |
| Hangfire dashboard limited to Admin | Done in patch | Admin only; in Development also the local machine. The duplicate filter class was removed |
| Swagger limited to development | Done in patch | Development, or `Swagger:Enabled=true` |
| Secrets out of source control | Partial in patch | Removed from `appsettings.json` and `docker-compose.yml`; the API refuses to start without a 32-byte key. The old values remain in git history and must be replaced |
| Migrations as a deployment step | Partial | Applied at startup; stops on failure |
| Cache keys per user | Partial | Family tree only |
| Cache cleared on every change | Partial | Many handlers, not all |
| Family-tree cache rebuild job | Open | Logging placeholder |
| Thumbnail generation | Open | Job only counts media |
| GEDCOM import, PDF reports, search index | Open | Placeholders |
| Document and media validation, expiry, access level | Open | Not found |
| Database check constraints, one current document version | Open | Not found |
| Audit of logins and access changes; family-level audit view | Open | `AdminOnly`, no login actions |
| Invitations and notification preferences | Open | Not in the code |
| Built-in and custom relationship types | Partial | Built-in types cannot be edited; custom types are not mapped to a category |

Items marked "Done in patch" are in `FamilyTree-fixes.patch`. Earlier verification did not compile the C# changes or run the tests; validation results for the current source are reported separately. The API sample no longer contains a seeded administrator login.

### Not checked

The dashboard, search and report filtering by visibility, the event rules, the Excel, JSON, CSV and GEDCOM import and export logic, the SignalR hub's recipient control, request logging content, the full migration scripts, `docs/API-Samples.md`, and the frontend screens other than the sign-in, API client and family page.

## 16. Decisions to Confirm **[NEW]**

| No. | Proposed default | Alternative |
|---|---|---|
| 1 | Non-private families are visible to signed-in users as Guest | Require an explicit share for everyone |
| 2 | One active marriage per person, with a family setting to allow more | Always one, or no limit |
| 3 | Marriage under 18 warns | Block |
| 4 | Contributor relationships need approval | Save as confirmed |
| 5 | Export is limited to owner and admin | Allow Editors |
| 6 | Keep the tables the code uses: `Relationships`, `Locations.PersonId`, `FamilySharings` | Move to separate tables only through a reviewed migration |
| 7 | Deleted files are kept 30 days | A different retention period |

## 17. Implementation Order **[NEW]**

Updated after the repository check. Items already done are left out.

| Priority | Work |
|---|---|
| 1. Do now | Replace the exposed JWT key and database password and change the seeded admin password; apply and build the fix patch. (Hangfire, Swagger and token storage are fixed in the patch) |
| 2. Security and accounts | Password policy, lockout, email verification, password reset and change, with session revocation; family-level audit view and login audit |
| 3. Data correctness | Marriage rules (overlap, one active marriage, relatives, dates, widowhood); remaining relationship checks; database check constraints; one current document version |
| 4. Core behaviour | Run the anniversary job hourly; clear and key caches consistently; remove or use the unused policies; file validation, size limits and media access levels |
| 5. Sharing and notifications | Invitations, share expiry validation, notification preferences, event and document-expiry reminders, cleanup job |
| 6. Unfinished features | Thumbnails, GEDCOM, PDF reports, search index; decide whether to add the relationship approval status |
| 7. Housekeeping | Consolidate the Persistence and Infrastructure project layout and migration folders; update `docs/Production-Hardening.md` and the Swagger description |
