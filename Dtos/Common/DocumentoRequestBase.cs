namespace Dtos.Common;

/// <summary>Campos que llevan todas las solicitudes de creación. Cada documento hereda de aquí.</summary>
public abstract record DocumentoRequestBase
{
    /// <summary>NIT de la empresa (como está en ControlApi.EmpresaBaseDatos).</summary>
    public string IdentificacionEmpresa { get; init; } = string.Empty;

    /// <summary>true: ejecuta todo y reversa al final, para probar sin guardar.</summary>
    public bool Simular { get; init; }
}
