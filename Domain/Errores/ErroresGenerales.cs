using Domain.Common;

namespace Domain.Errores;

/// <summary>GEN: fallas que no dependen del tipo de documento.</summary>
public static class ErroresGenerales
{
    public static readonly CodigoError SolicitudInvalida =
        new("GEN001", "La solicitud está vacía o no tiene el formato esperado", TipoError.Validacion);

    public static readonly CodigoError ErrorInesperado =
        new("GEN002", "Ocurrió un error inesperado; no se guardó nada", TipoError.Interno);

    public static readonly CodigoError ErrorBaseDatos =
        new("GEN003", "Error al consultar o escribir en la base de datos", TipoError.Interno);

    /// <summary>
    /// El caso que nunca debería pasar: falló la reversión automática y también el borrado de
    /// respaldo. El mensaje lleva las tablas e ids que hay que revisar a mano en World Office.
    /// </summary>
    public static readonly CodigoError ReversionIncompleta =
        new("GEN004", "No se pudo reversar por completo; revisar a mano estos registros", TipoError.Interno);

    public static readonly CodigoError SinConexion =
        new("GEN005", "No se pudo abrir la conexión con la base de World Office", TipoError.Interno);
}

/// <summary>AUT: acceso a la API (los devuelve el middleware).</summary>
public static class ErroresAcceso
{
    public static readonly CodigoError ApiKeyRequerida =
        new("AUT001", "API Key requerida", TipoError.Validacion);

    public static readonly CodigoError ApiKeyInvalida =
        new("AUT002", "API Key inválida", TipoError.Validacion);

    public static readonly CodigoError LimiteSolicitudes =
        new("AUT003", "Límite de solicitudes por minuto excedido", TipoError.Validacion);
}
