using System.Net.Mail;
using FamilyTree.Application.Interfaces;
using FamilyTree.Domain.Entities;
using FamilyTree.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FamilyTree.API.Services;

public sealed class InitialAdminProvisioner
{
    private readonly IConfiguration _configuration;
    private readonly FamilyTreeDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<InitialAdminProvisioner> _logger;

    public InitialAdminProvisioner(
        IConfiguration configuration,
        FamilyTreeDbContext context,
        IPasswordHasher passwordHasher,
        ILogger<InitialAdminProvisioner> logger)
    {
        _configuration = configuration;
        _context = context;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task ProvisionAsync(CancellationToken cancellationToken = default)
    {
        var settings = _configuration.GetSection("BootstrapAdmin");
        var email = settings["Email"]?.Trim();
        var password = settings["Password"];
        var firstName = settings["FirstName"]?.Trim();
        var lastName = settings["LastName"]?.Trim();

        if (string.IsNullOrWhiteSpace(email)
            && string.IsNullOrWhiteSpace(password)
            && string.IsNullOrWhiteSpace(firstName)
            && string.IsNullOrWhiteSpace(lastName))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(email)
            || string.IsNullOrWhiteSpace(password)
            || string.IsNullOrWhiteSpace(firstName)
            || string.IsNullOrWhiteSpace(lastName))
        {
            throw new InvalidOperationException(
                "BootstrapAdmin:Email, Password, FirstName, and LastName must all be configured together.");
        }

        if (email.Length > 100
            || !MailAddress.TryCreate(email, out var mailAddress)
            || !string.Equals(mailAddress.Address, email, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("BootstrapAdmin:Email must be a valid email address.");
        }

        if (password.Length < 16)
        {
            throw new InvalidOperationException("BootstrapAdmin:Password must be at least 16 characters long.");
        }

        if (firstName.Length > 50 || lastName.Length > 50)
        {
            throw new InvalidOperationException("BootstrapAdmin first and last names must be at most 50 characters.");
        }

        var adminRole = await _context.Roles
            .FirstOrDefaultAsync(role => role.Name == "Admin", cancellationToken);
        if (adminRole == null)
        {
            throw new InvalidOperationException("The platform Admin role is not configured.");
        }

        var hasExistingAdmin = await _context.UserRoles
            .IgnoreQueryFilters()
            .AnyAsync(userRole => userRole.RoleId == adminRole.Id, cancellationToken);
        if (hasExistingAdmin)
        {
            _logger.LogWarning(
                "BootstrapAdmin settings are present but an Admin assignment already exists. Remove the bootstrap settings.");
            return;
        }

        var normalizedEmail = email.ToLowerInvariant();
        var existingUser = await _context.Users
            .IgnoreQueryFilters()
            .AnyAsync(user => user.Email == normalizedEmail, cancellationToken);
        if (existingUser)
        {
            throw new InvalidOperationException(
                "The configured BootstrapAdmin email is already registered and cannot be promoted automatically.");
        }

        var userRole = await _context.Roles
            .FirstOrDefaultAsync(role => role.Name == "User", cancellationToken);
        if (userRole == null)
        {
            throw new InvalidOperationException("The platform User role is not configured.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = normalizedEmail,
            PasswordHash = _passwordHasher.HashPassword(password),
            FirstName = firstName,
            LastName = lastName,
            IsActive = true,
            EmailConfirmed = true,
            CreatedDate = DateTime.UtcNow
        };
        var now = DateTime.UtcNow;

        _context.Users.Add(user);
        _context.UserRoles.AddRange(
            new UserRole { Id = Guid.NewGuid(), UserId = user.Id, RoleId = adminRole.Id, CreatedDate = now },
            new UserRole { Id = Guid.NewGuid(), UserId = user.Id, RoleId = userRole.Id, CreatedDate = now });
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Initial platform administrator account provisioned.");
    }
}
