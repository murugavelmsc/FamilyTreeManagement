namespace FamilyTree.Domain.Enums;

public enum RelationshipType
{
    Father = 1,
    Mother = 2,
    Son = 3,
    Daughter = 4,
    Brother = 5,
    Sister = 6,
    Husband = 7,
    Wife = 8,
    GrandFather = 9,
    GrandMother = 10,
    Uncle = 11,
    Aunt = 12,
    Cousin = 13,
    Parent = 14,
    Child = 15,
    Spouse = 16,
    Partner = 17,
    HalfBrother = 18,
    HalfSister = 19,
    StepFather = 20,
    StepMother = 21,
    StepChild = 22,
    AdoptiveParent = 23,
    AdoptedChild = 24,
    Guardian = 25,
    Grandfather = 26,
    Grandmother = 27,
    Grandchild = 28,
    Nephew = 29,
    Niece = 30,
    BiologicalChild = 31,
    FosterChild = 32,
    FatherInLaw = 33,
    MotherInLaw = 34,
    BrotherInLaw = 35,
    SisterInLaw = 36,
    SonInLaw = 37,
    DaughterInLaw = 38,
    GrandFatherInLaw = 39,
    GrandMotherInLaw = 40,
    Sibling = 41
}

public enum RelationshipCategory
{
    Legacy = 0,
    ParentChild = 1,
    Sibling = 2
}

public enum RelationshipSubtype
{
    Biological = 1,
    Adoptive = 2,
    Step = 3,
    Foster = 4,
    FullSibling = 5,
    HalfSibling = 6,
    UnknownSibling = 7
}

public enum Gender
{
    Unknown = 0,
    Male = 1,
    Female = 2,
    Other = 3
}

public enum DatePrecision
{
    Exact = 0,
    MonthYear = 1,
    YearOnly = 2,
    Approximate = 3,
    Unknown = 4
}

public enum UserRole
{
    FamilyOwner = 1,
    FamilyAdmin = 2,
    Editor = 3,
    Contributor = 4,
    Viewer = 5,
    Guest = 6,
    Admin = FamilyOwner,
    FamilyManager = FamilyAdmin
}

public enum EventType
{
    Birth = 1,
    Marriage = 2,
    Divorce = 3,
    Death = 4,
    Graduation = 5,
    Migration = 6,
    Employment = 7,
    MilitaryService = 8,
    Anniversary = 9,
    FamilyReunion = 10,
    Other = 11
}

public enum MarriageType
{
    CommonLaw = 3,
    Religious = 4,
    Civil = 5,
    Other = 6,
    Unknown = 7
}

public enum MarriageEndReason
{
    Divorce = 1,
    Widowed = 2,
    Annulment = 3,
    Separation = 4
}

public enum MediaType
{
    ProfilePhoto = 1,
    FamilyPhoto = 2,
    WeddingPhoto = 3,
    ChildhoodPhoto = 4,
    Video = 5,
    Audio = 6,
    DocumentScan = 7,
    Certificate = 8,
    Other = 9
}

public enum NotificationType
{
    Birthday = 1,
    Anniversary = 2,
    FamilyEventReminder = 3,
    NewMember = 4,
    FamilyUpdate = 5,
    SharedWithYou = 6,
    Other = 7,
    RelationshipUpdate = 8,
    DocumentExpiry = 9,
    FamilyInvitation = 10
}

public enum DocumentAccessLevel
{
    FamilyOnly = 1,
    EditorsOnly = 2,
    Private = 3
}

public enum PersonVisibility
{
    Public = 1,
    FamilyOnly = 2,
    Restricted = 3,
    Private = 4
}

public enum MembershipType
{
    Birth = 1,
    Lineage = 2,
    Marriage = 3,
    Adoption = 4,
    StepFamily = 5,
    Household = 6,
    Other = 7
}

public enum NameType
{
    BirthName = 1,
    MaidenName = 2,
    MarriedName = 3,
    PreviousName = 4,
    PreferredName = 5,
    Alias = 6
}

public enum AuditAction
{
    Create = 1,
    Update = 2,
    Delete = 3,
    Restore = 4,
    Export = 5,
    Import = 6
}

public enum FamilyAccessLevel
{
    FamilyOwner = 1,
    FamilyAdmin = 2,
    Editor = 3,
    Contributor = 4,
    Viewer = 5,
    Guest = 6,
    Owner = FamilyOwner,
    Admin = FamilyAdmin
}

public enum ContributionStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3
}
