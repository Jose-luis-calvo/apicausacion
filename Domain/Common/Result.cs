namespace Domain.Common;

/// <summary>
/// Resultado de una operación. Una falla puede traer varios errores (todas las validaciones que
/// fallaron, no solo la primera) y la lista de registros que se alcanzaron a escribir y se revirtieron.
/// </summary>
public class Result
{
    protected Result(bool isSuccess, IReadOnlyList<Error> errores, IReadOnlyList<RegistroAfectado> revertidos)
    {
        IsSuccess = isSuccess;
        Errores = errores;
        Revertidos = revertidos;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;

    /// <summary>Vacía si fue exitoso.</summary>
    public IReadOnlyList<Error> Errores { get; }

    /// <summary>Primer error (atajo).</summary>
    public Error Error => Errores.Count > 0 ? Errores[0] : Error.None;

    /// <summary>Registros que se insertaron antes de la falla y se reversaron.</summary>
    public IReadOnlyList<RegistroAfectado> Revertidos { get; }

    public static Result Success() => new(true, [], []);
    public static Result Failure(Error error) => new(false, [error], []);
    public static Result Failure(IEnumerable<Error> errores, IEnumerable<RegistroAfectado>? revertidos = null) =>
        new(false, NoVacia(errores), [.. revertidos ?? []]);

    protected static IReadOnlyList<Error> NoVacia(IEnumerable<Error> errores)
    {
        var lista = errores.ToList();
        if (lista.Count == 0)
            throw new ArgumentException("Una falla debe traer al menos un error.", nameof(errores));
        return lista;
    }
}

public class Result<T> : Result
{
    private readonly T? _value;

    private Result(T value) : base(true, [], []) => _value = value;
    private Result(IReadOnlyList<Error> errores, IReadOnlyList<RegistroAfectado> revertidos)
        : base(false, errores, revertidos) => _value = default;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("No se puede acceder al valor de un resultado fallido.");

    public static Result<T> Success(T value) => new(value);
    public new static Result<T> Failure(Error error) => new([error], []);
    public new static Result<T> Failure(IEnumerable<Error> errores, IEnumerable<RegistroAfectado>? revertidos = null) =>
        new(NoVacia(errores), [.. revertidos ?? []]);

    /// <summary>Propaga la falla de otro resultado (mismos errores y revertidos) con otro tipo de valor.</summary>
    public static Result<T> From(Result fallido) => Failure(fallido.Errores, fallido.Revertidos);
}
