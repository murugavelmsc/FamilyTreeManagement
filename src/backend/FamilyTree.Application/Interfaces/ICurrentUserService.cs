namespace FamilyTree.Application.Interfaces;

public interface ICurrentUserService
{
    string UserId { get; }
    string Email { get; }
    bool IsPlatformAdmin => false;
    string? IpAddress => null;
    string? UserAgent => null;
}
