USE FamilyTreeDB;
GO

/* Canonical RBAC catalog. Existing Admin/FamilyManager/Viewer rows remain valid aliases. */
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = N'FamilyOwner')
    INSERT INTO dbo.Roles (Id, Name, Description, CreatedDate, IsDeleted)
    VALUES (NEWID(), N'FamilyOwner', N'Full ownership of family trees', SYSUTCDATETIME(), 0);
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = N'FamilyAdmin')
    INSERT INTO dbo.Roles (Id, Name, Description, CreatedDate, IsDeleted)
    VALUES (NEWID(), N'FamilyAdmin', N'Administrative family-tree management', SYSUTCDATETIME(), 0);
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = N'Editor')
    INSERT INTO dbo.Roles (Id, Name, Description, CreatedDate, IsDeleted)
    VALUES (NEWID(), N'Editor', N'Edit family members and relationships', SYSUTCDATETIME(), 0);
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = N'Contributor')
    INSERT INTO dbo.Roles (Id, Name, Description, CreatedDate, IsDeleted)
    VALUES (NEWID(), N'Contributor', N'Create family content', SYSUTCDATETIME(), 0);
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = N'Guest')
    INSERT INTO dbo.Roles (Id, Name, Description, CreatedDate, IsDeleted)
    VALUES (NEWID(), N'Guest', N'Limited family-tree access', SYSUTCDATETIME(), 0);
GO

IF OBJECT_ID(N'dbo.Permissions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Permissions
    (
        PermissionId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL UNIQUE,
        Description NVARCHAR(250) NULL
    );
END;
GO

MERGE dbo.Permissions AS target
USING (VALUES
    (N'Family.View'), (N'Family.Update'),
    (N'Person.View'), (N'Person.Create'), (N'Person.Update'), (N'Person.Delete'),
    (N'Relationship.Create'), (N'Relationship.Update'), (N'Relationship.Delete'),
    (N'Media.View'), (N'Media.Upload'), (N'Media.Delete'),
    (N'Document.View'), (N'Document.Upload'),
    (N'FamilyTree.View'), (N'FamilyTree.Edit'),
    (N'Member.Invite'), (N'Member.Remove')
) AS source(Name)
ON target.Name = source.Name
WHEN NOT MATCHED THEN INSERT (PermissionId, Name) VALUES (NEWID(), source.Name);
GO
