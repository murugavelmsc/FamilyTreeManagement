using FamilyTree.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FamilyTree.Infrastructure.Services;

public sealed class EmailNotificationService : INotificationService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailNotificationService> _logger;

    public EmailNotificationService(IConfiguration configuration, ILogger<EmailNotificationService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public string Channel => "email";

    public Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        var enabled = _configuration.GetValue<bool>("Notifications:Email:Enabled");
        if (enabled)
            _logger.LogInformation("Email notification queued for user {UserId}: {Title}", message.UserId, message.Title);
        else
            _logger.LogDebug("Email notification skipped because Notifications:Email:Enabled is false.");
        return Task.CompletedTask;
    }
}

public sealed class PushNotificationService : INotificationService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<PushNotificationService> _logger;

    public PushNotificationService(IConfiguration configuration, ILogger<PushNotificationService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public string Channel => "push";

    public Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        var enabled = _configuration.GetValue<bool>("Notifications:Push:Enabled");
        if (enabled)
            _logger.LogInformation("Push notification queued for user {UserId}: {Title}", message.UserId, message.Title);
        else
            _logger.LogDebug("Push notification skipped because Notifications:Push:Enabled is false.");
        return Task.CompletedTask;
    }
}

public sealed class NotificationHub : Hub
{
    public Task JoinFamily(Guid familyId) => Groups.AddToGroupAsync(Context.ConnectionId, FamilyGroup(familyId));

    public Task LeaveFamily(Guid familyId) => Groups.RemoveFromGroupAsync(Context.ConnectionId, FamilyGroup(familyId));

    public static string FamilyGroup(Guid familyId) => $"family:{familyId}";
}

public sealed class SignalRFamilyRealtimeService : IFamilyRealtimeService
{
    private readonly IHubContext<NotificationHub> _hubContext;

    public SignalRFamilyRealtimeService(IHubContext<NotificationHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task PublishAsync(FamilyRealtimeEvent realtimeEvent, CancellationToken cancellationToken = default) =>
        _hubContext.Clients.Group(NotificationHub.FamilyGroup(realtimeEvent.FamilyId))
            .SendAsync("familyEvent", realtimeEvent, cancellationToken);
}

public sealed class SignalRNotificationService : INotificationService
{
    private readonly IHubContext<NotificationHub> _hubContext;

    public SignalRNotificationService(IHubContext<NotificationHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public string Channel => "signalr";

    public async Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        if (!message.UserId.HasValue) return;
        await _hubContext.Clients.User(message.UserId.Value.ToString()).SendAsync("notification", message, cancellationToken);
    }
}
