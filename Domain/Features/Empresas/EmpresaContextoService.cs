using Domain.Common;
using Domain.Entities;
using Domain.Errores;
using Domain.Repositories;

namespace Domain.Features.Empresas;

public class EmpresaContextoService(
    IEmpresaBaseDatosRepository empresaBaseDatosRepository,
    IEmpresaWorldOfficeRepository empresaWorldOfficeRepository) : IEmpresaContextoService
{
    public async Task<Result<EmpresaContexto>> ResolverAsync(string identificacionEmpresa)
    {
        var nit = identificacionEmpresa?.Trim() ?? string.Empty;
        if (nit.Length == 0)
            return Result<EmpresaContexto>.Failure(
                ErroresEmpresa.IdentificacionObligatoria.Crear(campo: "identificacionEmpresa"));

        var empresa = await empresaBaseDatosRepository.GetByIdentificacionAsync(nit);
        if (empresa.IsFailure)
            return Result<EmpresaContexto>.From(empresa);

        var database = empresa.Value.NombreBaseDatos;
        var idEmpresa = await empresaWorldOfficeRepository.GetIdEmpresaByNitAsync(database, nit);
        if (idEmpresa.IsFailure)
            return Result<EmpresaContexto>.From(idEmpresa);

        return Result<EmpresaContexto>.Success(new EmpresaContexto(nit, database, idEmpresa.Value));
    }

    public Task<Result<int>> ContarEmpresasConfiguradasAsync() =>
        empresaBaseDatosRepository.ContarAsync();
}
