namespace FamilyTree.Application.Authorization;

public static class PermissionCatalog
{
    public const string FamilyView = "Family.View";
    public const string FamilyUpdate = "Family.Update";
    public const string PersonView = "Person.View";
    public const string PersonCreate = "Person.Create";
    public const string PersonUpdate = "Person.Update";
    public const string PersonDelete = "Person.Delete";
    public const string RelationshipCreate = "Relationship.Create";
    public const string RelationshipUpdate = "Relationship.Update";
    public const string RelationshipDelete = "Relationship.Delete";
    public const string MediaView = "Media.View";
    public const string MediaUpload = "Media.Upload";
    public const string MediaDelete = "Media.Delete";
    public const string DocumentView = "Document.View";
    public const string DocumentUpload = "Document.Upload";
    public const string FamilyTreeView = "FamilyTree.View";
    public const string FamilyTreeEdit = "FamilyTree.Edit";
    public const string MemberInvite = "Member.Invite";
    public const string MemberRemove = "Member.Remove";
    public const string ContributionSubmit = "Contribution.Submit";
    public const string ContributionReview = "Contribution.Review";

    public static IReadOnlyList<string> All { get; } = new[]
    {
        FamilyView, FamilyUpdate, PersonView, PersonCreate, PersonUpdate, PersonDelete,
        RelationshipCreate, RelationshipUpdate, RelationshipDelete, MediaView, MediaUpload,
        MediaDelete, DocumentView, DocumentUpload, FamilyTreeView, FamilyTreeEdit,
        MemberInvite, MemberRemove, ContributionSubmit, ContributionReview
    };
}