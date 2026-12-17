using Dapper;
using Domain.Common;
using Domain.Errores;
using Domain.Repositories;

namespace Infrastructure.Persistence.Repositories;

public class EmpresaWorldOfficeRepository(WorldOfficeConnectionFactory conexiones) : IEmpresaWorldOfficeRepository
{
    public async Task<Result<int>> GetIdEmpresaByNitAsync(string database, string nit)
    {
        try
        {
            await using var connection = conexiones.CreateConnection(database);
            var id = await connection.QueryFirstOrDefaultAsync<int?>(
                "SELECT IdEmpresa FROM Empresas WHERE Nit = @Nit",
                new { Nit = nit });

            return id is null
                ? Result<int>.Failure(ErroresEmpresa.NoExisteEnWorldOffice.Crear($"NIT {nit} en {database}", "identificacionEmpresa"))
                : Result<int>.Success(id.Value);
        }
        catch (Exception ex)
        {
            return Result<int>.Failure(ErroresGenerales.ErrorBaseDatos.Crear(ex.Message));
        }
    }
}
