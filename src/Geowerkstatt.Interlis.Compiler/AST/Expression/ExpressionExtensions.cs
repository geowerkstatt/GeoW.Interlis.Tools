namespace Geowerkstatt.Interlis.Compiler.AST.Expression;

internal static class ExpressionExtensions
{
    /// <summary>
    /// The expression and every expression nested in it, depth-first in source order: the operands, the function
    /// arguments and the <c>OF</c> path of an inspection. Empty for <see langword="null"/>.
    /// </summary>
    public static IEnumerable<IExpression> SelfAndDescendants(this IExpression? expression)
    {
        if (expression is null)
        {
            yield break;
        }

        yield return expression;
        IEnumerable<IExpression> children = expression switch
        {
            BinaryExpression binary => [binary.FirstOperand, binary.SecondOperand],
            UnaryExpression unary => [unary.Operand],
            FunctionCall call => call.Arguments,
            InspectionExpression { Of: { } of } => [of],
            _ => [],
        };

        foreach (var nested in children.SelectMany(SelfAndDescendants))
        {
            yield return nested;
        }
    }
}
