using Dapper;
using Domain.Common;
using Domain.Entities;
using Domain.Errores;
using Domain.Repositories;

namespace Infrastructure.Persistence.Repositories;

public class EmpresaBaseDatosRepository(ControlConnectionFactory conexiones) : IEmpresaBaseDatosRepository
{
    public async Task<Result<EmpresaBaseDatos>> GetByIdentificacionAsync(string identificacionEmpresa)
    {
        try
        {
            await using var connection = conexiones.CreateConnection();
            var row = await connection.QuerySingleOrDefaultAsync<EmpresaBaseDatos>(
                @"SELECT Id, IdentificacionEmpresa, NombreBaseDatos
                  FROM EmpresaBaseDatos
                  WHERE IdentificacionEmpresa = @IdentificacionEmpresa",
                new { IdentificacionEmpresa = identificacionEmpresa });

            return row is null
                ? Result<EmpresaBaseDatos>.Failure(
                    ErroresEmpresa.NoConfigurada.Crear(identificacionEmpresa, "identificacionEmpresa"))
                : Result<EmpresaBaseDatos>.Success(row);
        }
        catch (Exception ex)
        {
            return Result<EmpresaBaseDatos>.Failure(ErroresGenerales.ErrorBaseDatos.Crear(ex.Message));
        }
    }

    public async Task<Result<int>> ContarAsync()
    {
        try
        {
            await using var connection = conexiones.CreateConnection();
            return Result<int>.Success(await connection.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM EmpresaBaseDatos"));
        }
        catch (Exception ex)
        {
            return Result<int>.Failure(ErroresGenerales.ErrorBaseDatos.Crear(ex.Message));
        }
    }
}
