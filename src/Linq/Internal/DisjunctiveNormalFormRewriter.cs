namespace Blacus.ServiceNowTableAPIWrapper.Linq.Internal;

using System.Collections.Generic;
using System.Linq.Expressions;

/// <summary>
/// Rewrites compound boolean expressions with disjunctive branches (OR) into Disjunctive Normal Form (DNF)
/// suitable for ServiceNow's ^NQ (New Query) operator.
/// </summary>
internal static class DisjunctiveNormalFormRewriter
{
    /// <summary>
    /// Analyzes an expression and splits it into independent query clauses separated by ^NQ
    /// when compound OR conditions are detected.
    /// </summary>
    /// <param name="expression">The boolean filter expression.</param>
    /// <returns>A list of expression clauses. If compound ORs are present, each clause represents one ^NQ branch.</returns>
    public static IReadOnlyList<Expression> SplitIntoBranches(Expression expression)
    {
        if (expression is null)
        {
            return System.Array.Empty<Expression>();
        }

        var orBranches = new List<Expression>();
        FlattenOr(expression, orBranches);

        if (orBranches.Count <= 1)
        {
            return new[] { expression };
        }

        // Check if any OR branch contains a compound AND (AndAlso)
        bool hasCompoundAnd = false;
        foreach (Expression branch in orBranches)
        {
            if (ContainsAnd(branch))
            {
                hasCompoundAnd = true;
                break;
            }
        }

        // If there's a compound AND inside any branch, each branch must become a separate ^NQ branch.
        if (hasCompoundAnd)
        {
            return orBranches.AsReadOnly();
        }

        // Otherwise, simple atomic ORs can remain in a single expression using ^OR.
        return new[] { expression };
    }

    private static void FlattenOr(Expression node, List<Expression> branches)
    {
        if (node.NodeType == ExpressionType.OrElse && node is BinaryExpression binary)
        {
            FlattenOr(binary.Left, branches);
            FlattenOr(binary.Right, branches);
        }
        else
        {
            branches.Add(node);
        }
    }

    private static bool ContainsAnd(Expression node)
    {
        if (node.NodeType == ExpressionType.AndAlso)
        {
            return true;
        }

        if (node is BinaryExpression binary)
        {
            return ContainsAnd(binary.Left) || ContainsAnd(binary.Right);
        }

        if (node is UnaryExpression unary)
        {
            return ContainsAnd(unary.Operand);
        }

        return false;
    }
}
