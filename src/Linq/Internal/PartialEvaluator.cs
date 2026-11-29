namespace Blacus.ServiceNowTableAPIWrapper.Linq.Internal;

using System;
using System.Collections.Generic;
using System.Linq.Expressions;

/// <summary>
/// Pre-evaluates sub-expressions that do not depend on LINQ query parameters (e.g., local variables, closures, constants).
/// </summary>
internal static class PartialEvaluator
{
    /// <summary>
    /// Performs evaluation and replacement of independent sub-trees with constant expressions.
    /// </summary>
    /// <param name="expression">The expression tree to partially evaluate.</param>
    /// <returns>A new expression tree with independent sub-trees replaced by constants.</returns>
    public static Expression Eval(Expression expression)
    {
        if (expression is null)
        {
            return null!;
        }

        HashSet<Expression> candidates = Nominator.Nominate(expression);
        return new SubtreeEvaluator(candidates).Visit(expression);
    }

    private sealed class SubtreeEvaluator : ExpressionVisitor
    {
        private readonly HashSet<Expression> _candidates;

        public SubtreeEvaluator(HashSet<Expression> candidates)
        {
            _candidates = candidates;
        }

        public override Expression Visit(Expression? node)
        {
            if (node is null)
            {
                return null!;
            }

            if (_candidates.Contains(node))
            {
                return Evaluate(node);
            }

            return base.Visit(node);
        }

        private static Expression Evaluate(Expression expr)
        {
            if (expr.NodeType == ExpressionType.Constant)
            {
                return expr;
            }

            LambdaExpression lambda = Expression.Lambda(expr);
            Delegate fn = lambda.Compile();
            object? value = fn.DynamicInvoke();
            return Expression.Constant(value, expr.Type);
        }
    }

    private sealed class Nominator : ExpressionVisitor
    {
        private readonly HashSet<Expression> _candidates = new();
        private bool _cannotBeEvaluated;

        public static HashSet<Expression> Nominate(Expression expression)
        {
            var nominator = new Nominator();
            nominator.Visit(expression);
            return nominator._candidates;
        }

        public override Expression Visit(Expression? expression)
        {
            if (expression is null)
            {
                return null!;
            }

            bool saveCannotBeEvaluated = _cannotBeEvaluated;
            _cannotBeEvaluated = false;

            base.Visit(expression);

            if (!_cannotBeEvaluated)
            {
                if (expression.NodeType != ExpressionType.Parameter)
                {
                    _candidates.Add(expression);
                }
                else
                {
                    _cannotBeEvaluated = true;
                }
            }

            _cannotBeEvaluated |= saveCannotBeEvaluated;
            return expression;
        }
    }
}
