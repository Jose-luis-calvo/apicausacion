using Domain.Abstractions;
using Domain.Repositories;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

public static class DependencyInjection
{
    /// <summary>Conexiones, unidad de trabajo y repositorios. Cada documento nuevo registra aquí su repositorio.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DatabaseSettings>(DatabaseSettings.Principal, configuration.GetSection("DatabaseSettings"));
        services.Configure<DatabaseSettings>(DatabaseSettings.Control, configuration.GetSection("DatabaseControlSettings"));
        services.Configure<CausacionSettings>(configuration.GetSection(CausacionSettings.SectionName));

        services.AddSingleton<ControlConnectionFactory>();
        services.AddSingleton<WorldOfficeConnectionFactory>();
        services.AddScoped<IUnidadTrabajoFactory, UnidadTrabajoFactory>();

        services.AddScoped<IEmpresaBaseDatosRepository, EmpresaBaseDatosRepository>();
        services.AddScoped<IEmpresaWorldOfficeRepository, EmpresaWorldOfficeRepository>();

        // Documentos (se agregan uno por uno):
        // services.AddScoped<IFacturasVentaRepository, FacturasVentaRepository>();

        return services;
    }
}
