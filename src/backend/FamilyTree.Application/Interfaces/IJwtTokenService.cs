using FamilyTree.Domain.Entities;

namespace FamilyTree.Application.Interfaces;

public interface IJwtTokenService
{
    string GenerateToken(User user, IReadOnlyCollection<string> roles);
    string GenerateRefreshToken();
    string HashRefreshToken(string token);
}
