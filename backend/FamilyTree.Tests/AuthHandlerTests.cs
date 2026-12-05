using FamilyTree.Application.Commands;
using FamilyTree.Application.Handlers.Commands;
using FamilyTree.Application.Interfaces;
using FamilyTree.Domain.Entities;
using FamilyTree.Infrastructure.Authentication;
using FamilyTree.Infrastructure.Data;
using FamilyTree.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FamilyTree.Tests;

public class AuthHandlerTests
{
    [Fact]
    public async Task Register_Then_Login_ShouldReturnTokenAndRoles()
    {
        var dbOptions = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(dbOptions);
        using var unitOfWork = new UnitOfWork(context);
        var userRole = new Role { Id = Guid.NewGuid(), Name = "User" };
        context.Roles.AddRange(userRole, new Role { Id = Guid.NewGuid(), Name = "Viewer" });
        await context.SaveChangesAsync();

        var registerHandler = new RegisterUserCommandHandler(unitOfWork, new PasswordHasher());

        var registered = await registerHandler.Handle(new RegisterUserCommand
        {
            Email = "user1@test.local",
            Password = "StrongPass1",
            FirstName = "Test",
            LastName = "User"
        }, CancellationToken.None);

        registered.Id.Should().NotBeEmpty();
        (await context.UserRoles.SingleAsync()).RoleId.Should().Be(userRole.Id);

        var jwt = new FakeJwtTokenService();
        var loginHandler = new LoginCommandHandler(unitOfWork, new PasswordHasher(), jwt);

        var login = await loginHandler.Handle(new LoginCommand
        {
            Email = "user1@test.local",
            Password = "StrongPass1"
        }, CancellationToken.None);

        login.Email.Should().Be("user1@test.local");
        login.Token.Should().StartWith("fake-token-");
        login.Roles.Should().NotBeNull();
    }

    [Fact]
    public async Task Login_WithBadPassword_ShouldThrowUnauthorized()
    {
        var dbOptions = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(dbOptions);
        using var unitOfWork = new UnitOfWork(context);
        context.Roles.Add(new Role { Id = Guid.NewGuid(), Name = "User" });
        await context.SaveChangesAsync();

        var registerHandler = new RegisterUserCommandHandler(unitOfWork, new PasswordHasher());
        await registerHandler.Handle(new RegisterUserCommand
        {
            Email = "user2@test.local",
            Password = "StrongPass1",
            FirstName = "Test",
            LastName = "User"
        }, CancellationToken.None);

        var loginHandler = new LoginCommandHandler(unitOfWork, new PasswordHasher(), new FakeJwtTokenService());

        var action = async () => await loginHandler.Handle(new LoginCommand
        {
            Email = "user2@test.local",
            Password = "WrongPassword1"
        }, CancellationToken.None);

        await action.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task Register_WithoutSeededPlatformUserRole_ShouldFail()
    {
        var dbOptions = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(dbOptions);
        using var unitOfWork = new UnitOfWork(context);
        var handler = new RegisterUserCommandHandler(unitOfWork, new PasswordHasher());

        var action = () => handler.Handle(new RegisterUserCommand
        {
            Email = "user3@test.local",
            Password = "StrongPass1",
            FirstName = "Test",
            LastName = "User"
        }, CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("The platform User role is not configured.");
        (await context.Users.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Login_AfterFiveFailedAttempts_ShouldLockAccountForFifteenMinutes()
    {
        var dbOptions = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(dbOptions);
        using var unitOfWork = new UnitOfWork(context);
        context.Roles.Add(new Role { Id = Guid.NewGuid(), Name = "User" });
        await context.SaveChangesAsync();

        var registerHandler = new RegisterUserCommandHandler(unitOfWork, new PasswordHasher());
        await registerHandler.Handle(new RegisterUserCommand
        {
            Email = "locked@test.local",
            Password = "StrongPass1",
            FirstName = "Locked",
            LastName = "User"
        }, CancellationToken.None);

        var loginHandler = new LoginCommandHandler(unitOfWork, new PasswordHasher(), new FakeJwtTokenService());
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var failedLogin = () => loginHandler.Handle(new LoginCommand
            {
                Email = "locked@test.local",
                Password = "WrongPassword1"
            }, CancellationToken.None);
            await failedLogin.Should().ThrowAsync<UnauthorizedAccessException>()
                .WithMessage("Invalid credentials.");
        }

        var user = await context.Users.SingleAsync();
        user.FailedLoginAttempts.Should().Be(0);
        user.LockoutEnd.Should().BeAfter(DateTime.UtcNow);

        var lockedLogin = () => loginHandler.Handle(new LoginCommand
        {
            Email = "locked@test.local",
            Password = "StrongPass1"
        }, CancellationToken.None);
        await lockedLogin.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("Account is temporarily locked. Try again later.");
    }

    private class FakeJwtTokenService : IJwtTokenService
    {
        public string GenerateToken(FamilyTree.Domain.Entities.User user, IReadOnlyCollection<string> roles)
        {
            return $"fake-token-{user.Id}";
        }

        public string GenerateRefreshToken() => Guid.NewGuid().ToString("N");

        public string HashRefreshToken(string token) => token;
    }
}
