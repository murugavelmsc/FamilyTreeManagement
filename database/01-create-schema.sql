CREATE DATABASE FamilyTreeDB;
GO

USE FamilyTreeDB;
GO

CREATE TABLE Families (
    FamilyId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    FamilyName NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    CreatedDate DATETIME2 NOT NULL,
    UpdatedDate DATETIME2 NULL,
    CreatedBy NVARCHAR(200) NULL,
    ModifiedBy NVARCHAR(200) NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    RowVersion ROWVERSION NOT NULL
);
GO

CREATE TABLE Persons (
    PersonId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    FamilyId UNIQUEIDENTIFIER NOT NULL,
    BirthFamilyId UNIQUEIDENTIFIER NULL,
    OriginalFamilyId UNIQUEIDENTIFIER NULL,
    FirstName NVARCHAR(50) NOT NULL,
    LastName NVARCHAR(50) NOT NULL,
    Gender INT NOT NULL,
    DateOfBirth DATE NULL,
    DateOfDeath DATE NULL,
    Email NVARCHAR(100) NULL,
    Phone NVARCHAR(20) NULL,
    ProfileImage NVARCHAR(500) NULL,
    IsAlive BIT NOT NULL,
    CreatedDate DATETIME2 NOT NULL,
    UpdatedDate DATETIME2 NULL,
    CreatedBy NVARCHAR(200) NULL,
    ModifiedBy NVARCHAR(200) NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT FK_Persons_Families FOREIGN KEY (FamilyId) REFERENCES Families(FamilyId)
);
GO

CREATE TABLE Relationships (
    RelationshipId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    PersonId UNIQUEIDENTIFIER NOT NULL,
    RelatedPersonId UNIQUEIDENTIFIER NOT NULL,
    RelationshipType INT NOT NULL,
    StartDate DATE NULL,
    EndDate DATE NULL,
    Notes NVARCHAR(500) NULL,
    CreatedDate DATETIME2 NOT NULL,
    UpdatedDate DATETIME2 NULL,
    CreatedBy NVARCHAR(200) NULL,
    ModifiedBy NVARCHAR(200) NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT FK_Relationships_Persons_PersonId FOREIGN KEY (PersonId) REFERENCES Persons(PersonId),
    CONSTRAINT FK_Relationships_Persons_RelatedPersonId FOREIGN KEY (RelatedPersonId) REFERENCES Persons(PersonId)
);
GO

CREATE TABLE Addresses (
    AddressId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    PersonId UNIQUEIDENTIFIER NOT NULL,
    AddressLine1 NVARCHAR(100) NOT NULL,
    AddressLine2 NVARCHAR(100) NULL,
    City NVARCHAR(50) NOT NULL,
    State NVARCHAR(50) NOT NULL,
    Country NVARCHAR(50) NOT NULL,
    PostalCode NVARCHAR(20) NOT NULL,
    CreatedDate DATETIME2 NOT NULL,
    UpdatedDate DATETIME2 NULL,
    CreatedBy NVARCHAR(200) NULL,
    ModifiedBy NVARCHAR(200) NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT FK_Addresses_Persons FOREIGN KEY (PersonId) REFERENCES Persons(PersonId)
);
GO

CREATE TABLE Documents (
    DocumentId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    PersonId UNIQUEIDENTIFIER NOT NULL,
    DocumentName NVARCHAR(200) NOT NULL,
    DocumentType NVARCHAR(50) NOT NULL,
    FilePath NVARCHAR(1000) NOT NULL,
    UploadedDate DATETIME2 NOT NULL,
    CreatedDate DATETIME2 NOT NULL,
    UpdatedDate DATETIME2 NULL,
    CreatedBy NVARCHAR(200) NULL,
    ModifiedBy NVARCHAR(200) NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT FK_Documents_Persons FOREIGN KEY (PersonId) REFERENCES Persons(PersonId)
);
GO

CREATE TABLE Users (
    UserId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    Email NVARCHAR(100) NOT NULL,
    PasswordHash NVARCHAR(MAX) NOT NULL,
    FirstName NVARCHAR(50) NOT NULL,
    LastName NVARCHAR(50) NOT NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedDate DATETIME2 NOT NULL,
    UpdatedDate DATETIME2 NULL,
    CreatedBy NVARCHAR(200) NULL,
    ModifiedBy NVARCHAR(200) NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    RowVersion ROWVERSION NOT NULL
);
GO

CREATE TABLE Roles (
    RoleId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL,
    Description NVARCHAR(200) NULL,
    CreatedDate DATETIME2 NOT NULL,
    UpdatedDate DATETIME2 NULL,
    CreatedBy NVARCHAR(200) NULL,
    ModifiedBy NVARCHAR(200) NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    RowVersion ROWVERSION NOT NULL
);
GO

CREATE TABLE UserRoles (
    UserRoleId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    UserId UNIQUEIDENTIFIER NOT NULL,
    RoleId UNIQUEIDENTIFIER NOT NULL,
    CreatedDate DATETIME2 NOT NULL,
    UpdatedDate DATETIME2 NULL,
    CreatedBy NVARCHAR(200) NULL,
    ModifiedBy NVARCHAR(200) NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT FK_UserRoles_Users FOREIGN KEY (UserId) REFERENCES Users(UserId),
    CONSTRAINT FK_UserRoles_Roles FOREIGN KEY (RoleId) REFERENCES Roles(RoleId)
);
GO

CREATE UNIQUE INDEX IX_Users_Email ON Users (Email);
CREATE UNIQUE INDEX IX_Roles_Name ON Roles (Name);
CREATE UNIQUE INDEX IX_UserRoles_UserRole ON UserRoles (UserId, RoleId);
CREATE INDEX IX_Families_FamilyName ON Families (FamilyName);
CREATE INDEX IX_Persons_FamilyId ON Persons (FamilyId);
CREATE INDEX IX_Persons_Name ON Persons (FirstName, LastName);
CREATE INDEX IX_Relationships_PersonId ON Relationships (PersonId);
CREATE INDEX IX_Relationships_RelatedPersonId ON Relationships (RelatedPersonId);
GO
