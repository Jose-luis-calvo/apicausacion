namespace Domain.Entities;

/// <summary>
/// Todo lo que un endpoint de creación necesita saber de la empresa antes de escribir:
/// en qué base de World Office está y con qué IdEmpresa aparece allí.
/// </summary>
public sealed record EmpresaContexto(
    string IdentificacionEmpresa,
    string NombreBaseDatos,
    int IdEmpresaWorldOffice);
