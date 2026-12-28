using API.Data;
using API.Helpers;
using API.Interfaces;
using API.Services;
using API.SignalR;
using Microsoft.EntityFrameworkCore;

namespace API.Extensions;
public static class ApplicationServiceExtension
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration config) 
    {
        services.AddSingleton<PresenceTracker>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<LogUserActivity>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<Duels>();
        services.AddScoped<Friends>();
        services.AddSingleton<EmailSender>();
        services.AddHostedService<Ratings>();
        services.AddSingleton<JudgeQueue>();
        services.AddHostedService(provider => provider.GetRequiredService<JudgeQueue>());
        services.AddDbContext<DataContext>(options => {
            options.UseSqlite(config.GetConnectionString("DefaultConnection"));
        });
        services.AddSignalR();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(RateLimits.Submissions, RateLimits.ForSubmissions);
            options.AddPolicy(RateLimits.Invitations, RateLimits.ForInvitations);
            options.AddPolicy(RateLimits.Emails, RateLimits.ForEmails);
        });
        return services;
    }
}