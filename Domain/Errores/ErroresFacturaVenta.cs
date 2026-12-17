using Domain.Common;

namespace Domain.Errores;

/// <summary>
/// FV: factura de venta. Se completa al construir el endpoint; los códigos no se reutilizan ni se
/// renumeran una vez publicados (los clientes pueden depender de ellos).
/// </summary>
public static class ErroresFacturaVenta
{
    public static readonly CodigoError PrefijoNoExiste =
        new("FV001", "El prefijo no existe", TipoError.ReglaNegocio);

    public static readonly CodigoError TerceroNoExiste =
        new("FV002", "El tercero no existe", TipoError.ReglaNegocio);
}
