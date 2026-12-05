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

    [Fact]
    public async Task PasswordReset_UsesOneTimeTokenAndUpdatesPassword()
    {
        var dbOptions = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(dbOptions);
        using var unitOfWork = new UnitOfWork(context);
        var passwordHasher = new PasswordHasher();
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "reset@test.local",
            PasswordHash = passwordHasher.HashPassword("OriginalPass1!"),
            FirstName = "Reset",
            LastName = "User",
            IsActive = true,
            EmailConfirmed = true
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        var originalSecurityStamp = user.SecurityStamp;

        var emailSender = new FakeEmailSender();
        var requestHandler = new RequestPasswordResetCommandHandler(unitOfWork, emailSender);
        await requestHandler.Handle(new RequestPasswordResetCommand { Email = user.Email }, CancellationToken.None);

        emailSender.Messages.Should().ContainSingle();
        var token = emailSender.Messages.Single().Body.Split(' ').Last();
        var resetHandler = new ResetPasswordCommandHandler(unitOfWork, passwordHasher);
        (await resetHandler.Handle(new ResetPasswordCommand
        {
            Token = token,
            NewPassword = "ReplacementPass2!"
        }, CancellationToken.None)).Should().BeTrue();
        (await resetHandler.Handle(new ResetPasswordCommand
        {
            Token = token,
            NewPassword = "AnotherPass3!"
        }, CancellationToken.None)).Should().BeFalse();

        var updated = await context.Users.SingleAsync();
        passwordHasher.Verify("ReplacementPass2!", updated.PasswordHash).Should().BeTrue();
        updated.PasswordResetTokenHash.Should().BeNull();
        updated.SecurityStamp.Should().NotBe(originalSecurityStamp);
    }

    [Fact]
    public async Task EmailVerification_ActivatesAccountOnlyWithValidToken()
    {
        var dbOptions = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(dbOptions);
        using var unitOfWork = new UnitOfWork(context);
        context.Roles.Add(new Role { Id = Guid.NewGuid(), Name = "User" });
        await context.SaveChangesAsync();

        var emailSender = new FakeEmailSender();
        var registerHandler = new RegisterUserCommandHandler(
            unitOfWork, new PasswordHasher(), emailSender: emailSender);
        await registerHandler.Handle(new RegisterUserCommand
        {
            Email = "verify@test.local",
            Password = "StrongPass1!",
            FirstName = "Verify",
            LastName = "User"
        }, CancellationToken.None);
        (await context.Users.SingleAsync()).EmailConfirmed.Should().BeFalse();

        var token = emailSender.Messages.Single().Body.Split(' ').Last();
        var verifyHandler = new VerifyEmailCommandHandler(unitOfWork);
        (await verifyHandler.Handle(new VerifyEmailCommand { Token = "invalid" }, CancellationToken.None)).Should().BeFalse();
        (await verifyHandler.Handle(new VerifyEmailCommand { Token = token }, CancellationToken.None)).Should().BeTrue();
        (await context.Users.SingleAsync()).EmailConfirmed.Should().BeTrue();
    }

    private sealed class FakeEmailSender : IEmailSender
    {
        public List<(string Recipient, string Subject, string Body)> Messages { get; } = new();

        public Task SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken = default)
        {
            Messages.Add((recipient, subject, body));
            return Task.CompletedTask;
        }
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
