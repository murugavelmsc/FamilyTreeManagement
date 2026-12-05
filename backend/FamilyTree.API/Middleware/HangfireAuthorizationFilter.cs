using System.Net;
using Hangfire.Dashboard;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace FamilyTree.API.Middleware;

/// <summary>
/// Protects the Hangfire dashboard. Only a signed-in platform Admin may open it.
/// In the Development environment a request from the same machine is also allowed.
/// </summary>
public class HangfireAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();

        if (httpContext.User.Identity?.IsAuthenticated == true && httpContext.User.IsInRole("Admin"))
            return true;

        var environment = httpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
        var remoteAddress = httpContext.Connection.RemoteIpAddress;
        return environment.IsDevelopment() && remoteAddress != null && IPAddress.IsLoopback(remoteAddress);
    }
}
