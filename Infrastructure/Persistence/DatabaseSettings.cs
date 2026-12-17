namespace Infrastructure.Persistence;

/// <summary>
/// Mismas secciones que ApiContabilidad:
/// "DatabaseSettings" (instancia de World Office) y "DatabaseControlSettings" (ControlApi).
/// </summary>
public class DatabaseSettings
{
    public const string Principal = "Principal";
    public const string Control = "Control";

    public string Server { get; set; } = string.Empty;
    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ControlDatabase { get; set; } = string.Empty;
}

/// <summary>Sección "Causacion": comportamiento de la creación de documentos.</summary>
public class CausacionSettings
{
    public const string SectionName = "Causacion";

    /// <summary>
    /// true: toda creación se ejecuta y se reversa al final, sin importar lo que pida el cliente.
    /// Debe estar en true en Development (pruebas locales contra bases reales).
    /// </summary>
    public bool SimularSiempre { get; set; }

    /// <summary>Segundos máximos de cada comando SQL dentro de una creación.</summary>
    public int TimeoutComandoSegundos { get; set; } = 120;
}
