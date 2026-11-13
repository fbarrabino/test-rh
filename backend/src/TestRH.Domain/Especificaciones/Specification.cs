using System.Linq.Expressions;

namespace TestRH.Domain.Especificaciones;

/// <summary>
/// Patrón Specification (RNF-06, GES-01, GES-07): encapsula reglas de negocio y visibilidad componibles
/// tanto en memoria (<see cref="EsSatisfechaPor"/>) como traducibles a consultas LINQ/EF Core (<see cref="Criterio"/>).
/// </summary>
public interface ISpecification<T>
{
    Expression<Func<T, bool>> Criterio { get; }
    bool EsSatisfechaPor(T entidad);
    ISpecification<T> And(ISpecification<T> otra);
    ISpecification<T> Or(ISpecification<T> otra);
    ISpecification<T> Not();
}

public abstract class Specification<T> : ISpecification<T>
{
    private Func<T, bool>? _compilada;

    public abstract Expression<Func<T, bool>> Criterio { get; }

    public bool EsSatisfechaPor(T entidad)
    {
        _compilada ??= Criterio.Compile();
        return _compilada(entidad);
    }

    public ISpecification<T> And(ISpecification<T> otra) => new AndSpecification<T>(this, otra);
    public ISpecification<T> Or(ISpecification<T> otra) => new OrSpecification<T>(this, otra);
    public ISpecification<T> Not() => new NotSpecification<T>(this);
}

internal sealed class AndSpecification<T>(ISpecification<T> izquierda, ISpecification<T> derecha) : Specification<T>
{
    public override Expression<Func<T, bool>> Criterio
    {
        get
        {
            var param = Expression.Parameter(typeof(T), "x");
            var cuerpo = Expression.AndAlso(
                ReemplazarParametro(izquierda.Criterio, param),
                ReemplazarParametro(derecha.Criterio, param));
            return Expression.Lambda<Func<T, bool>>(cuerpo, param);
        }
    }

    private static Expression ReemplazarParametro(Expression<Func<T, bool>> expr, ParameterExpression nuevo) =>
        new ReemplazadorParametro(expr.Parameters[0], nuevo).Visit(expr.Body)!;
}

internal sealed class OrSpecification<T>(ISpecification<T> izquierda, ISpecification<T> derecha) : Specification<T>
{
    public override Expression<Func<T, bool>> Criterio
    {
        get
        {
            var param = Expression.Parameter(typeof(T), "x");
            var cuerpo = Expression.OrElse(
                ReemplazarParametro(izquierda.Criterio, param),
                ReemplazarParametro(derecha.Criterio, param));
            return Expression.Lambda<Func<T, bool>>(cuerpo, param);
        }
    }

    private static Expression ReemplazarParametro(Expression<Func<T, bool>> expr, ParameterExpression nuevo) =>
        new ReemplazadorParametro(expr.Parameters[0], nuevo).Visit(expr.Body)!;
}

internal sealed class NotSpecification<T>(ISpecification<T> interna) : Specification<T>
{
    public override Expression<Func<T, bool>> Criterio
    {
        get
        {
            var expr = interna.Criterio;
            var param = Expression.Parameter(typeof(T), "x");
            var cuerpo = Expression.Not(new ReemplazadorParametro(expr.Parameters[0], param).Visit(expr.Body)!);
            return Expression.Lambda<Func<T, bool>>(cuerpo, param);
        }
    }
}

internal sealed class ReemplazadorParametro(ParameterExpression origen, ParameterExpression destino) : ExpressionVisitor
{
    protected override Expression VisitParameter(ParameterExpression node) =>
        ReferenceEquals(node, origen) ? destino : base.VisitParameter(node);
}
