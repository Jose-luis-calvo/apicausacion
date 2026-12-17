namespace Dtos.Common;

/// <summary>Respuesta de todo endpoint de creación que terminó bien.</summary>
public sealed record DocumentoCreadoResponse(
    string TipoDocumento,
    long IdDocumento,
    string? Prefijo,
    long? Numero,
    bool Simulado,
    IReadOnlyList<RegistroAfectadoDto> Registros)
{
    public bool Exito => true;
}
