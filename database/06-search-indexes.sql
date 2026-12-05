USE FamilyTreeDB;
GO

/* SQL Server search foundation. The application query remains the default path;
   full-text indexes are ready for a provider-backed search adapter later. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Persons_Search' AND object_id = OBJECT_ID(N'dbo.Persons'))
    CREATE INDEX IX_Persons_Search ON dbo.Persons (LastName, FirstName) INCLUDE (MiddleName, Occupation, Biography, Education, FamilyId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Persons_FamilyId' AND object_id = OBJECT_ID(N'dbo.Persons'))
    CREATE INDEX IX_Persons_FamilyId ON dbo.Persons (FamilyId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Persons_LastName' AND object_id = OBJECT_ID(N'dbo.Persons'))
    CREATE INDEX IX_Persons_LastName ON dbo.Persons (LastName);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Persons_DateOfBirth' AND object_id = OBJECT_ID(N'dbo.Persons'))
    CREATE INDEX IX_Persons_DateOfBirth ON dbo.Persons (DateOfBirth);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Persons_IsLiving' AND object_id = OBJECT_ID(N'dbo.Persons'))
    CREATE INDEX IX_Persons_IsLiving ON dbo.Persons (IsAlive);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Locations_Search' AND object_id = OBJECT_ID(N'dbo.Locations'))
    CREATE INDEX IX_Locations_Search ON dbo.Locations (Country, State, City) INCLUDE (LocationName, Village, PersonId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FamilyEvents_Search' AND object_id = OBJECT_ID(N'dbo.FamilyEvents'))
    CREATE INDEX IX_FamilyEvents_Search ON dbo.FamilyEvents (EventType, EventDate, FamilyId) INCLUDE (Title, Description, PersonId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Documents_Search' AND object_id = OBJECT_ID(N'dbo.Documents'))
    CREATE INDEX IX_Documents_Search ON dbo.Documents (DocumentType, PersonId) INCLUDE (DocumentName, Description, UploadedDate);
IF OBJECT_ID(N'dbo.PersonRelationships', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PR_FromPersonId' AND object_id = OBJECT_ID(N'dbo.PersonRelationships'))
        CREATE INDEX IX_PR_FromPersonId ON dbo.PersonRelationships (PersonAId);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PR_ToPersonId' AND object_id = OBJECT_ID(N'dbo.PersonRelationships'))
        CREATE INDEX IX_PR_ToPersonId ON dbo.PersonRelationships (PersonBId);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PR_RelationshipTypeId' AND object_id = OBJECT_ID(N'dbo.PersonRelationships'))
        CREATE INDEX IX_PR_RelationshipTypeId ON dbo.PersonRelationships (RelationshipTypeId);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PR_From_To_Type' AND object_id = OBJECT_ID(N'dbo.PersonRelationships'))
        CREATE UNIQUE INDEX UX_PR_From_To_Type ON dbo.PersonRelationships (PersonAId, PersonBId, RelationshipTypeId);
END;
IF OBJECT_ID(N'dbo.FamilyEvents', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FE_FamilyId' AND object_id = OBJECT_ID(N'dbo.FamilyEvents'))
        CREATE INDEX IX_FE_FamilyId ON dbo.FamilyEvents (FamilyId);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FE_PersonId' AND object_id = OBJECT_ID(N'dbo.FamilyEvents'))
        CREATE INDEX IX_FE_PersonId ON dbo.FamilyEvents (PersonId);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FE_EventDate' AND object_id = OBJECT_ID(N'dbo.FamilyEvents'))
        CREATE INDEX IX_FE_EventDate ON dbo.FamilyEvents (EventDate);
END;
IF OBJECT_ID(N'dbo.FamilyUsers', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FU_FamilyId' AND object_id = OBJECT_ID(N'dbo.FamilyUsers'))
        CREATE INDEX IX_FU_FamilyId ON dbo.FamilyUsers (FamilyId);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FU_UserId' AND object_id = OBJECT_ID(N'dbo.FamilyUsers'))
        CREATE INDEX IX_FU_UserId ON dbo.FamilyUsers (UserId);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE name = N'FamilyTreeSearchCatalog')
    CREATE FULLTEXT CATALOG FamilyTreeSearchCatalog AS DEFAULT;
GO

DECLARE @keyIndex sysname;
DECLARE @sql nvarchar(max);

/* EF creates stable primary-key names. Resolve the actual key index so this also
   works against databases created from the older scripts. */
SELECT @keyIndex = i.name
FROM sys.indexes AS i
JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
WHERE i.object_id = OBJECT_ID(N'dbo.Persons') AND i.is_primary_key = 1 AND c.name IN (N'Id', N'PersonId');
IF @keyIndex IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID(N'dbo.Persons'))
BEGIN
    SET @sql = N'CREATE FULLTEXT INDEX ON dbo.Persons (FirstName LANGUAGE 1033, MiddleName LANGUAGE 1033, LastName LANGUAGE 1033, Occupation LANGUAGE 1033, Biography LANGUAGE 1033, Education LANGUAGE 1033) KEY INDEX ' + QUOTENAME(@keyIndex) + N' WITH STOPLIST = SYSTEM';
    EXEC sys.sp_executesql @sql;
END;

SELECT @keyIndex = i.name
FROM sys.indexes AS i
JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
WHERE i.object_id = OBJECT_ID(N'dbo.Locations') AND i.is_primary_key = 1 AND c.name IN (N'Id', N'LocationId');
IF @keyIndex IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID(N'dbo.Locations'))
BEGIN
    SET @sql = N'CREATE FULLTEXT INDEX ON dbo.Locations (LocationName LANGUAGE 1033, Village LANGUAGE 1033, City LANGUAGE 1033, State LANGUAGE 1033, Country LANGUAGE 1033) KEY INDEX ' + QUOTENAME(@keyIndex) + N' WITH STOPLIST = SYSTEM';
    EXEC sys.sp_executesql @sql;
END;

SELECT @keyIndex = i.name
FROM sys.indexes AS i
JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
WHERE i.object_id = OBJECT_ID(N'dbo.FamilyEvents') AND i.is_primary_key = 1 AND c.name IN (N'Id', N'FamilyEventId');
IF @keyIndex IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID(N'dbo.FamilyEvents'))
BEGIN
    SET @sql = N'CREATE FULLTEXT INDEX ON dbo.FamilyEvents (Title LANGUAGE 1033, Description LANGUAGE 1033) KEY INDEX ' + QUOTENAME(@keyIndex) + N' WITH STOPLIST = SYSTEM';
    EXEC sys.sp_executesql @sql;
END;

SELECT @keyIndex = i.name
FROM sys.indexes AS i
JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
WHERE i.object_id = OBJECT_ID(N'dbo.Documents') AND i.is_primary_key = 1 AND c.name IN (N'Id', N'DocumentId');
IF @keyIndex IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID(N'dbo.Documents'))
BEGIN
    SET @sql = N'CREATE FULLTEXT INDEX ON dbo.Documents (DocumentName LANGUAGE 1033, DocumentType LANGUAGE 1033, Description LANGUAGE 1033) KEY INDEX ' + QUOTENAME(@keyIndex) + N' WITH STOPLIST = SYSTEM';
    EXEC sys.sp_executesql @sql;
END;
GO