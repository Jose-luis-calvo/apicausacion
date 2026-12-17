using System.Threading.RateLimiting;
using ApiCausacion.Endpoints;
using ApiCausacion.Middleware;
using ApiCausacion.Security;
using Domain;
using Domain.Errores;
using Dtos.Common;
using Infrastructure;
using Microsoft.AspNetCore.Diagnostics;

// Si dos errores comparten código, la API no arranca.
CatalogoErrores.VerificarCodigosUnicos();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

builder.Services.Configure<ApiKeySettings>(builder.Configuration.GetSection("ApiKeySettings"));
builder.Services.AddDomain();
builder.Services.AddInfrastructure(builder.Configuration);

var maxRequests = builder.Configuration.GetValue("ApiKeySettings:MaxRequestsPerMinute", 500);
builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(context.Items["ApiKey"]?.ToString() ?? string.Empty, _ =>
            new FixedWindowRateLimiterOptions
            {
                PermitLimit = maxRequests,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));

    options.OnRejected = async (context, cancellationToken) =>
    {
        var error = ErroresAcceso.LimiteSolicitudes.Crear($"máximo {maxRequests} por minuto");
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.HttpContext.Response.Headers.RetryAfter = "60";
        await context.HttpContext.Response.WriteAsJsonAsync(
            new RespuestaError([new ErrorDto(error.Codigo, error.Mensaje)]), cancellationToken);
    };
});

var app = builder.Build();

// Cualquier excepción no controlada sale con el mismo formato de error (GEN002).
app.UseExceptionHandler(handler => handler.Run(async context =>
{
    var ex = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    app.Logger.LogError(ex, "Error no controlado en {Ruta}", context.Request.Path);
    var error = ErroresGenerales.ErrorInesperado.Crear(app.Environment.IsDevelopment() ? ex?.Message : null);
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(new RespuestaError([new ErrorDto(error.Codigo, error.Mensaje)]));
}));

app.UseCors();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

// Primero la API key y luego el límite: así el límite se cuenta por key (en ApiContabilidad
// el orden está al revés y todas las keys comparten el mismo contador).
app.UseMiddleware<ApiKeyMiddleware>();
app.UseRateLimiter();

app.MapGeneralEndpoints();
// Documentos (uno por archivo en Endpoints/):
// app.MapFacturasVentaEndpoints();

app.Run();
