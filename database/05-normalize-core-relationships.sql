USE FamilyTreeDB;
GO

/* Keep the tables currently mapped by EF Core as the authoritative sources. */
IF OBJECT_ID(N'dbo.RelationshipTypes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RelationshipTypes
    (
        RelationshipTypeId INT NOT NULL PRIMARY KEY,
        Name NVARCHAR(50) NOT NULL,
        Description NVARCHAR(200) NULL,
        IsDirectional BIT NOT NULL CONSTRAINT DF_RelationshipTypes_IsDirectional DEFAULT 1,
        CONSTRAINT UX_RelationshipTypes_Name UNIQUE (Name)
    );
END;
GO

MERGE dbo.RelationshipTypes AS target
USING (VALUES
    (1, N'Father'), (2, N'Mother'), (3, N'Son'), (4, N'Daughter'),
    (5, N'Brother'), (6, N'Sister'), (7, N'Husband'), (8, N'Wife'),
    (9, N'GrandFather'), (10, N'GrandMother'), (11, N'Uncle'), (12, N'Aunt'),
    (13, N'Cousin'), (14, N'Parent'), (15, N'Child'), (16, N'Spouse'),
    (17, N'Partner'), (18, N'HalfBrother'), (19, N'HalfSister'), (20, N'StepFather'),
    (21, N'StepMother'), (22, N'StepChild'), (23, N'AdoptiveParent'), (24, N'AdoptedChild'),
    (25, N'Guardian'), (26, N'Grandfather'), (27, N'Grandmother'), (28, N'Grandchild'),
    (29, N'Nephew'), (30, N'Niece'), (31, N'BiologicalChild'), (32, N'FosterChild'),
    (33, N'FatherInLaw'), (34, N'MotherInLaw'), (35, N'BrotherInLaw'), (36, N'SisterInLaw'),
    (37, N'SonInLaw'), (38, N'DaughterInLaw'), (39, N'GrandFatherInLaw'), (40, N'GrandMotherInLaw')
) AS source(RelationshipTypeId, Name)
ON target.RelationshipTypeId = source.RelationshipTypeId
WHEN NOT MATCHED THEN INSERT (RelationshipTypeId, Name) VALUES (source.RelationshipTypeId, source.Name);
GO

IF OBJECT_ID(N'dbo.EventTypes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EventTypes
    (
        EventTypeId INT NOT NULL PRIMARY KEY,
        Name NVARCHAR(50) NOT NULL,
        Description NVARCHAR(200) NULL,
        CONSTRAINT UX_EventTypes_Name UNIQUE (Name)
    );
END;
GO

MERGE dbo.EventTypes AS target
USING (VALUES
    (1, N'Birth'), (2, N'Marriage'), (3, N'Divorce'), (4, N'Death'),
    (5, N'Graduation'), (6, N'Migration'), (7, N'Employment'),
    (8, N'MilitaryService'), (9, N'Anniversary'), (10, N'FamilyReunion'), (11, N'Other')
) AS source(EventTypeId, Name)
ON target.EventTypeId = source.EventTypeId
WHEN NOT MATCHED THEN INSERT (EventTypeId, Name) VALUES (source.EventTypeId, source.Name);
GO

IF OBJECT_ID(N'dbo.Permissions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Permissions
    (
        PermissionId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL,
        Description NVARCHAR(250) NULL,
        CONSTRAINT UX_Permissions_Name UNIQUE (Name)
    );
END;
GO
