using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Tickets.DataAccess.Repositories;

namespace Tickets.DataAccess;

public static class DependencyInjection
{
    public static IServiceCollection AddDataAccess(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Core");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Falta la cadena de conexion 'ConnectionStrings:Core'. Configurela con user-secrets o variables de entorno.");
        }

        services.AddSingleton(NpgsqlDataSource.Create(connectionString));
        services.AddScoped<IUserAuthRepository, UserAuthRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserManagementRepository, UserManagementRepository>();

        return services;
    }
}