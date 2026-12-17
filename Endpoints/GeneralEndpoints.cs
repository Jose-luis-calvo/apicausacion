using ApiCausacion.Extensions;
using Domain.Errores;
using Domain.Features.Empresas;
using Dtos.Empresas;

namespace ApiCausacion.Endpoints;

/// <summary>Endpoints de soporte: salud, catálogo de errores y diagnóstico de empresa.</summary>
public static class GeneralEndpoints
{
    public static IEndpointRouteBuilder MapGeneralEndpoints(this IEndpointRouteBuilder app)
    {
        // Público (sin API key): ¿la API responde y llega a ControlApi?
        app.MapGet("/api/salud", async (IEmpresaContextoService svc) =>
        {
            var empresas = await svc.ContarEmpresasConfiguradasAsync();
            return empresas.IsSuccess
                ? Results.Ok(new { estado = "ok", empresasConfiguradas = empresas.Value })
                : empresas.ToErrorResult();
        })
        .WithTags("General")
        .WithName("Salud");

        // Todos los códigos de error que puede devolver la API.
        app.MapGet("/api/errores", () =>
            Results.Ok(CatalogoErrores.Todos.Select(e => new { codigo = e.Codigo, mensaje = e.Mensaje, tipo = e.Tipo.ToString() })))
        .WithTags("General")
        .WithName("CatalogoErrores");

        // Diagnóstico: a qué base y a qué IdEmpresa de World Office apunta un NIT. Solo lee.
        app.MapGet("/api/empresas/{identificacion}/contexto", async (string identificacion, IEmpresaContextoService svc) =>
        {
            var result = await svc.ResolverAsync(identificacion);
            return result.ToHttpResult(c => new EmpresaContextoDto(c.IdentificacionEmpresa, c.NombreBaseDatos, c.IdEmpresaWorldOffice));
        })
        .WithTags("Empresas")
        .WithName("EmpresaContexto");

        return app;
    }
}
