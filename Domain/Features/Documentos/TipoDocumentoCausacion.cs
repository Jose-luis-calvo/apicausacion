namespace Domain.Features.Documentos;

/// <summary>
/// Documentos que esta API sabe (o sabrá) crear. Cada uno tendrá su carpeta en Domain/Features,
/// Dtos e Infrastructure/Persistence/Features, y su archivo en Endpoints.
/// </summary>
public enum TipoDocumentoCausacion
{
    FacturaVenta,
    Pedido,
    Cotizacion,
    NotaCredito,
    NotaDebito,
    FacturaCompra,
    NovedadNomina,
    Nomina
}
