# ApiCausacion

API para **crear documentos en World Office**: facturas de venta, pedidos, cotizaciones, notas, facturas de compra, novedades y nómina.
Comparte arquitectura y bases con ApiContabilidad (que solo consulta): .NET 10 minimal API + Dapper, `ControlApi.EmpresaBaseDatos` para resolver NIT → base de World Office.

## Proyectos

| Proyecto | Qué tiene |
|---|---|
| `ApiCausacion` (raíz) | `Program.cs`, `Endpoints/` (un archivo por documento), middleware de API key, `ResultExtensions` (Result → HTTP) |
| `Domain` | Reglas: `Common/` (Error, Result, Validacion), `Errores/` (catálogo de códigos), `Features/<Documento>/` (servicios), `Abstractions/IUnidadTrabajo` |
| `Dtos` | Lo que entra y sale por HTTP (`Common/RespuestaError`, `DocumentoCreadoResponse`, `DocumentoRequestBase`) |
| `Infrastructure` | Conexiones, `UnidadTrabajo` (transacción), repositorios Dapper y sus consultas SQL |
| `Tests/ApiCausacion.Tests` | Pruebas; las de reversión escriben solo en `tempdb` |

## Reglas para todo documento

1. **Todo error tiene código.** Se declara una sola vez en `Domain/Errores/Errores<Documento>.cs` (`FV001`, `FV002`…), con su tipo (Validacion 400, NoEncontrado 404, Conflicto 409, ReglaNegocio 422, Interno 500). Un código publicado no se reutiliza ni se renumera. La API no arranca si hay códigos repetidos. `GET /api/errores` lista el catálogo completo.
2. **Validar todo antes de escribir.** Con `Validacion` se acumulan *todos* los errores y se devuelven juntos; si hay alguno, no se abre la transacción.
3. **Escribir siempre dentro de `FlujoCreacion.EjecutarAsync`.** Abre una transacción; si algo falla (error de negocio, excepción o falla al confirmar) se reversa todo y se devuelve el código.
4. **Cada INSERT se anota** con `uow.RegistrarInsercion(new RegistroAfectado(tabla, columnaId, id, descripcion))`. Sirve para informar qué se creó o qué se reversó y, si el ROLLBACK fallara (por ejemplo, si se cae la conexión), para borrar esas filas una por una en orden inverso. Si ni así se puede, se devuelve `GEN004` con las tablas e ids que hay que revisar a mano.
5. **Pasos fuera de la base** (archivos, otra base, servicios externos): registrar cómo deshacerlos con `uow.RegistrarCompensacion(...)`.
6. **Simulación:** toda solicitud admite `"simular": true` (ejecuta todo y reversa al final). En Development, `Causacion:SimularSiempre = true` obliga a simular siempre: las pruebas locales nunca guardan.

Respuesta de error (siempre la misma forma):

```json
{
  "exito": false,
  "errores": [ { "codigo": "FV001", "mensaje": "El prefijo no existe: FE", "campo": "prefijo" } ],
  "revertido": true,
  "registrosRevertidos": [ { "tabla": "Documentos", "id": 1234, "descripcion": "Encabezado" } ]
}
```

Respuesta exitosa: `201` con `DocumentoCreadoResponse` (o `200` si fue simulado).

## Agregar un documento (checklist)

1. `Domain/Errores/Errores<Documento>.cs`: los códigos.
2. `Dtos/<Documento>/`: el request (hereda de `DocumentoRequestBase`).
3. `Domain/Features/<Documento>/`: `I<Documento>Repository`, `I<Documento>Service`, `<Documento>Service` (resolver empresa → validar todo → `FlujoCreacion`).
4. `Infrastructure/Persistence/Features/<Documento>/`: repositorio y `Queries/` (consultas de validación y los INSERT con `uow.Transaccion`, y `RegistrarInsercion` después de cada uno).
5. Registrar en `Domain/DependencyInjection.cs` y `Infrastructure/DependencyInjection.cs`.
6. `Endpoints/<Documento>Endpoints.cs` + `app.Map<Documento>Endpoints()` en `Program.cs`.
7. Pruebas en `Tests/`.

Rutas previstas: `POST /api/facturas-venta`, `/api/pedidos`, `/api/cotizaciones`, `/api/notas-credito`, `/api/facturas-compra`, `/api/novedades-nomina`, `/api/nomina`.

## Endpoints actuales

| Ruta | API key | Qué hace |
|---|---|---|
| `GET /api/salud` | no | Responde y cuenta las empresas de ControlApi |
| `GET /api/errores` | sí | Catálogo de códigos de error |
| `GET /api/empresas/{nit}/contexto` | sí | NIT → base de World Office → IdEmpresa (solo lee) |
| `GET /openapi/v1.json` | no | Solo en Development |

## Configuración

`appsettings.json` va en git **sin credenciales**. Las credenciales van en `appsettings.Development.json` (local) y `appsettings.Production.json` (servidor), los dos ignorados por git. Para trabajar en otra máquina, copiar `appsettings.json` como `appsettings.Development.json`, poner usuario y clave de `.\WORLDOFFICE22` y `.\MANAGEMENTAPI`, una API key, y `Causacion:SimularSiempre: true`.

```powershell
dotnet run --launch-profile http   # http://localhost:5214
dotnet test ApiCausacion.slnx
```

## Publicación (pendiente de crear el sitio en IIS)

Igual que ApiContabilidad: `dotnet publish -c Release` a una carpeta temporal, poner `app_offline.htm`, copiar con robocopy excluyendo `appsettings*.json` y `web.config`, quitar `app_offline.htm`.
