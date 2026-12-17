namespace ApiCausacion.Security;

public class ApiKeySettings
{
    public string HeaderName { get; set; } = "X-Api-Key";
    public List<string> ValidKeys { get; set; } = [];
    public int MaxRequestsPerMinute { get; set; } = 500;
}
