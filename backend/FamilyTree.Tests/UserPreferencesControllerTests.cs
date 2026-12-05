using System.Security.Claims;
using FamilyTree.API.Controllers;
using FamilyTree.Domain.Entities;
using FamilyTree.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FamilyTree.Tests;

public sealed class UserPreferencesControllerTests
{
    [Fact]
    public async Task UserCanUpdateOnlyTheirOwnNotificationPreferences()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new FamilyTreeDbContext(options);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "preferences@example.test",
            PasswordHash = "test-hash",
            FirstName = "Preference",
            LastName = "Owner",
            IsActive = true,
            EmailConfirmed = true
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var controller = new UserPreferencesController(context)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())], "test"))
                }
            }
        };

        var update = await controller.UpdateNotificationPreferences(
            new UpdateNotificationPreferencesRequest(false, true, false, true),
            CancellationToken.None);
        Assert.IsType<NoContentResult>(update);

        var get = await controller.GetNotificationPreferences(CancellationToken.None);
        var response = Assert.IsType<OkObjectResult>(get);
        var preferences = Assert.IsType<NotificationPreferencesResponse>(response.Value);
        Assert.False(preferences.EmailNotificationsEnabled);
        Assert.True(preferences.PushNotificationsEnabled);
        Assert.False(preferences.BirthdayRemindersEnabled);
        Assert.True(preferences.AnniversaryRemindersEnabled);
    }
    [Theory]
    [InlineData("ta")]
    [InlineData("hi")]
    [InlineData("en")]
    public async Task UserCanSaveTheirOwnSupportedLanguage(string language)
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new FamilyTreeDbContext(options);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "language@example.test",
            PasswordHash = "test-hash",
            FirstName = "Language",
            LastName = "Owner",
            IsActive = true,
            EmailConfirmed = true
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var controller = new UserPreferencesController(context)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())], "test"))
                }
            }
        };

        var update = await controller.UpdateLanguagePreference(
            new UpdateLanguagePreferenceRequest(language.ToUpperInvariant()),
            CancellationToken.None);
        Assert.IsType<NoContentResult>(update);

        var get = await controller.GetLanguagePreference(CancellationToken.None);
        var response = Assert.IsType<OkObjectResult>(get);
        var preference = Assert.IsType<LanguagePreferenceResponse>(response.Value);
        Assert.Equal(language, preference.Language);
    }

    [Fact]
    public async Task UserCannotSaveUnsupportedLanguage()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new FamilyTreeDbContext(options);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "invalid-language@example.test",
            PasswordHash = "test-hash",
            FirstName = "Invalid",
            LastName = "Language",
            IsActive = true
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var controller = new UserPreferencesController(context)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())], "test"))
                }
            }
        };

        var result = await controller.UpdateLanguagePreference(
            new UpdateLanguagePreferenceRequest("fr"),
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("en", (await context.Users.SingleAsync()).PreferredLanguage);
    }

}
