namespace Domain.Common;

/// <summary>
/// Acumula errores de validación para devolverlos todos juntos. Todo flujo de creación valida
/// completo ANTES de abrir la transacción; solo escribe si no hubo ningún error.
/// <code>
/// var v = new Validacion();
/// v.Si(string.IsNullOrWhiteSpace(req.Prefijo), ErroresFacturaVenta.PrefijoObligatorio, campo: "prefijo");
/// if (!await repo.PrefijoExisteAsync(...)) v.Agregar(ErroresFacturaVenta.PrefijoNoExiste, req.Prefijo, "prefijo");
/// if (v.TieneErrores) return v.Falla&lt;DocumentoCreado&gt;();
/// </code>
/// </summary>
public sealed class Validacion
{
    private readonly List<Error> _errores = [];

    public IReadOnlyList<Error> Errores => _errores;
    public bool TieneErrores => _errores.Count > 0;

    public Validacion Agregar(CodigoError codigo, string? detalle = null, string? campo = null)
    {
        _errores.Add(codigo.Crear(detalle, campo));
        return this;
    }

    public Validacion Agregar(Error error)
    {
        _errores.Add(error);
        return this;
    }

    /// <summary>Agrega el error si <paramref name="condicionDeFalla"/> es verdadera.</summary>
    public Validacion Si(bool condicionDeFalla, CodigoError codigo, string? detalle = null, string? campo = null) =>
        condicionDeFalla ? Agregar(codigo, detalle, campo) : this;

    /// <summary>Copia los errores de un resultado fallido (por ejemplo, al resolver la empresa).</summary>
    public Validacion Incluir(Result resultado)
    {
        if (resultado.IsFailure) _errores.AddRange(resultado.Errores);
        return this;
    }

    public Result<T> Falla<T>() => Result<T>.Failure(_errores);
    public Result Falla() => Result.Failure(_errores);
}
