using System.Data;
using System.Text.RegularExpressions;
using Dapper;
using Domain.Abstractions;
using Domain.Common;
using Domain.Errores;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Persistence;

public sealed class UnidadTrabajoFactory(
    WorldOfficeConnectionFactory conexiones,
    IOptions<CausacionSettings> settings,
    ILogger<UnidadTrabajo> logger) : IUnidadTrabajoFactory
{
    public async Task<IUnidadTrabajo> IniciarAsync(string database, bool simular, CancellationToken cancellationToken = default)
    {
        var conexion = conexiones.CreateConnection(database);
        try
        {
            await conexion.OpenAsync(cancellationToken);
            var transaccion = (SqlTransaction)await conexion.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
            return new UnidadTrabajo(database, simular || settings.Value.SimularSiempre,
                conexion, transaccion, () => conexiones.CreateConnection(database), logger);
        }
        catch
        {
            await conexion.DisposeAsync();
            throw;
        }
    }
}

public sealed partial class UnidadTrabajo : IUnidadTrabajo
{
    private readonly SqlConnection _conexion;
    private readonly SqlTransaction _transaccion;
    private readonly Func<SqlConnection> _nuevaConexion;
    private readonly ILogger _logger;
    private readonly List<RegistroAfectado> _registros = [];
    private readonly List<(string Descripcion, Func<CancellationToken, Task> Deshacer)> _compensaciones = [];
    private bool _terminada;

    internal UnidadTrabajo(string baseDatos, bool simulada, SqlConnection conexion, SqlTransaction transaccion,
        Func<SqlConnection> nuevaConexion, ILogger logger)
    {
        BaseDatos = baseDatos;
        Simulada = simulada;
        _conexion = conexion;
        _transaccion = transaccion;
        _nuevaConexion = nuevaConexion;
        _logger = logger;
    }

    public string BaseDatos { get; }
    public bool Simulada { get; }
    public IDbConnection Conexion => _conexion;
    public IDbTransaction Transaccion => _transaccion;
    public IReadOnlyList<RegistroAfectado> Registros => _registros;

    public void RegistrarInsercion(RegistroAfectado registro)
    {
        if (!IdentificadorValido().IsMatch(registro.Tabla) || !IdentificadorValido().IsMatch(registro.ColumnaId))
            throw new ArgumentException($"Tabla o columna no válida: {registro.Tabla}.{registro.ColumnaId}");
        _registros.Add(registro);
    }

    public void RegistrarCompensacion(string descripcion, Func<CancellationToken, Task> deshacer) =>
        _compensaciones.Add((descripcion, deshacer));

    public async Task<bool> ConfirmarAsync(CancellationToken cancellationToken = default)
    {
        if (_terminada) throw new InvalidOperationException("La unidad de trabajo ya terminó.");

        if (Simulada)
        {
            // Simulación: lo ejecutado se descarta; lo externo también se deshace.
            var errores = await ReversarAsync(cancellationToken);
            if (errores.Count > 0)
                throw new InvalidOperationException(string.Join(" | ", errores.Select(e => e.Mensaje)));
            return false;
        }

        await _transaccion.CommitAsync(cancellationToken);
        _terminada = true;
        return true;
    }

    public async Task<IReadOnlyList<Error>> ReversarAsync(CancellationToken cancellationToken = default)
    {
        if (_terminada) return [];
        _terminada = true;

        var errores = new List<Error>();

        // Capa 2: rollback de la transacción.
        var rollbackOk = true;
        try
        {
            await _transaccion.RollbackAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            rollbackOk = false;
            _logger.LogError(ex, "Falló el ROLLBACK en {Base}; se intenta borrar los registros anotados", BaseDatos);
        }

        // Capa 3: si el rollback falló, borrar uno por uno lo anotado (en orden inverso).
        if (!rollbackOk && _registros.Count > 0)
        {
            var pendientes = await BorrarRegistrosAsync();
            if (pendientes.Count > 0)
                errores.Add(ErroresGenerales.ReversionIncompleta.Crear(
                    string.Join("; ", pendientes.Select(r => $"{BaseDatos}.{r.Tabla}.{r.ColumnaId}={r.Id}"))));
        }

        // Pasos externos a la transacción: siempre se deshacen.
        for (var i = _compensaciones.Count - 1; i >= 0; i--)
        {
            var (descripcion, deshacer) = _compensaciones[i];
            try
            {
                await deshacer(CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "Falló la compensación '{Descripcion}' en {Base}", descripcion, BaseDatos);
                errores.Add(ErroresGenerales.ReversionIncompleta.Crear(descripcion));
            }
        }

        return errores;
    }

    /// <summary>Devuelve los registros que no se pudieron borrar.</summary>
    private async Task<List<RegistroAfectado>> BorrarRegistrosAsync()
    {
        var pendientes = new List<RegistroAfectado>();
        try
        {
            await using var conexion = _nuevaConexion();
            await conexion.OpenAsync();
            for (var i = _registros.Count - 1; i >= 0; i--)
            {
                var r = _registros[i];
                try
                {
                    // Tabla y columna vienen de constantes del código y se validaron en RegistrarInsercion.
                    await conexion.ExecuteAsync($"DELETE FROM [{r.Tabla}] WHERE [{r.ColumnaId}] = @Id", new { r.Id });
                }
                catch (Exception ex)
                {
                    _logger.LogCritical(ex, "No se pudo borrar {Tabla}.{Columna}={Id} en {Base}", r.Tabla, r.ColumnaId, r.Id, BaseDatos);
                    pendientes.Add(r);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "Sin conexión para borrar los registros anotados en {Base}", BaseDatos);
            return [.. _registros];
        }
        return pendientes;
    }

    public async ValueTask DisposeAsync()
    {
        if (!_terminada)
            await ReversarAsync(CancellationToken.None); // salida sin confirmar = reversar
        await _transaccion.DisposeAsync();
        await _conexion.DisposeAsync();
    }

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]{0,127}$")]
    private static partial Regex IdentificadorValido();
}
