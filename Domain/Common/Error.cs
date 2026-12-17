namespace Domain.Common;

/// <summary>
/// Tipo de falla. Decide el estado HTTP (ver ResultExtensions en el proyecto web):
/// Validacion 400 · NoEncontrado 404 · Conflicto 409 · ReglaNegocio 422 · Interno 500.
/// </summary>
public enum TipoError
{
    Validacion,
    NoEncontrado,
    Conflicto,
    ReglaNegocio,
    Interno
}

/// <summary>
/// Definición de un error del catálogo: código fijo (FV001, EMP002...), texto base y tipo.
/// Se declaran como campos estáticos en Domain/Errores; nunca se crean sueltos en el código.
/// </summary>
public sealed record CodigoError(string Codigo, string Mensaje, TipoError Tipo)
{
    /// <summary>Error de este código. <paramref name="detalle"/> se agrega al mensaje (el valor que falló).</summary>
    public Error Crear(string? detalle = null, string? campo = null) =>
        new(Codigo,
            string.IsNullOrWhiteSpace(detalle) ? Mensaje : $"{Mensaje}: {detalle}",
            Tipo,
            campo);
}

/// <summary>Un error concreto que se devuelve al cliente.</summary>
public sealed record Error(string Codigo, string Mensaje, TipoError Tipo, string? Campo = null)
{
    public static readonly Error None = new(string.Empty, string.Empty, TipoError.Interno);
}
