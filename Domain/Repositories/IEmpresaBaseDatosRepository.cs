using Domain.Common;
using Domain.Entities;

namespace Domain.Repositories;

/// <summary>
/// Lectura de ControlApi.EmpresaBaseDatos. Esta API solo la lee: el alta y edición de empresas
/// sigue siendo responsabilidad de ApiContabilidad.
/// </summary>
public interface IEmpresaBaseDatosRepository
{
    Task<Result<EmpresaBaseDatos>> GetByIdentificacionAsync(string identificacionEmpresa);
    Task<Result<int>> ContarAsync();
}
