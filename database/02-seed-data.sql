USE FamilyTreeDB;
GO

DECLARE @AdminRoleId UNIQUEIDENTIFIER = NEWID();
DECLARE @UserRoleId UNIQUEIDENTIFIER = NEWID();
DECLARE @FamilyManagerRoleId UNIQUEIDENTIFIER = NEWID();
DECLARE @ViewerRoleId UNIQUEIDENTIFIER = NEWID();
DECLARE @FamilyId UNIQUEIDENTIFIER = NEWID();
DECLARE @FatherId UNIQUEIDENTIFIER = NEWID();
DECLARE @MotherId UNIQUEIDENTIFIER = NEWID();
DECLARE @ChildId UNIQUEIDENTIFIER = NEWID();

INSERT INTO Roles (RoleId, Name, Description, CreatedDate, IsDeleted)
VALUES
(@AdminRoleId, 'Admin', 'System administrator', SYSUTCDATETIME(), 0),
(@UserRoleId, 'User', 'Standard platform user', SYSUTCDATETIME(), 0),
(@FamilyManagerRoleId, 'FamilyManager', 'Can manage families', SYSUTCDATETIME(), 0),
(@ViewerRoleId, 'Viewer', 'Read-only role', SYSUTCDATETIME(), 0);

INSERT INTO Families (FamilyId, FamilyName, Description, CreatedDate, IsDeleted)
VALUES (@FamilyId, 'Johnson Family', 'Sample seeded family', SYSUTCDATETIME(), 0);

INSERT INTO Persons (PersonId, FamilyId, FirstName, LastName, Gender, DateOfBirth, IsAlive, CreatedDate, IsDeleted)
VALUES
(@FatherId, @FamilyId, 'Michael', 'Johnson', 1, '1980-01-01', 1, SYSUTCDATETIME(), 0),
(@MotherId, @FamilyId, 'Sarah', 'Johnson', 2, '1982-02-10', 1, SYSUTCDATETIME(), 0),
(@ChildId, @FamilyId, 'Emma', 'Johnson', 2, '2010-07-15', 1, SYSUTCDATETIME(), 0);

INSERT INTO Relationships (RelationshipId, PersonId, RelatedPersonId, RelationshipType, CreatedDate, IsDeleted)
VALUES
(NEWID(), @ChildId, @FatherId, 1, SYSUTCDATETIME(), 0),
(NEWID(), @ChildId, @MotherId, 2, SYSUTCDATETIME(), 0),
(NEWID(), @FatherId, @MotherId, 7, SYSUTCDATETIME(), 0),
(NEWID(), @MotherId, @FatherId, 8, SYSUTCDATETIME(), 0);
GO
