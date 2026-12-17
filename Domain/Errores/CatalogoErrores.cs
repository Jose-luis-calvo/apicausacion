using System.Reflection;
using Domain.Common;

namespace Domain.Errores;

/// <summary>
/// Reúne todos los CodigoError declarados en este espacio de nombres. Lo usa GET /api/errores
/// (documentación viva para quien consume la API) y la verificación de arranque que impide
/// publicar dos errores con el mismo código.
/// </summary>
public static class CatalogoErrores
{
    private static readonly Lazy<IReadOnlyList<CodigoError>> _todos = new(Cargar);

    public static IReadOnlyList<CodigoError> Todos => _todos.Value;

    /// <summary>Lanza si hay códigos repetidos. Se llama al arrancar la API.</summary>
    public static void VerificarCodigosUnicos()
    {
        var repetidos = Todos.GroupBy(e => e.Codigo).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (repetidos.Count > 0)
            throw new InvalidOperationException($"Códigos de error repetidos: {string.Join(", ", repetidos)}");
    }

    private static IReadOnlyList<CodigoError> Cargar() =>
        typeof(CatalogoErrores).Assembly.GetTypes()
            .Where(t => t.Namespace == typeof(CatalogoErrores).Namespace && t.IsAbstract && t.IsSealed) // clases estáticas
            .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static))
            .Where(f => f.FieldType == typeof(CodigoError))
            .Select(f => (CodigoError)f.GetValue(null)!)
            .OrderBy(e => e.Codigo, StringComparer.Ordinal)
            .ToList();
}
