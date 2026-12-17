using Domain.Common;

namespace Domain.Features.Documentos;

/// <summary>Lo que devuelve todo flujo de creación cuando termina bien.</summary>
public sealed record DocumentoCreado(
    TipoDocumentoCausacion Tipo,
    long IdDocumento,
    string? Prefijo = null,
    long? Numero = null)
{
    /// <summary>true si se ejecutó en modo simulación (nada quedó guardado). Lo llena FlujoCreacion.</summary>
    public bool Simulado { get; init; }

    /// <summary>Filas insertadas (o que se habrían insertado, si es simulado). Lo llena FlujoCreacion.</summary>
    public IReadOnlyList<RegistroAfectado> Registros { get; init; } = [];
}
