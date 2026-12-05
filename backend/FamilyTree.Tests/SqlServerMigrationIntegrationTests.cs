using FamilyTree.Domain.Entities;
using FamilyTree.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Testcontainers.MsSql;
using Xunit;

namespace FamilyTree.Tests;

public sealed class SqlServerMigrationIntegrationTests
{
    [Fact]
    [Trait("Category", "Integration")]
    public async Task SqlServerMigrations_CreateSecurityAndDocumentSchema()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("RUN_SQLSERVER_INTEGRATION_TESTS"), "true", StringComparison.OrdinalIgnoreCase))
            return;

        await using var sqlServer = new MsSqlBuilder()
            .WithPassword("FamilyTree_Test_Only!2026")
            .Build();
        await sqlServer.StartAsync();

        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseSqlServer(sqlServer.GetConnectionString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        await context.Database.MigrateAsync();

        var applied = await context.Database.GetAppliedMigrationsAsync();
        Assert.Contains(applied, migration => migration.Contains("AddAccountLockout", StringComparison.Ordinal));
        Assert.Contains(applied, migration => migration.Contains("AddEmailVerificationAndPasswordReset", StringComparison.Ordinal));
        Assert.Contains(applied, migration => migration.Contains("AddNotificationPreferences", StringComparison.Ordinal));
        Assert.Contains(applied, migration => migration.Contains("AddPersonFullTextSearch", StringComparison.Ordinal));

        var columns = await context.Database.SqlQueryRaw<string>(
            "SELECT COLUMN_NAME AS Value FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Users'")
            .ToListAsync();
        Assert.Contains("EmailConfirmed", columns);
        Assert.Contains("FailedLoginAttempts", columns);
        Assert.Contains("LockoutEnd", columns);
        Assert.Contains("PasswordResetTokenHash", columns);
        Assert.Contains("BirthdayRemindersEnabled", columns);

        context.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            Email = "sql-integration@example.test",
            PasswordHash = "not-a-real-password-hash",
            FirstName = "SQL",
            LastName = "Integration",
            IsActive = true,
            EmailConfirmed = true
        });
        await context.SaveChangesAsync();
        Assert.Equal(1, await context.Users.CountAsync(user => user.Email == "sql-integration@example.test"));
    }
}
