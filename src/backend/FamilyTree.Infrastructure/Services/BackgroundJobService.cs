using FamilyTree.Application.Interfaces;

namespace FamilyTree.Infrastructure.Services;

public class BackgroundJobService : IBackgroundJobService
{
    public string EnqueueAuditLog(string message)
    {
        Console.WriteLine($"[{DateTime.UtcNow:O}] AUDIT: {message}");
        return Guid.NewGuid().ToString();
    }
}
