namespace Domain.Common;

/// <summary>
/// Una fila que el flujo insertó en World Office. Se anota en la unidad de trabajo justo después de
/// cada INSERT, para (1) informarla al cliente, y (2) poder borrarla si la reversión de la
/// transacción no se pudo hacer.
/// </summary>
/// <param name="Tabla">Tabla de World Office (constante del repositorio, nunca un dato del cliente).</param>
/// <param name="ColumnaId">Columna llave de esa tabla.</param>
/// <param name="Id">Valor de la llave insertada.</param>
/// <param name="Descripcion">Para el log y la respuesta: "Encabezado factura FE-123", "Renglón 2"...</param>
public sealed record RegistroAfectado(string Tabla, string ColumnaId, long Id, string? Descripcion = null);
