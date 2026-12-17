using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace Infrastructure.Persistence;

/// <summary>Conexiones a la instancia de ControlApi (.\MANAGEMENTAPI).</summary>
public sealed class ControlConnectionFactory(IOptionsMonitor<DatabaseSettings> settings)
{
    private readonly DatabaseSettings _settings = settings.Get(DatabaseSettings.Control);

    public string ControlDatabase => _settings.ControlDatabase;

    public SqlConnection CreateConnection() =>
        new(ConnectionStrings.Build(_settings, _settings.ControlDatabase));
}

/// <summary>Conexiones a la instancia de World Office (.\WORLDOFFICE22), una base por empresa.</summary>
public sealed class WorldOfficeConnectionFactory(IOptionsMonitor<DatabaseSettings> settings)
{
    private readonly DatabaseSettings _settings = settings.Get(DatabaseSettings.Principal);

    public SqlConnection CreateConnection(string database) =>
        new(ConnectionStrings.Build(_settings, database));
}

internal static class ConnectionStrings
{
    public static string Build(DatabaseSettings s, string database) =>
        new SqlConnectionStringBuilder
        {
            DataSource = s.Server,
            UserID = s.User,
            Password = s.Password,
            InitialCatalog = database,
            TrustServerCertificate = true,
            ApplicationName = "ApiCausacion",
        }.ConnectionString;
}
