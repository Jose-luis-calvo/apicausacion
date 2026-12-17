using Domain.Common;

namespace Domain.Errores;

/// <summary>EMP: resolución de la empresa (NIT → ControlApi → base de World Office). Aplica a todo documento.</summary>
public static class ErroresEmpresa
{
    public static readonly CodigoError IdentificacionObligatoria =
        new("EMP001", "La identificación de la empresa es obligatoria", TipoError.Validacion);

    public static readonly CodigoError NoConfigurada =
        new("EMP002", "La empresa no está configurada en ControlApi (EmpresaBaseDatos)", TipoError.NoEncontrado);

    public static readonly CodigoError NoExisteEnWorldOffice =
        new("EMP003", "La empresa no existe en su base de World Office", TipoError.ReglaNegocio);
}
