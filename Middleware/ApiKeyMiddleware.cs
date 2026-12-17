using ApiCausacion.Security;
using Domain.Common;
using Domain.Errores;
using Dtos.Common;
using Microsoft.Extensions.Options;

namespace ApiCausacion.Middleware;

public class ApiKeyMiddleware(RequestDelegate next, IOptions<ApiKeySettings> settings)
{
    private readonly ApiKeySettings _settings = settings.Value;

    public async Task InvokeAsync(HttpContext context)
    {
        if (HttpMethods.IsOptions(context.Request.Method))
        {
            context.Response.StatusCode = StatusCodes.Status200OK;
            await context.Response.CompleteAsync();
            return;
        }

        // Rutas públicas: documento OpenAPI y chequeo de salud.
        if (context.Request.Path.StartsWithSegments("/openapi", StringComparison.OrdinalIgnoreCase) ||
            context.Request.Path.StartsWithSegments("/api/salud", StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue(_settings.HeaderName, out var providedKey))
        {
            await Rechazar(context, ErroresAcceso.ApiKeyRequerida.Crear($"header {_settings.HeaderName}"));
            return;
        }

        if (!_settings.ValidKeys.Contains(providedKey.ToString()))
        {
            await Rechazar(context, ErroresAcceso.ApiKeyInvalida.Crear());
            return;
        }

        // El rate limiter usa la key validada como partición.
        context.Items["ApiKey"] = providedKey.ToString();
        await next(context);
    }

    private static async Task Rechazar(HttpContext context, Error error)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await context.Response.WriteAsJsonAsync(new RespuestaError([new ErrorDto(error.Codigo, error.Mensaje)]));
    }
}
