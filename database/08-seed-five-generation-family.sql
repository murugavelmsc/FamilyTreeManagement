USE FamilyTreeDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @OwnerEmail NVARCHAR(100) = N'admin@familytree.local';
DECLARE @OwnerId UNIQUEIDENTIFIER;
DECLARE @FamilyId UNIQUEIDENTIFIER = NEWID();
DECLARE @Now DATETIME2 = SYSUTCDATETIME();
DECLARE @SiblingLinksCreated INT = 0;

SELECT @OwnerId = UserId
FROM dbo.Users
WHERE Email = @OwnerEmail
  AND IsActive = 1
  AND IsDeleted = 0;

IF @OwnerId IS NULL
    THROW 51000, 'Set @OwnerEmail to an active account in FamilyTreeDB before running this script.', 1;

IF EXISTS (SELECT 1 FROM dbo.Families WHERE FamilyCode = N'DEMO-FIVE-GENERATION')
    THROW 51001, 'The five-generation demo family already exists. Remove it before reseeding.', 1;

DECLARE @People TABLE
(
    Code VARCHAR(20) NOT NULL PRIMARY KEY,
    PersonId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(),
    FirstName NVARCHAR(50) NOT NULL,
    LastName NVARCHAR(50) NOT NULL,
    Gender INT NOT NULL,
    DateOfBirth DATE NOT NULL,
    DateOfDeath DATE NULL,
    IsAlive BIT NOT NULL,
    IsDeceased BIT NOT NULL,
    MemberType INT NOT NULL,
    Occupation NVARCHAR(200) NOT NULL,
    Education NVARCHAR(500) NOT NULL,
    PlaceOfBirth NVARCHAR(200) NOT NULL,
    Biography NVARCHAR(4000) NOT NULL
);

INSERT INTO @People
    (Code, FirstName, LastName, Gender, DateOfBirth, DateOfDeath, IsAlive, IsDeceased,
     MemberType, Occupation, Education, PlaceOfBirth, Biography)
VALUES
    ('WALTER',   N'Walter',   N'Reed',     1, '1932-03-14', '2009-11-02', 0, 1, 2, N'Carpenter',            N'Trade apprenticeship',           N'Fairview', N'Walter built furniture for neighbors and taught his children practical skills.'),
    ('BEATRICE', N'Beatrice', N'Reed',     2, '1935-08-22', '2017-04-18', 0, 1, 2, N'Librarian',            N'Library science',                N'Fairview', N'Beatrice spent decades helping young readers discover a love of books.'),
    ('ROBERT',   N'Robert',   N'Reed',     1, '1957-05-09', NULL,         1, 0, 2, N'Civil engineer',      N'Civil engineering',              N'Fairview', N'Robert worked on bridges and public infrastructure across the region.'),
    ('SUSAN',    N'Susan',    N'Reed',     2, '1960-12-03', NULL,         1, 0, 2, N'School principal',    N'Education leadership',           N'Fairview', N'Susan has led local schools and mentored generations of teachers.'),
    ('ELIZABETH',N'Elizabeth',N'Carter',   2, '1959-07-17', NULL,         1, 0, 3, N'Nurse',                N'Nursing',                        N'Lakewood', N'Elizabeth cared for patients at the community hospital for over thirty years.'),
    ('EDWARD',   N'Edward',   N'Brooks',   1, '1958-02-11', NULL,         1, 0, 3, N'Farmer',               N'Agricultural studies',           N'Lakewood', N'Edward turned a small family farm into a thriving local produce business.'),
    ('MICHAEL',  N'Michael',  N'Reed',     1, '1979-01-25', NULL,         1, 0, 2, N'Architect',            N'Architecture',                   N'Fairview', N'Michael designs accessible homes and community spaces.'),
    ('LINDA',    N'Linda',    N'Reed',     2, '1982-06-18', NULL,         1, 0, 2, N'Photographer',         N'Visual arts',                    N'Fairview', N'Linda documents family celebrations and local history through photography.'),
    ('PATRICIA', N'Patricia', N'Brooks',   2, '1982-10-12', NULL,         1, 0, 2, N'Physiotherapist',      N'Physical therapy',               N'Lakewood', N'Patricia helps patients recover mobility after injury.'),
    ('GEORGE',   N'George',   N'Brooks',   1, '1985-04-07', NULL,         1, 0, 2, N'Chef',                 N'Culinary arts',                  N'Lakewood', N'George runs a neighborhood kitchen featuring recipes from both sides of the family.'),
    ('JANET',    N'Janet',    N'Kim',      2, '1981-09-02', NULL,         1, 0, 3, N'Botanist',             N'Botany',                         N'Riverton', N'Janet studies native plants and maintains a pollinator garden.'),
    ('PETER',    N'Peter',    N'Shaw',     1, '1980-11-29', NULL,         1, 0, 3, N'Journalist',           N'Communications',                 N'Riverton', N'Peter reports on regional arts and community events.'),
    ('ALAN',     N'Alan',     N'Price',    1, '1981-04-20', NULL,         1, 0, 3, N'Accountant',           N'Accounting',                     N'Lakewood', N'Alan supports small businesses with careful financial planning.'),
    ('CAROL',    N'Carol',    N'Hayes',    2, '1985-05-16', NULL,         1, 0, 3, N'Public health worker',N'Public health',                  N'Riverton', N'Carol coordinates wellness programs at neighborhood clinics.'),
    ('KEVIN',    N'Kevin',    N'Reed',     1, '2000-02-14', NULL,         1, 0, 2, N'Software developer',   N'Computer science',               N'Fairview', N'Kevin builds tools for local non-profits and enjoys documenting family stories.'),
    ('DIANE',    N'Diane',    N'Reed',     2, '2003-07-08', NULL,         1, 0, 2, N'Urban planner',        N'Urban planning',                 N'Fairview', N'Diane works on walkable neighborhoods and public green spaces.'),
    ('BRIAN',    N'Brian',    N'Shaw',     1, '2002-03-30', NULL,         1, 0, 2, N'Mechanical engineer', N'Mechanical engineering',         N'Riverton', N'Brian designs energy-efficient equipment.'),
    ('REBECCA',  N'Rebecca',  N'Shaw',     2, '2005-09-21', NULL,         1, 0, 2, N'Occupational therapist',N'Occupational therapy',          N'Riverton', N'Rebecca helps children build confidence and independence in daily activities.'),
    ('RACHEL',   N'Rachel',   N'Price',    2, '2004-01-19', NULL,         1, 0, 2, N'Environmental scientist',N'Environmental science',        N'Lakewood', N'Rachel monitors river habitats and leads community cleanups.'),
    ('ERIC',     N'Eric',     N'Brooks',   1, '2006-06-05', NULL,         1, 0, 2, N'Music teacher',        N'Music education',                N'Lakewood', N'Eric teaches guitar and organizes an annual family music night.'),
    ('MONICA',   N'Monica',   N'Brooks',   2, '2008-11-13', NULL,         1, 0, 2, N'Graphic designer',     N'Graphic design',                 N'Lakewood', N'Monica creates illustrations and visual identities for community groups.'),
    ('LAURA',    N'Laura',    N'Chen',     2, '2001-08-10', NULL,         1, 0, 3, N'Dentist',              N'Dentistry',                      N'Riverton', N'Laura operates a family dental practice and volunteers at school clinics.'),
    ('MARK',     N'Mark',     N'Lewis',    1, '2002-12-01', NULL,         1, 0, 3, N'Paramedic',            N'Emergency medical services',     N'Fairview', N'Mark serves the county as an emergency medical technician.'),
    ('NINA',     N'Nina',     N'Patel',    2, '2003-05-24', NULL,         1, 0, 3, N'Data analyst',         N'Statistics',                     N'Riverton', N'Nina uses data to improve public transportation services.'),
    ('DANIEL',   N'Daniel',   N'Cole',     1, '2003-10-09', NULL,         1, 0, 3, N'High school teacher',  N'History education',              N'Fairview', N'Daniel teaches local history and coaches a school debate team.'),
    ('VICTOR',   N'Victor',   N'Nguyen',   1, '2004-04-27', NULL,         1, 0, 3, N'Architectural designer',N'Architectural technology',      N'Lakewood', N'Victor focuses on sustainable materials and small public buildings.'),
    ('HANNAH',   N'Hannah',   N'Scott',    2, '2005-12-16', NULL,         1, 0, 3, N'Veterinarian',         N'Veterinary medicine',            N'Riverton', N'Hannah cares for companion animals at a neighborhood clinic.'),
    ('LEO',      N'Leo',      N'Martin',   1, '2007-02-06', NULL,         1, 0, 3, N'Chef',                 N'Culinary arts',                  N'Lakewood', N'Leo experiments with recipes passed down through both families.'),
    ('SOPHIA',   N'Sophia',   N'Reed',     2, '2022-05-11', NULL,         1, 0, 2, N'Child',                N'Preschool',                      N'Fairview', N'Sophia loves picture books, music, and visiting her great-grandparents garden.'),
    ('JACK',     N'Jack',     N'Reed',     1, '2024-08-03', NULL,         1, 0, 2, N'Child',                N'Toddler',                        N'Fairview', N'Jack is the youngest sibling in the Kevin and Laura branch.'),
    ('LILY',     N'Lily',     N'Lewis',    2, '2024-02-19', NULL,         1, 0, 2, N'Child',                N'Toddler',                        N'Fairview', N'Lily enjoys story time and visits with her cousins.'),
    ('ETHAN',    N'Ethan',    N'Shaw',     1, '2023-10-01', NULL,         1, 0, 2, N'Child',                N'Preschool',                      N'Riverton', N'Ethan likes building blocks and helping water the garden.'),
    ('CHLOE',    N'Chloe',    N'Cole',     2, '2023-04-14', NULL,         1, 0, 2, N'Child',                N'Preschool',                      N'Fairview', N'Chloe enjoys drawing animals and spending time with her cousins.'),
    ('GRACE',    N'Grace',    N'Price',    2, '2024-07-22', NULL,         1, 0, 2, N'Child',                N'Toddler',                        N'Lakewood', N'Grace is growing up surrounded by family stories and music.'),
    ('HENRY',    N'Henry',    N'Price',    1, '2025-11-06', NULL,         1, 0, 2, N'Child',                N'Infant',                         N'Lakewood', N'Henry is the newest member of the Rachel and Victor branch.'),
    ('OLIVER',   N'Oliver',   N'Brooks',   1, '2024-12-09', NULL,         1, 0, 2, N'Child',                N'Toddler',                        N'Lakewood', N'Oliver enjoys music and family gatherings.'),
    ('AVA',      N'Ava',      N'Martin',   2, '2025-03-17', NULL,         1, 0, 2, N'Child',                N'Infant',                         N'Lakewood', N'Ava is the youngest child in the Monica and Leo branch.');

DECLARE @ParentChild TABLE
(
    ParentCode VARCHAR(20) NOT NULL,
    ChildCode VARCHAR(20) NOT NULL,
    PRIMARY KEY (ParentCode, ChildCode)
);

INSERT INTO @ParentChild (ParentCode, ChildCode)
VALUES
    ('WALTER', 'ROBERT'), ('BEATRICE', 'ROBERT'),
    ('WALTER', 'SUSAN'), ('BEATRICE', 'SUSAN'),
    ('ROBERT', 'MICHAEL'), ('ELIZABETH', 'MICHAEL'),
    ('ROBERT', 'LINDA'), ('ELIZABETH', 'LINDA'),
    ('SUSAN', 'PATRICIA'), ('EDWARD', 'PATRICIA'),
    ('SUSAN', 'GEORGE'), ('EDWARD', 'GEORGE'),
    ('MICHAEL', 'KEVIN'), ('JANET', 'KEVIN'),
    ('MICHAEL', 'DIANE'), ('JANET', 'DIANE'),
    ('LINDA', 'BRIAN'), ('PETER', 'BRIAN'),
    ('LINDA', 'REBECCA'), ('PETER', 'REBECCA'),
    ('PATRICIA', 'RACHEL'), ('ALAN', 'RACHEL'),
    ('GEORGE', 'ERIC'), ('CAROL', 'ERIC'),
    ('GEORGE', 'MONICA'), ('CAROL', 'MONICA'),
    ('KEVIN', 'SOPHIA'), ('LAURA', 'SOPHIA'),
    ('KEVIN', 'JACK'), ('LAURA', 'JACK'),
    ('DIANE', 'LILY'), ('MARK', 'LILY'),
    ('BRIAN', 'ETHAN'), ('NINA', 'ETHAN'),
    ('REBECCA', 'CHLOE'), ('DANIEL', 'CHLOE'),
    ('RACHEL', 'GRACE'), ('VICTOR', 'GRACE'),
    ('RACHEL', 'HENRY'), ('VICTOR', 'HENRY'),
    ('ERIC', 'OLIVER'), ('HANNAH', 'OLIVER'),
    ('MONICA', 'AVA'), ('LEO', 'AVA');

DECLARE @Couples TABLE
(
    Person1Code VARCHAR(20) NOT NULL,
    Person2Code VARCHAR(20) NOT NULL,
    MarriageDate DATE NOT NULL,
    PRIMARY KEY (Person1Code, Person2Code)
);

INSERT INTO @Couples (Person1Code, Person2Code, MarriageDate)
VALUES
    ('WALTER', 'BEATRICE', '1956-06-09'),
    ('ROBERT', 'ELIZABETH', '1978-09-16'),
    ('SUSAN', 'EDWARD', '1980-05-24'),
    ('MICHAEL', 'JANET', '2000-08-12'),
    ('LINDA', 'PETER', '2002-04-20'),
    ('PATRICIA', 'ALAN', '2003-10-04'),
    ('GEORGE', 'CAROL', '2007-07-14'),
    ('KEVIN', 'LAURA', '2020-06-20'),
    ('DIANE', 'MARK', '2022-09-03'),
    ('BRIAN', 'NINA', '2021-05-15'),
    ('REBECCA', 'DANIEL', '2023-08-19'),
    ('RACHEL', 'VICTOR', '2023-10-07'),
    ('ERIC', 'HANNAH', '2025-06-14'),
    ('MONICA', 'LEO', '2025-09-27');

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.Families
        (Id, FamilyName, Description, FamilyCode, Origin, Country, Region, IsPrivate, OwnerId, TimeZoneId, CreatedDate, CreatedBy, IsDeleted)
    VALUES
        (@FamilyId, N'Reed-Brooks Family', N'Fictional five-generation demo family with descendants, siblings, and marriages.', N'DEMO-FIVE-GENERATION', N'Fairview and Lakewood', N'United States', N'Pacific Northwest', 1, @OwnerId, N'UTC', @Now, @OwnerEmail, 0);

    INSERT INTO dbo.Persons
        (Id, FamilyId, FirstName, LastName, Gender, DateOfBirth, DateOfDeath, IsAlive, IsDeceased,
         Occupation, Education, PlaceOfBirth, Biography, CreatedDate, CreatedBy, IsDeleted)
    SELECT
        PersonId, @FamilyId, FirstName, LastName, Gender, DateOfBirth, DateOfDeath, IsAlive, IsDeceased,
        Occupation, Education, PlaceOfBirth, Biography, @Now, @OwnerEmail, 0
    FROM @People;

    INSERT INTO dbo.PersonFamilyMemberships
        (Id, PersonId, FamilyId, MembershipType, StartDate, IsPrimary, CreatedDate, CreatedBy, IsDeleted)
    SELECT
        NEWID(), PersonId, @FamilyId, MemberType, DateOfBirth, 1, @Now, @OwnerEmail, 0
    FROM @People;

    INSERT INTO dbo.Relationships
        (Id, PersonId, RelatedPersonId, RelationshipType, Category, Subtype, StartDate, Notes, CreatedDate, CreatedBy, IsDeleted)
    SELECT
        NEWID(), parent.PersonId, child.PersonId, 14, 1, 1, child.DateOfBirth,
        N'Demo seed: biological parent-child relationship.', @Now, @OwnerEmail, 0
    FROM @ParentChild edge
    INNER JOIN @People parent ON parent.Code = edge.ParentCode
    INNER JOIN @People child ON child.Code = edge.ChildCode;

    INSERT INTO dbo.Relationships
        (Id, PersonId, RelatedPersonId, RelationshipType, Category, Subtype, Notes, CreatedDate, CreatedBy, IsDeleted)
    SELECT
        NEWID(), sibling.PersonId, sibling.RelatedPersonId, 41, 2, 5,
        N'Demo seed: full siblings.', @Now, @OwnerEmail, 0
    FROM (
        SELECT DISTINCT firstChild.PersonId, secondChild.PersonId AS RelatedPersonId
        FROM @ParentChild firstEdge
        INNER JOIN @ParentChild secondEdge
            ON secondEdge.ParentCode = firstEdge.ParentCode
           AND firstEdge.ChildCode < secondEdge.ChildCode
        INNER JOIN @People firstChild ON firstChild.Code = firstEdge.ChildCode
        INNER JOIN @People secondChild ON secondChild.Code = secondEdge.ChildCode
    ) sibling;

    SET @SiblingLinksCreated = @@ROWCOUNT;

    INSERT INTO dbo.Marriages
        (Id, FamilyId, Person1Id, Person2Id, MarriageDate, MarriagePlace, MarriageType, Notes, CreatedDate, CreatedBy, IsDeleted)
    SELECT
        NEWID(), @FamilyId, person1.PersonId, person2.PersonId, couple.MarriageDate,
        N'Fairview Community Hall', 5, N'Demo seed marriage.', @Now, @OwnerEmail, 0
    FROM @Couples couple
    INNER JOIN @People person1 ON person1.Code = couple.Person1Code
    INNER JOIN @People person2 ON person2.Code = couple.Person2Code;

    COMMIT TRANSACTION;

    SELECT
        N'Reed-Brooks Family' AS FamilyName,
        (SELECT COUNT(*) FROM @People) AS PeopleCreated,
        (SELECT COUNT(*) FROM @ParentChild) AS ParentChildLinksCreated,
        @SiblingLinksCreated AS SiblingLinksCreated,
        (SELECT COUNT(*) FROM @Couples) AS MarriagesCreated;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
