using Hangfire.Dashboard;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace FamilyTree.API.Middleware;

public class HangfireAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();

        // Allow in development, require authentication in production
        return httpContext.User.Identity?.IsAuthenticated == true 
            || httpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
    }
}