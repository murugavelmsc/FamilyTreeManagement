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
}
