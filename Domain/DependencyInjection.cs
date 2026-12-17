using Domain.Features.Documentos;
using Domain.Features.Empresas;
using Microsoft.Extensions.DependencyInjection;

namespace Domain;

public static class DependencyInjection
{
    /// <summary>Servicios de negocio. Cada documento nuevo registra aquí su servicio.</summary>
    public static IServiceCollection AddDomain(this IServiceCollection services)
    {
        services.AddScoped<IEmpresaContextoService, EmpresaContextoService>();
        services.AddScoped<FlujoCreacion>();

        // Documentos (se agregan uno por uno):
        // services.AddScoped<IFacturasVentaService, FacturasVentaService>();

        return services;
    }
}
