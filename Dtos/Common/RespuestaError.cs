namespace Dtos.Common;

/// <summary>
/// Forma ÚNICA de toda respuesta fallida de la API (validación, negocio, acceso o error interno).
/// <code>
/// {
///   "exito": false,
///   "errores": [ { "codigo": "FV001", "mensaje": "El prefijo no existe: FE", "campo": "prefijo" } ],
///   "revertido": false,
///   "registrosRevertidos": []
/// }
/// </code>
/// </summary>
public sealed record RespuestaError(
    IReadOnlyList<ErrorDto> Errores,
    bool Revertido = false,
    IReadOnlyList<RegistroAfectadoDto>? RegistrosRevertidos = null)
{
    public bool Exito => false;
}

public sealed record ErrorDto(string Codigo, string Mensaje, string? Campo = null);

public sealed record RegistroAfectadoDto(string Tabla, long Id, string? Descripcion = null);
