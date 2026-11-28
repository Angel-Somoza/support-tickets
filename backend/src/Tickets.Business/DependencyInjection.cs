using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tickets.Business.Models;
using Tickets.Business.Security;
using Tickets.Business.Services;

namespace Tickets.Business;

public static class DependencyInjection
{
    public static IServiceCollection AddBusiness(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
        if (jwt.Key.Length < JwtOptions.MinKeyLength)
        {
            throw new InvalidOperationException(
                $"Falta 'Jwt:Key' o es muy corta (minimo {JwtOptions.MinKeyLength} caracteres). Configurela con user-secrets o variables de entorno.");
        }

        services.AddSingleton(jwt);
        services.AddSingleton(configuration.GetSection("Auth").Get<AuthOptions>() ?? new AuthOptions());
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IPasswordVerifier, BCryptPasswordVerifier>();
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddScoped<AuthService>();
        services.AddScoped<UserService>();
        services.AddScoped<UserManagementService>();
        services.AddScoped<TicketService>();
        services.AddScoped<TicketQueryService>();
        services.AddScoped<TicketEditService>();
        services.AddScoped<TicketAssignmentService>();
        services.AddScoped<TicketStatusService>();
        services.AddScoped<TicketHistoryService>();

        return services;
    }
}