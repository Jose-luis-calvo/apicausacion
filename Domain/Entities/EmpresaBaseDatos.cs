namespace Domain.Entities;

/// <summary>Fila de ControlApi.EmpresaBaseDatos: qué base de World Office corresponde a cada NIT.</summary>
public class EmpresaBaseDatos
{
    public int Id { get; set; }
    public string IdentificacionEmpresa { get; set; } = string.Empty;
    public string NombreBaseDatos { get; set; } = string.Empty;
}
