using Domain.Common;
using Domain.Entities;

namespace Domain.Features.Empresas;

public interface IEmpresaContextoService
{
    /// <summary>
    /// NIT → base de World Office (ControlApi) → IdEmpresa dentro de esa base.
    /// Es el primer paso de todo endpoint de creación.
    /// </summary>
    Task<Result<EmpresaContexto>> ResolverAsync(string identificacionEmpresa);

    Task<Result<int>> ContarEmpresasConfiguradasAsync();
}
