using Domain.Abstractions;
using Domain.Common;
using Domain.Errores;
using Microsoft.Extensions.Logging;

namespace Domain.Features.Documentos;

/// <summary>
/// Envuelve la parte de ESCRITURA de cualquier documento. Garantiza que nunca quede una creación
/// parcial: abre la transacción, ejecuta los pasos, y confirma solo si todos salieron bien. Ante un
/// error de negocio, una excepción o una falla al confirmar, reversa todo y devuelve los errores
/// junto con la lista de registros que se reversaron.
///
/// Patrón de un servicio de documento:
/// <code>
/// // 1) Resolver empresa y VALIDAR TODO (sin escribir). Si hay errores, devolverlos todos.
/// var v = new Validacion();
/// ...
/// if (v.TieneErrores) return v.Falla&lt;DocumentoCreado&gt;();
///
/// // 2) Escribir dentro del flujo.
/// return await _flujo.EjecutarAsync(contexto.NombreBaseDatos, request.Simular, async (uow, ct) =>
/// {
///     var id = await _repo.InsertarEncabezadoAsync(uow, ...);   // el repo llama uow.RegistrarInsercion
///     var renglones = await _repo.InsertarRenglonesAsync(uow, id, ...);
///     if (renglones.IsFailure) return Result&lt;DocumentoCreado&gt;.From(renglones);
///     return Result&lt;DocumentoCreado&gt;.Success(new(TipoDocumentoCausacion.FacturaVenta, id, prefijo, numero));
/// });
/// </code>
/// </summary>
public sealed class FlujoCreacion(IUnidadTrabajoFactory unidades, ILogger<FlujoCreacion> logger)
{
    public async Task<Result<DocumentoCreado>> EjecutarAsync(
        string database,
        bool simular,
        Func<IUnidadTrabajo, CancellationToken, Task<Result<DocumentoCreado>>> escribir,
        CancellationToken cancellationToken = default)
    {
        IUnidadTrabajo uow;
        try
        {
            uow = await unidades.IniciarAsync(database, simular, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo abrir la transacción en {Base}", database);
            return Result<DocumentoCreado>.Failure(ErroresGenerales.SinConexion.Crear(ex.Message));
        }

        await using (uow)
        {
            Result<DocumentoCreado> resultado;
            try
            {
                resultado = await escribir(uow, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Excepción creando documento en {Base}; se reversa", database);
                resultado = Result<DocumentoCreado>.Failure(ErroresGenerales.ErrorInesperado.Crear(ex.Message));
            }

            if (resultado.IsFailure)
                return await ReversarAsync(uow, resultado.Errores);

            try
            {
                var guardado = await uow.ConfirmarAsync(cancellationToken);
                return Result<DocumentoCreado>.Success(resultado.Value with
                {
                    Simulado = !guardado,
                    Registros = [.. uow.Registros]
                });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Falló la confirmación en {Base}; se reversa", database);
                return await ReversarAsync(uow,
                    [ErroresGenerales.ErrorInesperado.Crear($"al confirmar la transacción: {ex.Message}")]);
            }
        }
    }

    private async Task<Result<DocumentoCreado>> ReversarAsync(IUnidadTrabajo uow, IEnumerable<Error> errores)
    {
        // La reversión no se cancela aunque el cliente se haya desconectado.
        var erroresReversion = await uow.ReversarAsync(CancellationToken.None);

        if (erroresReversion.Count > 0)
            logger.LogCritical("Reversión incompleta en {Base}. Registros: {Registros}",
                uow.BaseDatos, string.Join("; ", uow.Registros.Select(r => $"{r.Tabla}.{r.ColumnaId}={r.Id}")));
        else if (uow.Registros.Count > 0)
            logger.LogWarning("Se reversaron {Cantidad} registros en {Base}", uow.Registros.Count, uow.BaseDatos);

        return Result<DocumentoCreado>.Failure(errores.Concat(erroresReversion), uow.Registros);
    }
}
