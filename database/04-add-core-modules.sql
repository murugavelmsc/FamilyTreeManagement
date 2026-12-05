USE FamilyTreeDB;
GO

IF COL_LENGTH('Families', 'FamilyCode') IS NULL
    ALTER TABLE Families ADD FamilyCode NVARCHAR(30) NULL;
IF COL_LENGTH('Families', 'Origin') IS NULL
    ALTER TABLE Families ADD Origin NVARCHAR(100) NULL;
IF COL_LENGTH('Families', 'Country') IS NULL
    ALTER TABLE Families ADD Country NVARCHAR(100) NULL;
IF COL_LENGTH('Families', 'Region') IS NULL
    ALTER TABLE Families ADD Region NVARCHAR(100) NULL;
IF COL_LENGTH('Families', 'IsPrivate') IS NULL
    ALTER TABLE Families ADD IsPrivate BIT NOT NULL CONSTRAINT DF_Families_IsPrivate DEFAULT 1;
IF COL_LENGTH('Families', 'OwnerId') IS NULL
    ALTER TABLE Families ADD OwnerId UNIQUEIDENTIFIER NULL;
GO

UPDATE Families
SET FamilyCode = CONCAT('FAM-', LEFT(REPLACE(CONVERT(NVARCHAR(36), Id), '-', ''), 12))
WHERE FamilyCode IS NULL;
GO

ALTER TABLE Families ALTER COLUMN FamilyCode NVARCHAR(30) NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Families_FamilyCode' AND object_id = OBJECT_ID('Families'))
    CREATE UNIQUE INDEX IX_Families_FamilyCode ON Families (FamilyCode);
GO

IF COL_LENGTH('Persons', 'BirthFamilyId') IS NULL ALTER TABLE Persons ADD BirthFamilyId UNIQUEIDENTIFIER NULL;
IF COL_LENGTH('Persons', 'OriginalFamilyId') IS NULL ALTER TABLE Persons ADD OriginalFamilyId UNIQUEIDENTIFIER NULL;
IF COL_LENGTH('Persons', 'MiddleName') IS NULL ALTER TABLE Persons ADD MiddleName NVARCHAR(50) NULL;
IF COL_LENGTH('Persons', 'PlaceOfBirth') IS NULL ALTER TABLE Persons ADD PlaceOfBirth NVARCHAR(200) NULL;
IF COL_LENGTH('Persons', 'PlaceOfDeath') IS NULL ALTER TABLE Persons ADD PlaceOfDeath NVARCHAR(200) NULL;
IF COL_LENGTH('Persons', 'Biography') IS NULL ALTER TABLE Persons ADD Biography NVARCHAR(4000) NULL;
IF COL_LENGTH('Persons', 'Occupation') IS NULL ALTER TABLE Persons ADD Occupation NVARCHAR(200) NULL;
IF COL_LENGTH('Persons', 'Education') IS NULL ALTER TABLE Persons ADD Education NVARCHAR(500) NULL;
IF COL_LENGTH('Persons', 'Notes') IS NULL ALTER TABLE Persons ADD Notes NVARCHAR(2000) NULL;
IF COL_LENGTH('Persons', 'Visibility') IS NULL ALTER TABLE Persons ADD Visibility INT NOT NULL CONSTRAINT DF_Persons_Visibility DEFAULT 2;
IF COL_LENGTH('Persons', 'HideDateOfBirth') IS NULL ALTER TABLE Persons ADD HideDateOfBirth BIT NOT NULL CONSTRAINT DF_Persons_HideDateOfBirth DEFAULT 0;
IF COL_LENGTH('Persons', 'HidePhone') IS NULL ALTER TABLE Persons ADD HidePhone BIT NOT NULL CONSTRAINT DF_Persons_HidePhone DEFAULT 0;
IF COL_LENGTH('Persons', 'HideEmail') IS NULL ALTER TABLE Persons ADD HideEmail BIT NOT NULL CONSTRAINT DF_Persons_HideEmail DEFAULT 0;
IF COL_LENGTH('Persons', 'HideAddress') IS NULL ALTER TABLE Persons ADD HideAddress BIT NOT NULL CONSTRAINT DF_Persons_HideAddress DEFAULT 0;
IF COL_LENGTH('Persons', 'HideDocuments') IS NULL ALTER TABLE Persons ADD HideDocuments BIT NOT NULL CONSTRAINT DF_Persons_HideDocuments DEFAULT 0;
IF COL_LENGTH('Persons', 'HideProfile') IS NULL ALTER TABLE Persons ADD HideProfile BIT NOT NULL CONSTRAINT DF_Persons_HideProfile DEFAULT 0;
GO

IF COL_LENGTH('Documents', 'ContentType') IS NULL ALTER TABLE Documents ADD ContentType NVARCHAR(100) NULL;
IF COL_LENGTH('Documents', 'FileSizeBytes') IS NULL ALTER TABLE Documents ADD FileSizeBytes BIGINT NOT NULL CONSTRAINT DF_Documents_FileSizeBytes DEFAULT 0;
IF COL_LENGTH('Documents', 'Description') IS NULL ALTER TABLE Documents ADD Description NVARCHAR(1000) NULL;
IF COL_LENGTH('Documents', 'DocumentGroupId') IS NULL ALTER TABLE Documents ADD DocumentGroupId UNIQUEIDENTIFIER NULL;
IF COL_LENGTH('Documents', 'VersionNumber') IS NULL ALTER TABLE Documents ADD VersionNumber INT NOT NULL CONSTRAINT DF_Documents_VersionNumber DEFAULT 1;
IF COL_LENGTH('Documents', 'IsCurrent') IS NULL ALTER TABLE Documents ADD IsCurrent BIT NOT NULL CONSTRAINT DF_Documents_IsCurrent DEFAULT 1;
IF COL_LENGTH('Documents', 'AccessLevel') IS NULL ALTER TABLE Documents ADD AccessLevel INT NOT NULL CONSTRAINT DF_Documents_AccessLevel DEFAULT 1;
GO

CREATE TABLE Marriages (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    FamilyId UNIQUEIDENTIFIER NOT NULL,
    Person1Id UNIQUEIDENTIFIER NOT NULL,
    Person2Id UNIQUEIDENTIFIER NOT NULL,
    MarriageDate DATE NULL,
    MarriagePlace NVARCHAR(200) NULL,
    MarriageType INT NULL,
    EndDate DATE NULL,
    EndReason INT NULL,
    Notes NVARCHAR(500) NULL,
    CreatedDate DATETIME2 NOT NULL,
    UpdatedDate DATETIME2 NULL,
    CreatedBy NVARCHAR(200) NULL,
    ModifiedBy NVARCHAR(200) NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT FK_Marriages_Families FOREIGN KEY (FamilyId) REFERENCES Families(Id),
    CONSTRAINT FK_Marriages_Person1 FOREIGN KEY (Person1Id) REFERENCES Persons(Id),
    CONSTRAINT FK_Marriages_Person2 FOREIGN KEY (Person2Id) REFERENCES Persons(Id)
);
GO

CREATE TABLE Locations (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    PersonId UNIQUEIDENTIFIER NULL,
    LocationName NVARCHAR(200) NOT NULL,
    Street NVARCHAR(200) NULL,
    Address NVARCHAR(300) NULL,
    City NVARCHAR(100) NULL,
    Village NVARCHAR(100) NULL,
    State NVARCHAR(100) NULL,
    Country NVARCHAR(100) NULL,
    PostalCode NVARCHAR(20) NULL,
    Latitude FLOAT NULL,
    Longitude FLOAT NULL,
    ResidenceStartDate DATE NULL,
    ResidenceEndDate DATE NULL,
    LocationType NVARCHAR(50) NULL,
    CreatedDate DATETIME2 NOT NULL,
    UpdatedDate DATETIME2 NULL,
    CreatedBy NVARCHAR(200) NULL,
    ModifiedBy NVARCHAR(200) NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT FK_Locations_Persons FOREIGN KEY (PersonId) REFERENCES Persons(Id) ON DELETE CASCADE
);
GO

CREATE TABLE FamilyEvents (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    FamilyId UNIQUEIDENTIFIER NOT NULL,
    PersonId UNIQUEIDENTIFIER NULL,
    LocationId UNIQUEIDENTIFIER NULL,
    EventType INT NOT NULL,
    EventDate DATETIME2 NOT NULL,
    Location NVARCHAR(200) NULL,
    Title NVARCHAR(200) NOT NULL,
    Description NVARCHAR(2000) NULL,
    CreatedDate DATETIME2 NOT NULL,
    UpdatedDate DATETIME2 NULL,
    CreatedBy NVARCHAR(200) NULL,
    ModifiedBy NVARCHAR(200) NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT FK_FamilyEvents_Families FOREIGN KEY (FamilyId) REFERENCES Families(Id),
    CONSTRAINT FK_FamilyEvents_Persons FOREIGN KEY (PersonId) REFERENCES Persons(Id),
    CONSTRAINT FK_FamilyEvents_Locations FOREIGN KEY (LocationId) REFERENCES Locations(Id)
);
GO

CREATE INDEX IX_FamilyEvents_FamilyDate ON FamilyEvents (FamilyId, EventDate);
CREATE INDEX IX_FamilyEvents_PersonType ON FamilyEvents (PersonId, EventType);
GO

CREATE TABLE Media (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    FamilyId UNIQUEIDENTIFIER NOT NULL,
    PersonId UNIQUEIDENTIFIER NULL,
    FileName NVARCHAR(255) NOT NULL,
    MediaType INT NOT NULL,
    FilePath NVARCHAR(1000) NOT NULL,
    ThumbnailPath NVARCHAR(500) NULL,
    FileSizeBytes BIGINT NOT NULL,
    Description NVARCHAR(500) NULL,
    UploadedBy NVARCHAR(100) NULL,
    UploadedDate DATETIME2 NOT NULL,
    ViewCount INT NOT NULL DEFAULT 0,
    CreatedDate DATETIME2 NOT NULL,
    UpdatedDate DATETIME2 NULL,
    CreatedBy NVARCHAR(200) NULL,
    ModifiedBy NVARCHAR(200) NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT FK_Media_Families FOREIGN KEY (FamilyId) REFERENCES Families(Id),
    CONSTRAINT FK_Media_Persons FOREIGN KEY (PersonId) REFERENCES Persons(Id) ON DELETE SET NULL
);
GO

CREATE TABLE Notifications (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    UserId UNIQUEIDENTIFIER NOT NULL,
    NotificationType INT NOT NULL,
    Title NVARCHAR(200) NOT NULL,
    Message NVARCHAR(1000) NOT NULL,
    RelatedEntityId UNIQUEIDENTIFIER NULL,
    RelatedEntityType NVARCHAR(100) NULL,
    IsRead BIT NOT NULL DEFAULT 0,
    NotificationDate DATETIME2 NOT NULL,
    CreatedDate DATETIME2 NOT NULL,
    UpdatedDate DATETIME2 NULL,
    CreatedBy NVARCHAR(200) NULL,
    ModifiedBy NVARCHAR(200) NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT FK_Notifications_Users FOREIGN KEY (UserId) REFERENCES Users(UserId) ON DELETE CASCADE
);
GO

CREATE TABLE AuditLogs (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    UserId UNIQUEIDENTIFIER NULL,
    Action INT NOT NULL,
    EntityName NVARCHAR(100) NOT NULL,
    EntityId UNIQUEIDENTIFIER NOT NULL,
    OldValues NVARCHAR(4000) NULL,
    NewValues NVARCHAR(4000) NULL,
    ChangeDate DATETIME2 NOT NULL,
    IpAddress NVARCHAR(50) NULL,
    UserAgent NVARCHAR(500) NULL,
    CreatedDate DATETIME2 NOT NULL,
    UpdatedDate DATETIME2 NULL,
    CreatedBy NVARCHAR(200) NULL,
    ModifiedBy NVARCHAR(200) NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT FK_AuditLogs_Users FOREIGN KEY (UserId) REFERENCES Users(UserId)
);
GO

CREATE TABLE FamilySharings (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    FamilyId UNIQUEIDENTIFIER NOT NULL,
    SharedWithUserId UNIQUEIDENTIFIER NOT NULL,
    AccessLevel INT NOT NULL,
    SharedDate DATETIME2 NOT NULL,
    ExpiryDate DATETIME2 NULL,
    Notes NVARCHAR(500) NULL,
    CreatedDate DATETIME2 NOT NULL,
    UpdatedDate DATETIME2 NULL,
    CreatedBy NVARCHAR(200) NULL,
    ModifiedBy NVARCHAR(200) NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT FK_FamilySharings_Families FOREIGN KEY (FamilyId) REFERENCES Families(Id) ON DELETE CASCADE,
    CONSTRAINT FK_FamilySharings_Users FOREIGN KEY (SharedWithUserId) REFERENCES Users(UserId) ON DELETE CASCADE
);
GO

CREATE INDEX IX_Marriages_FamilyId ON Marriages (FamilyId);
CREATE INDEX IX_Marriages_PersonPair ON Marriages (Person1Id, Person2Id);
CREATE INDEX IX_Locations_PersonId ON Locations (PersonId);
CREATE INDEX IX_Media_FamilyPerson ON Media (FamilyId, PersonId);
CREATE INDEX IX_Notifications_UserRead ON Notifications (UserId, IsRead);
CREATE INDEX IX_AuditLogs_UserEntityDate ON AuditLogs (UserId, EntityName, ChangeDate);
CREATE UNIQUE INDEX IX_FamilySharings_FamilyUser ON FamilySharings (FamilyId, SharedWithUserId);
GO
