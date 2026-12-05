using FamilyTree.Application.Interfaces;
using FamilyTree.Application.Handlers.Queries;
using FamilyTree.Domain.Interfaces;
using FamilyTree.Infrastructure.Authentication;
using FamilyTree.Infrastructure.Data;
using FamilyTree.Infrastructure.Repositories;
using FamilyTree.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FamilyTree.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<FamilyTreeDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<DbContext, FamilyTreeDbContext>();
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<IFileScanner, ClamAvFileScanner>();
        services.AddScoped<IFullTextSearchService, SqlServerFullTextSearchService>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IBackgroundJobService, BackgroundJobService>();
        services.AddScoped<IBlobStorageService, BlobStorageService>();
        services.AddSignalR();
        services.AddScoped<INotificationService, EmailNotificationService>();
        services.AddScoped<INotificationService, PushNotificationService>();
        services.AddScoped<INotificationService, SignalRNotificationService>();
        services.AddScoped<IFamilyRealtimeService, SignalRFamilyRealtimeService>();
        services.AddScoped<IFamilyCacheService, RedisFamilyCacheService>();
        services.AddScoped<IFamilyTreeQueryService, FamilyTreeQueryService>();

        return services;
    }
}
