namespace FamilyTree.Application.Interfaces;

public interface IBackgroundJobService
{
    string EnqueueAuditLog(string message);
}
