using System.Data;
using Domain.Common;

namespace Domain.Abstractions;

/// <summary>
/// Una transacción sobre la base de World Office de una empresa. Todo lo que escribe un documento
/// (encabezado, renglones, impuestos, consecutivo...) va dentro de la misma unidad: o queda todo o
/// no queda nada. No se usa directamente desde los servicios: se usa a través de FlujoCreacion,
/// que se encarga de confirmar o reversar.
///
/// Tres capas de protección contra creaciones parciales:
/// 1. Validar todo antes de abrir la unidad (Validacion).
/// 2. Transacción SQL: ante cualquier falla se hace ROLLBACK.
/// 3. Si el ROLLBACK falla (p. ej. se cayó la conexión), se borran en orden inverso las filas
///    anotadas con RegistrarInsercion y se ejecutan las compensaciones registradas.
/// </summary>
public interface IUnidadTrabajo : IAsyncDisposable
{
    string BaseDatos { get; }

    /// <summary>
    /// true: todo se ejecuta igual (validaciones, consecutivos, inserts) pero al final se reversa.
    /// Sirve para probar contra la base real sin dejar rastro.
    /// </summary>
    bool Simulada { get; }

    IDbConnection Conexion { get; }
    IDbTransaction Transaccion { get; }

    /// <summary>Filas insertadas hasta ahora, en orden.</summary>
    IReadOnlyList<RegistroAfectado> Registros { get; }

    /// <summary>
    /// Anotar cada fila apenas se inserta (obligatorio en todo repositorio que escriba).
    /// </summary>
    void RegistrarInsercion(RegistroAfectado registro);

    /// <summary>
    /// Para pasos que quedan FUERA de la transacción SQL (otra base, un archivo, un servicio
    /// externo): cómo deshacerlos. Se ejecutan en orden inverso si el flujo falla.
    /// </summary>
    void RegistrarCompensacion(string descripcion, Func<CancellationToken, Task> deshacer);

    /// <summary>Guarda (o reversa, si es simulada). Devuelve true si quedó guardado.</summary>
    Task<bool> ConfirmarAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Reversa todo. Devuelve los errores de la reversión (vacío si quedó limpia); si no está vacío,
    /// hay que revisar a mano los registros que lista.
    /// </summary>
    Task<IReadOnlyList<Error>> ReversarAsync(CancellationToken cancellationToken = default);
}

public interface IUnidadTrabajoFactory
{
    /// <param name="database">Base de World Office (EmpresaContexto.NombreBaseDatos).</param>
    /// <param name="simular">Pedido por el cliente. La configuración Causacion:SimularSiempre lo fuerza a true.</param>
    Task<IUnidadTrabajo> IniciarAsync(string database, bool simular, CancellationToken cancellationToken = default);
}
