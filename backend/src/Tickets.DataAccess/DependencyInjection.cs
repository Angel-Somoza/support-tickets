using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Tickets.DataAccess.Repositories;

namespace Tickets.DataAccess;

public static class DependencyInjection
{
    private const string ReportsDatabaseName = "bd_reportes_tickets";

    public static IServiceCollection AddDataAccess(this IServiceCollection services, IConfiguration configuration)
    {
        var coreConnectionString = configuration.GetConnectionString("Core");
        if (string.IsNullOrWhiteSpace(coreConnectionString))
        {
            throw new InvalidOperationException(
                "Falta la cadena de conexion 'ConnectionStrings:Core'. Configurela con user-secrets o variables de entorno.");
        }

        var reportsConnectionString = configuration.GetConnectionString("Reports");
        if (string.IsNullOrWhiteSpace(reportsConnectionString))
        {
            reportsConnectionString = new NpgsqlConnectionStringBuilder(coreConnectionString)
            {
                Database = ReportsDatabaseName
            }.ConnectionString;
        }

        services.AddSingleton(NpgsqlDataSource.Create(coreConnectionString));
        services.AddKeyedSingleton<NpgsqlDataSource>(DataSourceKeys.Reports, NpgsqlDataSource.Create(reportsConnectionString));
        services.AddScoped<IUserAuthRepository, UserAuthRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserManagementRepository, UserManagementRepository>();
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<ITicketQueryRepository, TicketQueryRepository>();
        services.AddScoped<ITicketEditRepository, TicketEditRepository>();
        services.AddScoped<ITicketAssignmentRepository, TicketAssignmentRepository>();
        services.AddScoped<ITechnicianRepository, TechnicianRepository>();
        services.AddScoped<IStatusRepository, StatusRepository>();
        services.AddScoped<ITicketStatusChangeRepository, TicketStatusChangeRepository>();
        services.AddScoped<ITicketHistoryRepository, TicketHistoryRepository>();

        return services;
    }
}