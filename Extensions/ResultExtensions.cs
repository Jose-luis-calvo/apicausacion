using Domain.Common;
using Domain.Features.Documentos;
using Dtos.Common;

namespace ApiCausacion.Extensions;

public static class ResultExtensions
{
    public static IResult ToHttpResult<T>(this Result<T> result) =>
        result.IsSuccess ? Results.Ok(result.Value) : result.ToErrorResult();

    public static IResult ToHttpResult<T, TDto>(this Result<T> result, Func<T, TDto> mapear) =>
        result.IsSuccess ? Results.Ok(mapear(result.Value)) : result.ToErrorResult();

    /// <summary>201 con el documento creado (o 200 si fue simulado: no se creó nada).</summary>
    public static IResult ToCreatedResult(this Result<DocumentoCreado> result, string rutaBase)
    {
        if (result.IsFailure) return result.ToErrorResult();

        var d = result.Value;
        var dto = new DocumentoCreadoResponse(
            d.Tipo.ToString(), d.IdDocumento, d.Prefijo, d.Numero, d.Simulado,
            [.. d.Registros.Select(ToDto)]);

        return d.Simulado ? Results.Ok(dto) : Results.Created($"{rutaBase}/{d.IdDocumento}", dto);
    }

    public static IResult ToErrorResult(this Result result)
    {
        var cuerpo = new RespuestaError(
            [.. result.Errores.Select(e => new ErrorDto(e.Codigo, e.Mensaje, e.Campo))],
            Revertido: result.Revertidos.Count > 0,
            RegistrosRevertidos: [.. result.Revertidos.Select(ToDto)]);

        return Results.Json(cuerpo, statusCode: EstadoHttp(result.Errores));
    }

    /// <summary>Si hay errores de varios tipos manda el más grave.</summary>
    private static int EstadoHttp(IReadOnlyList<Error> errores) =>
        errores.Select(e => e.Tipo).DefaultIfEmpty(TipoError.Interno).Max(Gravedad) switch
        {
            4 => StatusCodes.Status500InternalServerError,
            3 => StatusCodes.Status409Conflict,
            2 => StatusCodes.Status404NotFound,
            1 => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status400BadRequest
        };

    private static int Gravedad(TipoError tipo) => tipo switch
    {
        TipoError.Interno => 4,
        TipoError.Conflicto => 3,
        TipoError.NoEncontrado => 2,
        TipoError.ReglaNegocio => 1,
        _ => 0
    };

    private static RegistroAfectadoDto ToDto(RegistroAfectado r) => new(r.Tabla, r.Id, r.Descripcion);
}
