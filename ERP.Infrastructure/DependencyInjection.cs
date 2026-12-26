using ERP.Application.Abstractions.Persistence;
using ERP.Application.Abstractions.Auditing;
using ERP.Infrastructure.Auditing;
using ERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ERP.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("PostgreSQLConnection")
            ?? configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Connection string 'PostgreSQLConnection' is not configured.");

        services.AddDbContext<InventraDbContext>(options => options.UseNpgsql(connectionString));
        services.TryAddScoped<ICurrentUserService, NullCurrentUserService>();
        services.AddScoped<DbContext>(provider => provider.GetRequiredService<InventraDbContext>());
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        return services;
    }
}