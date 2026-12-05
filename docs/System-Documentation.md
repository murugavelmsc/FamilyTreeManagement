Family Tree Management System Documentation

How to read this revision (30 November 2026)

Tag	Meaning
(no tag)	Carried over from the original document
[FIX]	A rule that was incorrect, conflicting or unclear, now corrected
[NEW]	A rule that was missing

[FIX] and [NEW] items describe required behaviour; these tags do not indicate implementation status. Verified implementation status and known boundaries are listed in section 15. Numeric limits are proposed defaults and should be configurable. Choices that need your approval are listed in section 16.

1. System Summary

The system manages family records, genealogical relationships, marriages, documents, media, locations, family events, sharing, notifications, reporting, and administration.

Technology Stack
Area	Technology
API	ASP.NET Core 10, API versioning, Swagger/OpenAPI
Architecture	Clean Architecture, CQRS with MediatR
Validation	FluentValidation
Mapping	AutoMapper
Data	Entity Framework Core 10, SQL Server
Authentication	JWT bearer tokens, BCrypt password hashing
Authorization	Role and permission policies
Background work	Hangfire with SQL Server storage
Caching	Redis and ASP.NET output caching
Real-time updates	SignalR notification hub
Observability	Serilog, OpenTelemetry, health checks
Frontend	React 19, TypeScript, Redux Toolkit, Material UI
Visualization	React Flow, Dagre, React Leaflet
File handling	Azure Blob Storage abstraction; local/development configuration
Testing	xUnit, Moq, FluentAssertions, EF Core InMemory

[FIX] .NET 8 support ended on 10 November 2026. The backend now targets .NET 10 LTS, supported until 14 November 2028. See the .NET support policy.

2. Implemented Frontend Features
Feature	Route	Main functionality
Login	/login	Authenticated login, JWT storage, logout
Dashboard	/dashboard	Family metrics, gender/generation/location summaries, anniversaries, family growth
Family management	/families	Create, view, update, and delete family records
Members	/persons	Search and manage person profiles and family membership
Family tree	/tree	Visual family graph, ancestor/descendant views, person and relationship interaction
Generations	/generations	View ancestor or descendant generations for a selected person
Relationships	/relationships	Create, confirm, view, update, and delete relationships
Timeline and events	/timeline, /calendar	View family timeline and manage/display family events
Marriages	/marriages	Create, update, and list marriage records
Media gallery	/media	View, upload, associate, and manage family media
Documents	/documents	Upload, list, and download person documents
Locations	/locations	Manage locations and location types
Family map	/family-map	Display geocoded family locations
Reports	/reports	Generate visible report data and print/save reports
Import/export	/import-export	GEDCOM/JSON/CSV/Excel-oriented import and export operations
Global search	/search	Search across family, person, relationship, and event data
Family sharing	/sharing	Share families with users and set access levels
Notifications	/notifications	Load, mark as read, and delete notifications
Administration	/administration	Users, roles, permissions, relationship types, event types, and local settings
Language	Navigation bar	English, Tamil, and Hindi application labels
Required Screens [NEW]
Screen	Purpose
/register, /verify-email	Account creation and email verification
/forgot-password, /reset-password	Password recovery
/profile	Change password, time zone, notification preferences
/invitations/:token	Accept or decline a family invitation
3. Backend Feature Areas
Authentication and Identity
Registration creates an active user.
[FIX] Registration assigns only the platform role User. It grants no access to any family. The legacy Viewer role is not assigned to new users. If the User role is missing, registration fails with a logged error; the role is seeded by migration.
Login normalizes email addresses and verifies the password.
Login rejects inactive users and invalid credentials.
JWT contains user ID, email, name, and assigned roles.
API routes require authentication unless explicitly public.
[NEW] Email is trimmed, compared case-insensitively and unique.
[NEW] Password: at least 12 characters, common or breached passwords rejected, at most 72 bytes (the BCrypt limit; reject, never truncate).
[NEW] Email must be verified before the user can accept invitations or share a family.
[NEW] Five failed logins lock the account for 15 minutes. Login and password-reset responses do not reveal whether an email exists.
[NEW] Access tokens last 15 minutes. Refresh tokens last 7 days, are stored hashed, rotate on each use and sit in an HttpOnly, Secure, SameSite cookie. Reuse of an old refresh token revokes the whole session.
[NEW] Logout revokes the refresh token. Password change or reset, deactivation and platform role change revoke all sessions. A security stamp is checked so that old access tokens stop working immediately.
[NEW] Reset and verification tokens are single-use, stored hashed and expire (reset: 30 minutes; verification: 24 hours).
[NEW] Family access levels are not stored in the JWT. They are checked on every request.
Families
Family code is generated or provided.
Families support name, description, origin, country, region, privacy, and owner fields.
Family deletion and person deletion use soft-delete behavior.
Family list and detail operations are paginated or filtered where supported.
[NEW] Name is required (maximum 150 characters). Code is unique, case-insensitive and never reused, even after deletion.
[NEW] Any verified user can create a family. The family and the creator's FamilyOwner access are saved in one transaction.
[NEW] A family always has an owner. The owner cannot leave or be removed without transferring ownership first.
[NEW] Transfer ownership through `POST /Families/{id}/transfer-ownership`; the previous owner becomes a FamilyAdmin. Owner access cannot be changed through ordinary share updates.
[NEW] IsPrivate = true: only users with access can find or view the family. IsPrivate = false: any signed-in user receives Guest access.
[NEW] Only the owner (or a platform Admin) can delete or restore a family. Deletion marks family-scoped records with one deletion batch ID; restore recovers only that batch.
[NEW] A person who also belongs to another family is not deleted with the family. Their primary family must be reassigned first.
Persons
A person belongs to a primary family and may have birth, original, and membership family associations.
Persons support alternate names, biography, education, occupation, addresses, documents, media, and locations.
Privacy flags can hide birth dates, phone, email, address, documents, or profile details.
Person visibility supports Public, FamilyOnly, Restricted, and Private values.
[NEW] First name and primary family are required. Gender may be Unknown.
[NEW] Birth and death dates cannot be in the future. Death cannot precede birth. A lifespan over 120 years produces a warning.
[NEW] Dates carry a precision: Exact, MonthYear, YearOnly, Approximate or Unknown. Date checks run only as far as the precision allows.
[NEW] IsDeceased records a death whose date is unknown. A death date sets it to true. A person not marked deceased is treated as living for privacy.
[NEW] Each person has exactly one primary membership, matching Persons.FamilyId.
[NEW] A matching name and birth date in the same family produces a duplicate warning before saving.
[NEW] Deleting a person hides their relationships, marriages and derived events. Restore brings them back. Both actions are audited.
[NEW] `GET /Persons/lifecycle-check` reports possible duplicates and lifespan warnings before create/update; confirm possible duplicates explicitly when saving. Restore with `POST /Persons/{id}/restore`.
Visibility Rules [NEW]
Visibility	Who can see the profile
Public	Guest and above
FamilyOnly	Viewer, Contributor, Editor, FamilyAdmin, FamilyOwner
Restricted	Editor, FamilyAdmin, FamilyOwner
Private	FamilyAdmin, FamilyOwner, and the user linked to that person
A hidden person appears in the tree as "Private person" with no personal data, so the structure stays intact.
Visibility and privacy flags apply everywhere: API, tree, search, dashboard, map, reports, exports and notifications.
Hidden fields are removed on the server, not just hidden in the frontend.
For a person in several families, access comes from the user's highest level among those families. Documents and media follow the family that owns them.
Relationships
Relationships require two different people.
Duplicate relationships are prevented.
A relationship may include type, start date, end date, and notes.
Self-relationships are rejected.
Duplicate and reverse-duplicate relationship entries are filtered for relationship queries.
Storage Rule [FIX]

Store only the basic links. Calculate every other relationship from them.

Category	Subtype	Direction
ParentChild	Biological, Adoptive, Step, Foster	PersonId = parent, RelatedPersonId = child
Sibling	Full, Half, Unknown	Symmetric; lower ID stored first
Legacy	Unclassified historical labels	Not traversed or written by current commands; retained for review
User enters	Stored as
A is the father or mother of B	ParentChild (A → B)
A is the son or daughter of B	ParentChild (B → A)
A is the husband or wife of B	A marriage record
A is the brother or sister of B	Record the shared parents; if unknown, Sibling (A, B)
Grandparent, uncle, cousin, in-law and others	Not stored; add the missing basic links
Labels such as Father, Daughter or GrandMotherInLaw are derived from the path and the person's gender. Unknown gender shows Parent, Child, Spouse or Sibling.
Never swap the direction of a ParentChild record during normalization.
Validation [NEW]
Check	Result
Either person is missing or deleted	Block
User lacks edit access to either person	Block
Same pair, category and subtype already active	Block
Proposed child is already an ancestor of the parent	Block (cycle)
More than two biological parents	Block
Child born on or before the parent's birth date	Block
Child born after the biological mother's death	Block
Child born more than 10 months after the biological father's death	Warn
Parent younger than 13, mother older than 55, or father older than 80 at the birth	Warn
Pair is both biological/adoptive parent-child and sibling or spouse	Block
End date before start date	Block

Warnings require explicit confirmation, which is audited.

Confirmation Workflow [NEW]
There is no persisted pending/confirmed/rejected workflow. Family-level authorization controls who can create relationships.
New writes store only canonical ParentChild or Sibling category/subtype records. Spouse links come from Marriages.
Generation Logic
Ancestor generation traverses parent relationships upward.
Descendant generation traverses parent-to-child relationships downward.
Generation depth is capped to protect large graphs.
The family network combines generation-based ancestor and descendant information.
The person-tree graph supports Ancestors, Descendants, and Both directions.
[NEW] The selected person is generation 0. Default depth is 5; maximum is 10.
[NEW] Track visited people to stop cycles. A person reached by two paths appears once, at the shortest distance, with all links.
[NEW] Biological and adoptive links are followed by default. Step and foster links can be switched on.
Derived Relationships [FIX]
Relationship	Calculation
Full sibling	Shares two biological or adoptive parents
Half sibling	Shares exactly one biological or adoptive parent
Step sibling	Child of a parent's spouse, with no shared parent
Grandparent / grandchild	Parent of parent / child of child
Uncle or aunt	Sibling of a parent (from shared grandparents or a stored sibling link)
Nephew or niece	Child of a sibling
First cousin	Child of an uncle or aunt, excluding self and own siblings
Current / former spouse	Active / ended marriage
In-law	Spouse's parent or sibling, sibling's spouse, or child's spouse

Every result excludes the selected person and removes duplicates. Cousins no longer depend on sibling links being entered by hand.

Marriages
[FIX] Both participants must exist. A participant whose primary family differs from the selected family receives a Marriage membership in the same transaction; an old membership is restored rather than duplicated.
Marriage participants must be different people.
Marriage date must not precede either participant's birth date.
Only one active marriage is allowed for a participant pair.
[FIX] Marriage type records the ceremony: CommonLaw, Religious, Civil, Other or Unknown. First and second marriage are calculated from date order.
End reasons include Divorce, Widowed, Annulment, and Separation.
[NEW] An active marriage has no end date and no end reason. An end date requires a reason; the date may be unknown when only the reason is known.
[NEW] Marriage date cannot be in the future or after either participant's death. End date cannot precede the marriage date or follow the first death.
[NEW] Periods for the same pair cannot overlap.
[NEW] By default a person can have only one active marriage. A family setting may allow more.
[NEW] Marriage between ancestor and descendant, or between full or half siblings, is blocked. Cousin marriage is allowed.
[NEW] A participant under 18 on the marriage date produces a warning that must be confirmed (historical records).
[NEW] Recording a death ends that person's active marriages as Widowed on the death date. Correcting the death reverses only those automatic changes.
[NEW] A marriage automatically supplies the spouse link and the marriage or divorce event. Users do not enter them again.
Family Events and Timeline
Events have family, optional person, optional location, event type, date, title, and description.
Event person and location must belong to the event family context.
Events can be queried by family, person, timeline, or event type.
Birth, marriage, divorce, death, graduation, migration, employment, military service, anniversary, reunion, and custom event types are supported.
[NEW] Birth, death, marriage and divorce events are generated from person and marriage records, are read-only and are never duplicated.
[NEW] A manual personal event cannot precede the person's birth. After death, only Anniversary and Other are allowed.
[NEW] Future dates are allowed only for FamilyReunion, Anniversary and Other.
[NEW] Timeline results are ordered by date, then creation time, and respect person visibility.
Locations and Map
Locations support address components, coordinates, dates, and location type.
Migration map data is derived from family locations.
A location may be associated with a person and/or used by family events.
[FIX] Every location has a FamilyId, so family ownership can be checked.
[FIX] Locations.PersonId is the person-location association; residence dates remain on Locations.
[NEW] Latitude is -90 to 90 and longitude -180 to 180; provide both or neither. End date cannot precede start date.
[NEW] Migration paths are ordered by residence start date. Undated entries are not connected.
[NEW] Viewers and Guests see living persons' locations at city level only. Hidden addresses never appear on the map.
Documents
Documents support version grouping, version numbers, access levels, descriptions, content type, size, and current-version state.
Supported access levels are FamilyOnly, EditorsOnly, and Private.
Uploaded files are stored through IBlobStorageService.
Document preview and download require access validation.
[FIX] Deleting a document requires FamilyAdmin or FamilyOwner of that family, or a platform Admin.
[NEW] Access: FamilyOnly = Viewer and above; EditorsOnly = Editor and above; Private = uploader, FamilyAdmin, FamilyOwner and the linked user. Guests have no document access. Person privacy flags can restrict further.
[NEW] Allowed by default: PDF, JPG, PNG, DOCX; maximum 25 MB. Verify file content, not only the extension. Scan for malware.
[NEW] The server generates storage names. Download links are short-lived.
[NEW] A new upload creates a new version in one transaction. Numbers are never reused. Exactly one version is current. Deleting it promotes the latest remaining version.
[NEW] An optional expiry date drives document-expiry notifications.
[NEW] Deleted files are retained for 30 days, then purged.
Media
Media supports family/person association, media type, file metadata, thumbnail path, view count, and uploader.
Media types include profile, family, wedding, childhood, video, audio, document scan, certificate, and other.
[NEW] Media uses the same access levels as documents, plus Public for Guest viewing.
[NEW] Proposed limits: image 10 MB, audio 50 MB, video 500 MB. Accept only listed content types.
[NEW] A linked person must belong to the media's family. A person has at most one active profile photo.
[NEW] Contributors may edit or delete only their own uploads.
Sharing
Families can be shared by user ID.
Access levels include FamilyOwner, FamilyAdmin, Editor, Contributor, Viewer, and Guest.
Sharing supports expiry dates and notes.
Duplicate family/user shares are unique.
[NEW] Only FamilyOwner and FamilyAdmin can share. A FamilyAdmin can grant only Editor or lower and cannot change an owner or another admin.
[NEW] Users cannot change their own access. FamilyOwner is assigned only by ownership transfer.
[NEW] Sharing again updates the existing record, restoring it if it was revoked.
[NEW] Expiry must be in the future (stored in UTC). Expired or revoked access stops immediately, including cached responses and SignalR messages.
[NEW] Invitations by email are single-use, expire after 7 days and can be accepted only by that verified email.
Notifications
Notifications contain user, type, title, message, related entity, read state, and date.
Notification types cover birthdays, anniversaries, events, members, updates, sharing, invitations, relationships, and document expiry.
Users can list, list unread, mark read, and delete notifications.
SignalR provides real-time notification delivery.
[FIX] Send only to users with active access to the family who may see the related person and field. Never broadcast to all users.
[NEW] Users can read, update and delete only their own notifications.
[NEW] One notification per user, type, related entity and occurrence date, even if a job reruns.
[NEW] Dates are evaluated in the family's configured time zone. A 29 February date is observed on 28 February in non-leap years.
[NEW] Users can switch notification types off.
Audit Logging
Audit records capture action, entity, entity ID, old/new values, user, IP address, user agent, and change date.
Actions include Create, Update, Delete, Restore, Export, and Import.
Audit data can be queried by user or entity.
[NEW] Record logins, failed logins, access changes, ownership transfers and confirmed warnings.
[NEW] Never log passwords, hashes or tokens. Audit records cannot be edited.
[NEW] Platform Admin sees all records; FamilyOwner and FamilyAdmin see only their family's.
Dashboard, Search and Reports [NEW]
Include only records the user is allowed to see; exclude deleted records.
Ages and upcoming dates use the family time zone. A 29 February date is observed on 28 February in non-leap years.
Search needs at least 2 characters and returns 20 results per page (maximum 100).
Search covers alternate names, including Tamil and Hindi text (store as Unicode nvarchar).
Administration
Administrators can list users and roles.
Administrators can activate/deactivate users.
Administrators can assign/remove role assignments.
Administrators can list/create relationship types.
Event types and permissions are available to the administration UI.
Local UI settings are stored in browser local storage.
[NEW] An administrator cannot deactivate themselves, and the last active Admin cannot be removed or deactivated.
[CODE] The first Admin can be provisioned after migrations using temporary `BootstrapAdmin__*` deployment secrets; no administrator password is included in the seed SQL.
[FIX] Built-in relationship and event types cannot be edited or deleted. A custom relationship type is a label mapped to a basic category. A type in use can be deactivated but not deleted.
4. Database Table Structure

Common columns on domain entities:

Column	Purpose
Id	GUID primary key
CreatedDate	Record creation timestamp
UpdatedDate	Last modification timestamp
CreatedBy	Creator identity
ModifiedBy	Modifier identity
IsDeleted	Soft-delete marker
RowVersion	Concurrency token
Core Tables
Table	Key fields	Relationships
Families	FamilyId/Id, FamilyName, FamilyCode, Description, Origin, Country, Region, IsPrivate, OwnerId	One-to-many with persons, marriages, media, sharing
Persons	FamilyId, BirthFamilyId, OriginalFamilyId, names, gender, birth/death, privacy fields	Belongs to family; has addresses, documents, locations, media, names, memberships
Relationships	PersonId, RelatedPersonId, RelationshipType, StartDate, EndDate, Notes	Legacy; see source-of-truth rules
Addresses	PersonId, AddressLine1/2, City, State, Country, PostalCode	Many addresses per person
Documents	PersonId, name/type, file path, content type, size, version group, version number, access level	Many versions per document group
Users	Email, password hash, first/last name, IsActive	Many-to-many roles through UserRoles
Roles	Name, Description	Many-to-many users through UserRoles
UserRoles	UserId, RoleId	Unique pair
Core Module Tables
Table	Key fields	Relationships
Marriages	FamilyId, Person1Id, Person2Id, dates, place, type, end reason, notes	Family and two persons
Locations	FamilyId, PersonId, location and address fields, coordinates, residence dates, location type	Family and optional person association
FamilyEvents	FamilyId, PersonId, LocationId, EventType, date, title, description	Family, optional person/location
Media	FamilyId, PersonId, file metadata, thumbnail, size, uploaded by, view count	Family and optional person
Notifications	UserId, type, title, message, entity references, read state, date	One user
AuditLogs	UserId, action, entity name/id, old/new values, IP, user agent, date	Optional user
FamilySharings	FamilyId, SharedWithUserId, access level, expiry, notes	Family and user
Normalized/Specialized Tables
Table	Purpose
PersonNames	Multiple/alternate person names and name type
PersonFamilyMemberships	Person/family membership type, date range, primary flag
RelationshipTypes	Relationship type catalog used with the authoritative Relationships table
PersonRelationships	Retired parallel table; do not write or read from it
EventTypes	Normalized event type definitions
PersonLocations	Retired parallel table; use Locations.PersonId
FamilyUsers	Retired parallel table; use FamilySharings
Permissions	Permission catalog
Source of Truth [FIX]

Overlapping tables must not be written independently. Migrate the data, move all reads and writes, then retire the legacy source.

Data	Use	Retire
Relationships	Relationships	PersonRelationships
Person locations	Locations.PersonId and residence dates on Locations	PersonLocations
Family access	FamilySharings	FamilyUsers

Families.OwnerId must always match the owner's access record.

Schema Additions [NEW]
Table	Add
Users	EmailConfirmed, FailedLoginCount, LockoutEnd, SecurityStamp, TimeZone
Families	TimeZoneId, AllowMultipleActiveMarriages, DeletionBatchId
Persons	IsDeceased, BirthDatePrecision, DeathDatePrecision, LinkedUserId
Relationships	Category, Subtype (normalized basic links)
Documents	ExpiryDate
Marriages	EndedAutomatically (marks a widowhood set by recording a death)
Media	AccessLevel
Locations	FamilyId
FamilyEvents	SourceType, SourceId
Notifications	OccurrenceDate
AuditLogs	FamilyId
RefreshTokens (new)	UserId, SessionId, token hash, expiry, revoked date
UserTokens (new)	UserId, purpose, token hash, expiry, used date
FamilyInvitations (new)	FamilyId, email, access level, token hash, status, expiry
NotificationPreferences (new)	UserId, notification type, enabled
ImportJobs (new)	FamilyId, file hash, status, error report, requested by

Family-scoped tables that take part in family deletion also need DeletionBatchId.

Important Constraints and Indexes
Unique family code.
Unique normalized user email.
Unique role name.
Unique user-role pair.
Unique family-user share pair.
[FIX] Filtered unique relationship on (PersonId, RelatedPersonId, Category, Subtype) for active normalized ParentChild and Sibling rows.
Relationship normalization rejects person A equal to person B.
Document versions are unique per document group and version number.
Soft-delete query filters are applied to core entities.
Indexes support family/person lookup, relationship lookup, family events, notifications, media, audit history, and location lookup.
[NEW] One current version per document group (filtered unique index).
[NEW] Unique notification on (UserId, type, related entity, occurrence date), including soft-deleted rows.
[NEW] Check constraints for date order and coordinate ranges.
[NEW] Unique indexes ignore soft-deleted rows only where reuse is intended. Family code, email, document version numbers and notification keys are never reused.
5. Enums and Value Catalog
Enum	Values
Gender	Male, Female, Other, Unknown [NEW]
RelationshipType	Father through GrandMotherInLaw and step, adoptive, foster, biological, and in-law relationships ([FIX] display labels only)
RelationshipCategory [FIX]	Legacy, ParentChild, Sibling (spouses are read from Marriages)
DatePrecision [NEW]	Exact, MonthYear, YearOnly, Approximate, Unknown
EventType	Birth, Marriage, Divorce, Death, Graduation, Migration, Employment, MilitaryService, Anniversary, FamilyReunion, Other
MarriageType [FIX]	CommonLaw, Religious, Civil, Other, Unknown
MarriageEndReason	Divorce, Widowed, Annulment, Separation
MediaType	ProfilePhoto, FamilyPhoto, WeddingPhoto, ChildhoodPhoto, Video, Audio, DocumentScan, Certificate, Other
NotificationType	Birthday, Anniversary, FamilyEventReminder, NewMember, FamilyUpdate, SharedWithYou, Other, RelationshipUpdate, DocumentExpiry, FamilyInvitation
DocumentAccessLevel	FamilyOnly, EditorsOnly, Private
MediaAccessLevel [NEW]	Public, FamilyOnly, EditorsOnly, Private
PersonVisibility	Public, FamilyOnly, Restricted, Private
MembershipType	Birth, Lineage, Marriage, Adoption, StepFamily, Household, Other
NameType	BirthName, MaidenName, MarriedName, PreviousName, PreferredName, Alias
AuditAction	Create, Update, Delete, Restore, Export, Import, Login, LoginFailed, AccessChange [NEW]
FamilyAccessLevel	FamilyOwner, FamilyAdmin, Editor, Contributor, Viewer, Guest

[NEW] Give every enum member an explicit number and never renumber stored values. Add new values at the end. When migrating, convert old FirstMarriage and SecondMarriage rows to Unknown before removing those values.

6. Authorization Model
Role	Intended access
FamilyOwner	Full family ownership and management
FamilyAdmin	Family administration and member/relationship management
Editor	Edit family, persons, relationships, media, documents, and tree
Contributor	Create persons, relationships, media, documents, and family content
Viewer	Read family/person/tree/document/media content
Guest	Limited read access
Admin	Administrative alias/full access
FamilyManager	Administrative alias for family management
Evaluation Rules [FIX]
Platform roles are Admin and User. FamilyOwner to Guest are per-family access levels.
FamilyManager is a legacy alias of FamilyAdmin for one family, never a platform-wide role.
Allow a request only if the user is a platform Admin, or has active access to the record's family with the required permission and passes the record's visibility rule.
Find the family from the stored record, not from an ID supplied by the client.
No access returns 404, so records are not revealed. Access without the permission returns 403.
Permission Matrix [NEW]

O = FamilyOwner, A = FamilyAdmin, E = Editor, C = Contributor, V = Viewer, G = Guest. "Own" = records the user created. "Limited" = Public items only.

Permission	O	A	E	C	V	G
Family.View	Yes	Yes	Yes	Yes	Yes	Limited
Family.Update	Yes	Yes	Yes	No	No	No
Family.Delete [NEW]	Yes	No	No	No	No	No
Member.Invite	Yes	Yes	No	No	No	No
Member.Remove	Yes	Yes	No	No	No	No
Person.View	Yes	Yes	Yes	Yes	Yes	Limited
Person.Create	Yes	Yes	Yes	Yes	No	No
Person.Update	Yes	Yes	Yes	Own	No	No
Person.Delete	Yes	Yes	No	No	No	No
Relationship.View [NEW]	Yes	Yes	Yes	Yes	Yes	Limited
Relationship.Create	Yes	Yes	Yes	Yes	No	No
Relationship.Update	Yes	Yes	Yes	Own	No	No
Relationship.Delete	Yes	Yes	Yes	Own	No	No
Media.View	Yes	Yes	Yes	Yes	Yes	Limited
Media.Upload	Yes	Yes	Yes	Yes	No	No
Media.Delete	Yes	Yes	Yes	Own	No	No
Document.View	Yes	Yes	Yes	Yes	Yes	No
Document.Upload	Yes	Yes	Yes	Yes	No	No
Document.Delete [NEW]	Yes	Yes	No	No	No	No
FamilyTree.View	Yes	Yes	Yes	Yes	Yes	Limited
FamilyTree.Edit	Yes	Yes	Yes	No	No	No
Marriage.Manage [NEW]	Yes	Yes	Yes	No	No	No
Event.Manage [NEW]	Yes	Yes	Yes	Own	No	No
Location.Manage [NEW]	Yes	Yes	Yes	Own	No	No
Data.Import [NEW]	Yes	Yes	No	No	No	No
Data.Export [NEW]	Yes	Yes	No	No	No	No
Audit.View [NEW]	Yes	Yes	No	No	No	No

Viewing is always further limited by visibility and document/media access levels.

7. API Surface
Controller	Main endpoints
AuthController	Register, login
FamiliesController	Create, get, list, search, update, delete families
PersonsController	Person CRUD/search plus ancestors, descendants, generations, network, siblings, spouse, cousins
RelationshipsController	Relationship CRUD/types plus person, family tree, ancestors, descendants, hierarchy
AddressesController	Address CRUD by person
DocumentsController	Upload, preview, download, versions, CRUD, person filtering
FamilyEventsController	Event CRUD, family/person filtering, timeline, event type
MarriagesController	Marriage CRUD and family/person/spouse queries
LocationsController	Location CRUD, person/type queries, migration map
MediaController	Media CRUD/upload and family/person/type queries
NotificationsController	List, unread, mark read, delete
FamilySharingController	Share/list/update/remove/check access
ImportExportController	Excel template, family export/import by format
DashboardController	Dashboard metrics
SearchController	Global family search
AuditLogsController	User/entity audit queries
AdministrationController	Users, roles, role assignment, relationship types, event types, permissions

All API routes use API version v1.0, for example:

/api/v1.0/Persons

Required Endpoints [NEW]
Controller	Add
AuthController	Refresh, logout, verify email, forgot/reset password, change password
FamiliesController	Restore, transfer ownership
PersonsController	Restore, duplicate check
RelationshipsController	Confirm, reject
FamilySharingController	Invite, accept, decline, cancel invitation
NotificationsController	Get/update preferences
ImportExportController	Import preview, job status, error report
Response Rules [NEW]
Status	Use
400	Validation failure, with field errors
401	Missing or invalid sign-in
403	Signed in, but permission is missing
404	Not found, or no access to the family
409	Duplicate or concurrency conflict
422	Warning that needs confirmation
429	Rate limit exceeded

Errors use Problem Details format. Lists return 20 items per page (maximum 100).

8. CQRS and Service Logic
Commands use MediatR for creates, updates, deletes, registration, login, sharing, notifications, and uploads.
Queries use MediatR for lists, detail lookups, tree construction, search, generation, dashboard, and audit data.
Validation behavior runs FluentValidation before command handlers.
Unit of Work exposes repositories and save operations.
AutoMapper converts entities to DTOs.
Current-user service supplies request identity for auditing and authorization context.
Cache output policies cache family/person/document/tree responses.
Redis provides distributed family cache support.
Soft deletion is enforced with EF Core query filters.
Concurrency is supported through row version fields.
[NEW] A shared authorization behaviour checks family access for every command and query.
[NEW] Related changes (death and widowhood, marriage and membership, document versions, ownership transfer, import) run in one transaction.
[FIX] Cache keys vary by user or effective access. A response for one user is never served to another with different access.
[FIX] Clear affected family, person and tree caches after every successful change, including access changes.
[NEW] Updates send RowVersion; a mismatch returns 409 and the user reloads before saving.
[NEW] Query filters do not check permissions. Any query that ignores filters (restore, audit) needs its own authorization.
9. Scheduled and Background Jobs

Hangfire is configured with SQL Server storage and registers recurring jobs at application startup.

Job	Schedule	Current behavior	Required behavior
generate-thumbnails	Hourly	Counts media items and writes completion logging	[FIX] Queue on upload; hourly retry for missing thumbnails
birthday-notifications	Hourly	Uses each family's time zone, sends only to active users with access, persists an occurrence key so retries do not duplicate a user's birthday reminder	Run hourly; once per local date; match month and day; living persons only; permitted recipients only
anniversary-notifications	Daily	Finds marriages occurring today and sends anniversary notifications	[FIX] Same timing; match month and day; active marriages with both spouses living
rebuild-family-tree-cache	Hourly	Logs cache rebuild request; invalidation is delegated to API cache policy	[FIX] Remove once caches are cleared on change
rebuild-search-index	Not scheduled	Search runs against the database	Disable until a provider exists; search the database meanwhile
event-reminders [NEW]	Hourly	Not present	Remind 7 days and 1 day before an event
document-expiry [NEW]	Hourly	Not present	Remind 30 days and 7 days before expiry
cleanup [NEW]	Daily	Not present	Purge expired tokens, invitations and files past retention

[NEW] Jobs must be safe to rerun, retry with a limit, log failures and use only data the recipient may see.

Additional callable background operations:

Operation	Status
GEDCOM import processing	Validates file and family; import parsing is not fully implemented
Family report generation	Counts family members and logs report request
Family PDF generation	Placeholder; PDF provider is not configured
Thumbnails	Placeholder; actual thumbnail generation is not fully implemented
10. Infrastructure and Cross-Cutting Features
Global exception middleware.
Request/response logging middleware.
Hangfire dashboard /hangfire.
Health endpoint /health.
Swagger UI at the application root in development.
[FIX] API rate limiting: 120 requests per minute per fixed window, counted per user (per IP when anonymous). Sign-in and reset endpoints: 10 per minute per IP.
CORS allowlist for configured React origins.
JWT validation checks issuer, audience, signing key, and lifetime.
Redis distributed cache; Redis failures are tolerated in cache consumers.
OpenTelemetry tracing and metrics with OTLP export.
Serilog console and rolling file logging.
[PARTIAL] The API currently applies migrations at startup and now aborts startup if one fails. Production should run migrations as a dedicated deployment step before serving traffic.
[NEW] `CompletePersonFamilyLifecycle` adds deletion batches, date precision and deceased state, and enforces owner/primary-membership data. For legacy families, set `Families.CreatedBy` to the owning user's email before deployment if it cannot be matched automatically; the migration stops rather than creating ownerless families.
[NEW] `FamilyTimeZoneAndBirthdayOccurrences` adds each family's time zone and the unique local-date key used to prevent duplicate birthday notifications.
[NEW] `SeedPlatformUserRole` seeds the standard platform User role required by registration.
[FIX] `NormalizeRelationshipsAndSecurity` backfills canonical parent-child/sibling direction, converts same-primary-family spouse links to Marriage rows, adds refresh-token/security-stamp storage, and assigns existing locations from their person or a unique family-event reference. The migration stops if a location has no unambiguous family or conflicts with a referencing event; resolve those records before deployment. Unclassified legacy kinship labels remain as Legacy rows for review.
Blob storage supports Azure or development connection configuration.
SignalR notification hub at /hubs/notifications.
[NEW] /hangfire is limited to platform Admins. Public health output shows no internal details.
[NEW] Logs exclude passwords, tokens and personal data in request or response bodies.
[NEW] The SignalR hub requires authentication and sends only to the intended user.
[NEW] Keep secrets outside source control; require HTTPS; back up the database and files and test restoring them.
11. Frontend State and Integration
[FIX] Redux Toolkit holds the access token (in memory), email, and user ID. The refresh token stays in the secure cookie.
Axios attaches bearer tokens through a request interceptor.
[FIX] On 401, try one refresh. If it fails, clear authentication state and redirect to login. A 403 shows "no permission" and keeps the user signed in.
[FIX] API base URL comes from environment configuration; https://localhost:56082/api/v1.0 is for development only.
Frontend routes are centralized in App.tsx.
English, Tamil, and Hindi navigation labels are supported.
Language and compact-navigation preferences use browser local storage.
Administration tabs share one API-backed management page.
Family management lets an owner/admin set the family time zone used by date-based notifications.
React Flow and Dagre generate the visual family tree layout.
React Leaflet displays map locations.
[NEW] Hide actions the user cannot perform; the server still enforces every rule.
[NEW] Show field errors, warning confirmations and concurrency conflicts clearly.
[NEW] Refresh affected lists and the tree after changes.
[NEW] Translate validation messages as well as navigation labels.
12. Data Import and Export
Excel template download and family Excel import/export are represented.
Import/export controller supports GEDCOM, JSON, CSV, and Excel-oriented formats.
Seed and migration SQL scripts exist for schema, normalization, RBAC, and search indexes.
Import/export completeness should be confirmed against provider implementation before production use.
Import Rules [NEW]
Check permission, file type and size (default 20 MB).
Parse into a preview that lists new records, possible duplicates and errors. Save nothing yet.
Apply the same person, relationship and marriage rules as manual entry.
Import the confirmed data in one transaction; any failure rolls back everything.
Report results and write an audit record. Re-uploading the same file must not create duplicates.

GEDCOM mapping: INDI → person; FAM HUSB/WIFE → spouses, with a marriage when MARR is present; FAM CHIL → parent-child links; BIRT, DEAT, DIV → dates and events. Preserve partial dates and report unsupported tags.

Export Rules [NEW]
Apply visibility and privacy flags.
Neutralize spreadsheet formulas in CSV and Excel values.
Use UTF-8 so Tamil and Hindi text is preserved.
Audit every export.
13. Deployment

The repository includes Docker and Docker Compose configuration.

Component	Purpose
API Dockerfile	Builds/runs the ASP.NET Core API
Frontend Dockerfile	Builds/runs the React application
Docker Compose	Coordinates application services
Azure pipeline	Builds and publishes CI/CD assets
SQL Server	Primary relational database
Redis	Distributed cache
Azure Blob Storage	Document/media storage
Hangfire SQL Server storage	Job scheduling and execution
14. Testing and Verification

Current automated coverage includes:

Ancestor generation tests.
Descendant generation tests.
Authentication handler tests.
Command and validator tests.
Controller tests.
Document command handler tests.
Relationship graph edge cases.
Relationship query tests.
Query handler coverage tests.
Command handler coverage tests.
Remaining system-fix tests for relationship normalization, marriage memberships, locations, refresh-token rotation, and anniversary reminders.

Recommended verification matrix:

Area	Required checks
Authentication	Registration, login, inactive user, invalid password, token roles, lockout, refresh reuse, revocation, reset expiry
Families	CRUD, soft delete, family code uniqueness, owner access, ownership transfer, restore
Persons	CRUD, birth family/original family, privacy, alternate names, partial dates, each visibility level
Relationships	Duplicate, self, reverse duplicate, active date range, direction, cycles, parent limits
Derived relationships [NEW]	Full, half and step siblings; uncles and aunts; cousins without stored sibling links; in-laws
Marriages	Participant family, birth date, active marriage, end state, death handling, close relatives
Documents	Upload, version, access level, preview/download, delete, file validation, concurrent versions
Sharing	Duplicate share, expiry, access levels, escalation attempts, invitations
Notifications	Create, unread filter, mark read, delete, recipients, once-per-local-date birthday delivery, time zone, 29 February
Generations	Ancestor/descendant depth, cycles, missing persons
Administration	Role assignment/removal, active state, relationship type uniqueness, last Admin
API	Authentication, authorization, pagination, cache, rate limiting, cross-family access
Import/export [NEW]	Rollback, duplicates, Unicode, privacy filtering

[NEW] EF Core InMemory does not enforce SQL Server constraints, filtered indexes or real transactions. Add integration tests against SQL Server for those rules.

15. Known Implementation Boundaries
Background thumbnail generation is currently counting media rather than generating thumbnails.
GEDCOM processing validates input but does not fully parse/import content.
PDF/report generation is not fully implemented.
Search-index rebuilding is currently a placeholder.
Redis and blob storage require infrastructure availability for production behavior.
Event relationship-type administration is catalog-backed rather than custom CRUD-backed.
The frontend bundle may require code splitting for large production deployments.
Package license and vulnerability warnings should be resolved before production release.

Bug-fix verification snapshot (30 November 2026)
Requirement	Status	Current source result
.NET 10 LTS upgrade	Implemented	Backend projects target net10.0; Docker and CI use the .NET 10 SDK/runtime.
Registration assigns platform User	Implemented	Registration assigns User and fails/logs if missing; migration SeedPlatformUserRole must be applied.
Basic relationship storage and direction	Implemented	New writes normalize parent/child direction and sibling ordering; same-family spouse rows migrate to Marriages. Unclassified legacy labels remain isolated as Legacy.
Cousin derivation	Implemented	Parents' siblings can be derived through shared grandparents; covered by query tests.
Marriage participant family association	Implemented	Marriage creation adds or restores a Marriage membership for participants whose primary family differs from the selected family.
Marriage ceremony type	Implemented	MarriageType contains ceremony values only; legacy FirstMarriage and SecondMarriage values migrate to Unknown.
Location family ownership	Implemented	Locations carry FamilyId, location authorization is family-scoped, and event locations must belong to the same family.
Person-location source	Implemented	Locations.PersonId is the person association; FamilyId is the authorization and query boundary.
Document delete authorization	Implemented	Filtered document endpoints require FamilyAdmin or above for delete; platform Admin bypasses the family filter.
Notification recipients	Implemented	Birthday and anniversary notifications use family access, active share expiry, and person visibility.
Built-in/custom relationship and event types	Partial	Built-in types have no update/delete endpoint, but custom relationship labels are not mapped to basic categories or deactivated.
Authoritative table selection	Implemented	Relationships, Marriages, Locations.PersonId, FamilySharings, and PersonFamilyMemberships are the active sources; no parallel relationship or location table is read.
Unique relationship constraint	Implemented	Canonical relationship writes use a filtered unique index; duplicate legacy links are soft-deleted during migration.
RelationshipType as display labels	Implemented	RelationshipType remains as a compatibility/display label; canonical category/subtype and direction drive persistence and traversal.
Per-family authorization	Partial	FamilyAccessFilter returns 404 for no family access and 403 for insufficient level on filtered controllers; not every non-controller/background path has shared authorization behavior.
Cache isolation	Partial	Family-tree cache keys include user scope; equivalent user variation is not implemented for all cached responses.
Cache invalidation	Partial	Many commands invalidate family caches, but invalidation is not consistently applied to every mutation.
Thumbnail generation	Open	The recurring job counts media; it does not generate or queue thumbnails.
Birthday reminders	Implemented	Hourly processing uses Family.TimeZoneId, filters living/visible recipients, handles 29 February on 28 February in non-leap years, and persists a unique local-date occurrence.
Anniversary reminders	Implemented	The job uses family-local dates, handles leap-day anniversaries, checks active shares and visibility, requires both spouses to be living, and deduplicates per local date.
Person and family lifecycle rules	Implemented	Primary memberships, lifecycle checks, date precision/deceased state, ownership transfer, family-delete reassignment safeguards, and batched person/family delete and restore behavior are covered by source and focused tests.
Refresh-token rotation and logout	Implemented	Refresh tokens are stored hashed, rotate on use, revoke the session on reuse, and are delivered through an HttpOnly, Secure cookie; logout revokes the token.
Account verification, lockout, and recovery	Open	Email verification, failed-login lockout, and password reset/change flows are not implemented in the current source.
Password-change session revocation	Open	Administrative role changes and deactivation revoke sessions and update the security stamp; no password-change/reset flow exists to revoke sessions.
Notification preference controls	Open	Per-type notification preferences are specified but no preference implementation was found.
Family-tree cache rebuild job	Open	The hourly job remains a logging placeholder.
Search-index rebuild job	Implemented	The placeholder recurring job is no longer scheduled; search remains database-backed.
Rate limiting	Implemented	Global limiter partitions by authenticated user or anonymous IP; login and password-reset routes use a 10-per-minute IP limit.
Migration deployment	Partial	Startup now stops on migration failure, but migrations are still invoked by the API rather than a dedicated deployment step.
Access-token storage	Implemented	The frontend holds access tokens in memory; refresh tokens stay in an HttpOnly, Secure cookie.
401 refresh flow	Implemented	A 401 triggers one shared refresh attempt and one retry; failure clears authentication and redirects to login.
API base URL configuration	Implemented	The frontend reads VITE_API_BASE_URL and retains the localhost URL only as a development fallback.

Statuses are based on source inspection; database migrations have been generated but not applied to SQL Server. The relationship/location/security migration deliberately aborts when legacy location ownership cannot be inferred safely. Open and partial items remain implementation work, not confirmed fixes.
16. Decisions to Confirm [NEW]
No.	Proposed default	Alternative
1	Non-private families are visible to signed-in users as Guest	Require an explicit share for everyone
2	One active marriage per person, with a family setting to allow more	Always one, or no limit
3	Marriage under 18 warns	Block
4	Contributor relationships need approval	Save as confirmed
5	Export is limited to owner and admin	Allow Editors
6	Keep the tables currently used by EF Core: Relationships, Locations.PersonId, FamilySharings	Use the normalized alternatives only after a separately reviewed migration
7	Deleted files are kept 30 days	A different retention period
17. Implementation Order [NEW]
Priority	Work
1. Security and privacy	Per-family authorization, visibility filtering, notification recipients, cache separation, admin dashboard protection
2. Data correctness	Source-of-truth migration, relationship direction and validation, marriage rules (back up first)
3. Core behaviour	Derived relationships, generation logic, cache clearing, jobs
4. Account and sharing	Refresh tokens, recovery, invitations, ownership transfer
5. Platform	Upgrade to .NET 10 LTS (do early if the system is already in production)
6. Unfinished features	Thumbnails, GEDCOM, PDF reports, search index