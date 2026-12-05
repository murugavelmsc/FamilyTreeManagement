using FamilyTree.API.Services;
using FamilyTree.Domain.Entities;
using FamilyTree.Infrastructure.Authentication;
using FamilyTree.Infrastructure.Data;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FamilyTree.Tests;

public class InitialAdminProvisionerTests
{
    [Fact]
    public async Task ProvisionAsync_CreatesHashedAdminOnce()
    {
        await using var context = CreateContext();
        var adminRole = new Role { Id = Guid.NewGuid(), Name = "Admin" };
        var userRole = new Role { Id = Guid.NewGuid(), Name = "User" };
        context.Roles.AddRange(adminRole, userRole);
        await context.SaveChangesAsync();

        var provisioner = CreateProvisioner(context);
        await provisioner.ProvisionAsync();
        await provisioner.ProvisionAsync();

        var user = await context.Users.SingleAsync();
        user.Email.Should().Be("admin@example.com");
        user.EmailConfirmed.Should().BeTrue();
        user.PasswordHash.Should().NotBe("A-secure-unique-password");
        new PasswordHasher().Verify("A-secure-unique-password", user.PasswordHash).Should().BeTrue();
        (await context.UserRoles.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task ProvisionAsync_DoesNotPromoteAnExistingUser()
    {
        await using var context = CreateContext();
        context.Roles.AddRange(
            new Role { Id = Guid.NewGuid(), Name = "Admin" },
            new Role { Id = Guid.NewGuid(), Name = "User" });
        context.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            Email = "admin@example.com",
            PasswordHash = "existing-hash",
            FirstName = "Existing",
            LastName = "User",
            IsActive = true,
            CreatedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var action = () => CreateProvisioner(context).ProvisionAsync();

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("The configured BootstrapAdmin email is already registered and cannot be promoted automatically.");
        (await context.UserRoles.CountAsync()).Should().Be(0);
    }

    private static FamilyTreeDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new FamilyTreeDbContext(options);
    }

    private static InitialAdminProvisioner CreateProvisioner(FamilyTreeDbContext context)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["BootstrapAdmin:Email"] = "Admin@example.com",
                ["BootstrapAdmin:Password"] = "A-secure-unique-password",
                ["BootstrapAdmin:FirstName"] = "Platform",
                ["BootstrapAdmin:LastName"] = "Administrator"
            })
            .Build();

        return new InitialAdminProvisioner(
            configuration,
            context,
            new PasswordHasher(),
            NullLogger<InitialAdminProvisioner>.Instance);
    }
}
