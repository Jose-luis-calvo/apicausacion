using Domain.Common;

namespace Domain.Repositories;

/// <summary>Datos de la empresa dentro de su propia base de World Office.</summary>
public interface IEmpresaWorldOfficeRepository
{
    Task<Result<int>> GetIdEmpresaByNitAsync(string database, string nit);
}
