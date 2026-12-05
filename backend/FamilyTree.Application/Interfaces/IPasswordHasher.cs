namespace FamilyTree.Application.Interfaces;

public interface IPasswordHasher
{
    string HashPassword(string plainTextPassword);
    bool Verify(string plainTextPassword, string passwordHash);
}
