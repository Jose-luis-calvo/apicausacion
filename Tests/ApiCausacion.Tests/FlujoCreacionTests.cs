using System.Text.Json;
using Dapper;
using Domain.Common;
using Domain.Errores;
using Domain.Features.Documentos;
using Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ApiCausacion.Tests;

/// <summary>
/// Prueba la garantía central de la API: nunca queda una creación parcial.
/// Escribe SOLO en una tabla temporal de tempdb (instancia de World Office), nunca en bases de empresas.
/// Usa las credenciales de appsettings.Development.json.
/// </summary>
public sealed class FlujoCreacionTests : IAsyncLifetime
{
    private const string BaseDatos = "tempdb";
    private readonly string _tabla = $"PruebaCausacion_{Guid.NewGuid():N}";
    private readonly WorldOfficeConnectionFactory _conexiones;
    private readonly FlujoCreacion _flujo;

    public FlujoCreacionTests()
    {
        var settings = LeerSettings();
        _conexiones = new WorldOfficeConnectionFactory(new Monitor(settings));
        var factory = new UnidadTrabajoFactory(_conexiones,
            Options.Create(new CausacionSettings { SimularSiempre = false }),
            NullLogger<UnidadTrabajo>.Instance);
        _flujo = new FlujoCreacion(factory, NullLogger<FlujoCreacion>.Instance);
    }

    public async Task InitializeAsync()
    {
        await using var c = _conexiones.CreateConnection(BaseDatos);
        await c.ExecuteAsync($"CREATE TABLE dbo.[{_tabla}] (Id INT IDENTITY PRIMARY KEY, Texto NVARCHAR(50) NOT NULL)");
    }

    public async Task DisposeAsync()
    {
        await using var c = _conexiones.CreateConnection(BaseDatos);
        await c.ExecuteAsync($"DROP TABLE IF EXISTS dbo.[{_tabla}]");
    }

    [Fact]
    public async Task Falla_de_negocio_despues_de_insertar_reversa_todo_y_devuelve_el_codigo()
    {
        var r = await _flujo.EjecutarAsync(BaseDatos, simular: false, async (uow, _) =>
        {
            await Insertar(uow, "encabezado");
            await Insertar(uow, "renglon 1");
            return Result<DocumentoCreado>.Failure(ErroresFacturaVenta.PrefijoNoExiste.Crear("XX", "prefijo"));
        });

        Assert.True(r.IsFailure);
        Assert.Equal("FV001", r.Error.Codigo);
        Assert.Equal(2, r.Revertidos.Count);
        Assert.Equal(0, await ContarFilas());
    }

    [Fact]
    public async Task Excepcion_a_mitad_de_camino_reversa_todo_con_GEN002()
    {
        var r = await _flujo.EjecutarAsync(BaseDatos, simular: false, async (uow, _) =>
        {
            await Insertar(uow, "encabezado");
            throw new InvalidOperationException("falla simulada");
        });

        Assert.True(r.IsFailure);
        Assert.Equal(ErroresGenerales.ErrorInesperado.Codigo, r.Error.Codigo);
        Assert.Single(r.Revertidos);
        Assert.Equal(0, await ContarFilas());
    }

    [Fact]
    public async Task Si_se_cae_la_conexion_el_respaldo_borra_lo_anotado_sin_dejar_pendientes()
    {
        var r = await _flujo.EjecutarAsync(BaseDatos, simular: false, async (uow, _) =>
        {
            await Insertar(uow, "encabezado");
            uow.Conexion.Close(); // el ROLLBACK fallará; entra la capa de borrado
            return Result<DocumentoCreado>.Failure(ErroresFacturaVenta.TerceroNoExiste.Crear("1"));
        });

        Assert.True(r.IsFailure);
        Assert.Equal("FV002", r.Error.Codigo);
        Assert.DoesNotContain(r.Errores, e => e.Codigo == ErroresGenerales.ReversionIncompleta.Codigo);
        Assert.Equal(0, await ContarFilas());
    }

    [Fact]
    public async Task Simulacion_ejecuta_todo_pero_no_guarda_nada()
    {
        var r = await _flujo.EjecutarAsync(BaseDatos, simular: true, async (uow, _) =>
        {
            var id = await Insertar(uow, "encabezado");
            await Insertar(uow, "renglon 1");
            return Result<DocumentoCreado>.Success(new(TipoDocumentoCausacion.FacturaVenta, id));
        });

        Assert.True(r.IsSuccess);
        Assert.True(r.Value.Simulado);
        Assert.Equal(2, r.Value.Registros.Count);
        Assert.Equal(0, await ContarFilas());
    }

    [Fact]
    public async Task Exito_real_guarda_todo()
    {
        var r = await _flujo.EjecutarAsync(BaseDatos, simular: false, async (uow, _) =>
        {
            var id = await Insertar(uow, "encabezado");
            await Insertar(uow, "renglon 1");
            return Result<DocumentoCreado>.Success(new(TipoDocumentoCausacion.FacturaVenta, id));
        });

        Assert.True(r.IsSuccess);
        Assert.False(r.Value.Simulado);
        Assert.Equal(2, await ContarFilas());
    }

    [Fact]
    public void Catalogo_no_tiene_codigos_repetidos()
    {
        CatalogoErrores.VerificarCodigosUnicos();
        Assert.Contains(CatalogoErrores.Todos, e => e.Codigo == "FV001");
    }

    private async Task<long> Insertar(Domain.Abstractions.IUnidadTrabajo uow, string texto)
    {
        var id = await uow.Conexion.ExecuteScalarAsync<long>(
            $"INSERT INTO dbo.[{_tabla}] (Texto) VALUES (@texto); SELECT CAST(SCOPE_IDENTITY() AS BIGINT)",
            new { texto }, uow.Transaccion);
        uow.RegistrarInsercion(new RegistroAfectado(_tabla, "Id", id, texto));
        return id;
    }

    private async Task<int> ContarFilas()
    {
        await using var c = _conexiones.CreateConnection(BaseDatos);
        return await c.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM dbo.[{_tabla}]");
    }

    private static DatabaseSettings LeerSettings()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "appsettings.Development.json")))
            dir = dir.Parent;
        if (dir is null)
            throw new InvalidOperationException("Falta appsettings.Development.json en la raíz del repo (ver README).");

        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir.FullName, "appsettings.Development.json")));
        var s = doc.RootElement.GetProperty("DatabaseSettings");
        return new DatabaseSettings
        {
            Server = s.GetProperty("Server").GetString()!,
            User = s.GetProperty("User").GetString()!,
            Password = s.GetProperty("Password").GetString()!,
        };
    }

    private sealed class Monitor(DatabaseSettings value) : IOptionsMonitor<DatabaseSettings>
    {
        public DatabaseSettings CurrentValue => value;
        public DatabaseSettings Get(string? name) => value;
        public IDisposable? OnChange(Action<DatabaseSettings, string?> listener) => null;
    }
}
