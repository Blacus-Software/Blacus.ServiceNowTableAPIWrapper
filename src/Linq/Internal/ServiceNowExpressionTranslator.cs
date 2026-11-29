namespace Blacus.ServiceNowTableAPIWrapper.Linq.Internal;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json.Serialization;
using Blacus.ServiceNowTableAPIWrapper.Abstractions;
using Blacus.ServiceNowTableAPIWrapper.Metadata;
using Blacus.ServiceNowTableAPIWrapper.Models;

/// <summary>
/// Translates LINQ expression trees into ServiceNow Table API encoded query strings (sysparm_query).
/// Returns structured failure envelopes with ServiceNowErrorKind.UnsupportedQueryExpression for untranslatable expressions.
/// </summary>
internal static class ServiceNowExpressionTranslator
{
    /// <summary>
    /// Translates a strongly typed filter expression into a sysparm_query string.
    /// </summary>
    public static ServiceNowResult<string> TranslateFilter<T>(Expression<Func<T, bool>> predicate)
        where T : class, IServiceNowRecord
    {
        if (predicate is null)
        {
            return ServiceNowResult<string>.Success(string.Empty, System.Net.HttpStatusCode.OK);
        }

        try
        {
            Expression evaluated = PartialEvaluator.Eval(predicate.Body);
            IReadOnlyList<Expression> branches = DisjunctiveNormalFormRewriter.SplitIntoBranches(evaluated);

            var branchQueries = new List<string>();
            foreach (Expression branch in branches)
            {
                var translator = new FilterVisitor(typeof(T));
                string query = translator.Translate(branch);

                if (!string.IsNullOrEmpty(translator.ErrorMessage))
                {
                    return ServiceNowResult<string>.Failure(
                        ServiceNowErrorKind.UnsupportedQueryExpression,
                        translator.ErrorMessage);
                }

                if (!string.IsNullOrWhiteSpace(query))
                {
                    branchQueries.Add(query);
                }
            }

            string fullQuery = string.Join("^NQ", branchQueries);
            return ServiceNowResult<string>.Success(fullQuery, System.Net.HttpStatusCode.OK);
        }
        catch (Exception ex)
        {
            return ServiceNowResult<string>.Failure(
                ServiceNowErrorKind.UnsupportedQueryExpression,
                $"Expression translation failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Translates a dynamic filter expression into a sysparm_query string.
    /// </summary>
    public static ServiceNowResult<string> TranslateDynamicFilter(Expression<Func<ServiceNowRow, bool>> predicate)
    {
        if (predicate is null)
        {
            return ServiceNowResult<string>.Success(string.Empty, System.Net.HttpStatusCode.OK);
        }

        try
        {
            Expression evaluated = PartialEvaluator.Eval(predicate.Body);
            IReadOnlyList<Expression> branches = DisjunctiveNormalFormRewriter.SplitIntoBranches(evaluated);

            var branchQueries = new List<string>();
            foreach (Expression branch in branches)
            {
                var translator = new FilterVisitor(typeof(ServiceNowRow));
                string query = translator.Translate(branch);

                if (!string.IsNullOrEmpty(translator.ErrorMessage))
                {
                    return ServiceNowResult<string>.Failure(
                        ServiceNowErrorKind.UnsupportedQueryExpression,
                        translator.ErrorMessage);
                }

                if (!string.IsNullOrWhiteSpace(query))
                {
                    branchQueries.Add(query);
                }
            }

            string fullQuery = string.Join("^NQ", branchQueries);
            return ServiceNowResult<string>.Success(fullQuery, System.Net.HttpStatusCode.OK);
        }
        catch (Exception ex)
        {
            return ServiceNowResult<string>.Failure(
                ServiceNowErrorKind.UnsupportedQueryExpression,
                $"Dynamic expression translation failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Translates an order-by key selector expression into a ServiceNow column name.
    /// </summary>
    public static ServiceNowResult<string> TranslateOrderKey<T, TKey>(Expression<Func<T, TKey>> keySelector)
        where T : class, IServiceNowRecord
    {
        if (keySelector is null)
        {
            return ServiceNowResult<string>.Failure(ServiceNowErrorKind.InvalidRequest, "Key selector must not be null.");
        }

        Expression body = keySelector.Body;
        if (body is UnaryExpression unary && unary.NodeType == ExpressionType.Convert)
        {
            body = unary.Operand;
        }

        if (TryResolveColumnPath(body, typeof(T), out string? column) && !string.IsNullOrEmpty(column))
        {
            return ServiceNowResult<string>.Success(column!, System.Net.HttpStatusCode.OK);
        }

        return ServiceNowResult<string>.Failure(
            ServiceNowErrorKind.UnsupportedQueryExpression,
            $"Cannot resolve column name for order-by selector: {keySelector}");
    }

    /// <summary>
    /// Translates a projection expression into a list of selected ServiceNow column names.
    /// </summary>
    public static ServiceNowResult<IReadOnlyList<string>> TranslateFieldSelection<T, TProjection>(
        Expression<Func<T, TProjection>> fieldSelector)
        where T : class, IServiceNowRecord
    {
        if (fieldSelector is null)
        {
            return ServiceNowResult<IReadOnlyList<string>>.Failure(ServiceNowErrorKind.InvalidRequest, "Field selector must not be null.");
        }

        Expression body = fieldSelector.Body;
        var fields = new List<string>();

        if (body is MemberExpression member)
        {
            if (TryResolveColumnPath(member, typeof(T), out string? col) && col is not null)
            {
                fields.Add(col);
                return ServiceNowResult<IReadOnlyList<string>>.Success(fields.AsReadOnly(), System.Net.HttpStatusCode.OK);
            }
        }
        else if (body is NewExpression newExpr)
        {
            foreach (Expression arg in newExpr.Arguments)
            {
                if (TryResolveColumnPath(arg, typeof(T), out string? col) && col is not null)
                {
                    fields.Add(col);
                }
                else
                {
                    return ServiceNowResult<IReadOnlyList<string>>.Failure(
                        ServiceNowErrorKind.UnsupportedQueryExpression,
                        $"Cannot resolve projected field in anonymous type: {arg}");
                }
            }

            return ServiceNowResult<IReadOnlyList<string>>.Success(fields.AsReadOnly(), System.Net.HttpStatusCode.OK);
        }

        return ServiceNowResult<IReadOnlyList<string>>.Failure(
            ServiceNowErrorKind.UnsupportedQueryExpression,
            $"Unsupported field projection expression: {fieldSelector}");
    }

    private sealed class FilterVisitor
    {
        private readonly Type _modelType;
        public string? ErrorMessage { get; private set; }

        public FilterVisitor(Type modelType)
        {
            _modelType = modelType;
        }

        public string Translate(Expression node)
        {
            if (node is BinaryExpression binary)
            {
                switch (binary.NodeType)
                {
                    case ExpressionType.AndAlso:
                        string leftAnd = Translate(binary.Left);
                        string rightAnd = Translate(binary.Right);
                        return $"{leftAnd}^{rightAnd}";

                    case ExpressionType.OrElse:
                        string leftOr = Translate(binary.Left);
                        string rightOr = Translate(binary.Right);
                        return $"{leftOr}^OR{rightOr}";

                    case ExpressionType.Equal:
                        return TranslateComparison(binary.Left, binary.Right, isEqual: true);

                    case ExpressionType.NotEqual:
                        return TranslateComparison(binary.Left, binary.Right, isEqual: false);

                    case ExpressionType.LessThan:
                        return TranslateRelational(binary.Left, binary.Right, "<");

                    case ExpressionType.LessThanOrEqual:
                        return TranslateRelational(binary.Left, binary.Right, "<=");

                    case ExpressionType.GreaterThan:
                        return TranslateRelational(binary.Left, binary.Right, ">");

                    case ExpressionType.GreaterThanOrEqual:
                        return TranslateRelational(binary.Left, binary.Right, ">=");
                }
            }
            else if (node is UnaryExpression unary)
            {
                if (unary.NodeType == ExpressionType.Not)
                {
                    // Check for !string.IsNullOrEmpty(col)
                    if (unary.Operand is MethodCallExpression methodCall &&
                        methodCall.Method.Name == nameof(string.IsNullOrEmpty) &&
                        methodCall.Method.DeclaringType == typeof(string) &&
                        methodCall.Arguments.Count == 1)
                    {
                        if (TryResolveColumnPath(methodCall.Arguments[0], _modelType, out string? col) && col is not null)
                        {
                            return $"{col}ISNOTEMPTY";
                        }
                    }

                    // Check for !list.Contains(col)
                    if (unary.Operand is MethodCallExpression containsCall &&
                        containsCall.Method.Name == "Contains")
                    {
                        string? result = TranslateContainsCall(containsCall, isNegated: true);
                        if (result is not null)
                        {
                            return result;
                        }
                    }

                    // Check for boolean property negation: !x.Active
                    if (TryResolveColumnPath(unary.Operand, _modelType, out string? boolCol) && boolCol is not null)
                    {
                        return $"{boolCol}=false";
                    }

                    ErrorMessage ??= $"Unsupported NOT expression: {unary}";
                    return string.Empty;
                }
            }
            else if (node is MethodCallExpression methodCall)
            {
                // ServiceNowRow.Field<bool>("active")
                if (methodCall.Method.Name == "Field" && (methodCall.Type == typeof(bool) || methodCall.Type == typeof(bool?)))
                {
                    if (TryResolveColumnPath(methodCall, _modelType, out string? col) && col is not null)
                    {
                        return $"{col}=true";
                    }
                }

                // string.IsNullOrEmpty(col)
                if (methodCall.Method.Name == nameof(string.IsNullOrEmpty) &&
                    methodCall.Method.DeclaringType == typeof(string) &&
                    methodCall.Arguments.Count == 1)
                {
                    if (TryResolveColumnPath(methodCall.Arguments[0], _modelType, out string? col) && col is not null)
                    {
                        return $"{col}ISEMPTY";
                    }
                }

                // list.Contains(col) or string.Contains("...")
                if (methodCall.Method.Name == "Contains")
                {
                    string? result = TranslateContainsCall(methodCall, isNegated: false);
                    if (result is not null)
                    {
                        return result;
                    }
                }

                // string.StartsWith("...")
                if (methodCall.Method.Name == nameof(string.StartsWith) &&
                    methodCall.Method.DeclaringType == typeof(string) &&
                    methodCall.Arguments.Count >= 1 &&
                    methodCall.Object is not null)
                {
                    if (TryResolveColumnPath(methodCall.Object, _modelType, out string? col) &&
                        methodCall.Arguments[0] is ConstantExpression constArg &&
                        constArg.Value is not null)
                    {
                        string escapedVal = EscapeCaret(constArg.Value.ToString()!);
                        return $"{col}STARTSWITH{escapedVal}";
                    }
                }

                // string.EndsWith("...")
                if (methodCall.Method.Name == nameof(string.EndsWith) &&
                    methodCall.Method.DeclaringType == typeof(string) &&
                    methodCall.Arguments.Count >= 1 &&
                    methodCall.Object is not null)
                {
                    if (TryResolveColumnPath(methodCall.Object, _modelType, out string? col) &&
                        methodCall.Arguments[0] is ConstantExpression constArg &&
                        constArg.Value is not null)
                    {
                        string escapedVal = EscapeCaret(constArg.Value.ToString()!);
                        return $"{col}ENDSWITH{escapedVal}";
                    }
                }
            }
            else if (node is MemberExpression member)
            {
                // Standalone boolean member access: x.Active
                if (member.Type == typeof(bool) || member.Type == typeof(bool?))
                {
                    if (TryResolveColumnPath(member, _modelType, out string? col) && col is not null)
                    {
                        return $"{col}=true";
                    }
                }
            }

            ErrorMessage ??= $"Unsupported expression construct: {node}";
            return string.Empty;
        }

        private string TranslateComparison(Expression left, Expression right, bool isEqual)
        {
            // Normalize left as member and right as constant
            Expression memberExpr = left;
            Expression valExpr = right;

            if (memberExpr is ConstantExpression && !(valExpr is ConstantExpression))
            {
                memberExpr = right;
                valExpr = left;
            }

            if (!TryResolveColumnPath(memberExpr, _modelType, out string? column) || column is null)
            {
                ErrorMessage ??= $"Cannot resolve column in comparison: {memberExpr}";
                return string.Empty;
            }

            if (valExpr is ConstantExpression constExpr)
            {
                object? val = constExpr.Value;

                if (val is null)
                {
                    return isEqual ? $"{column}ISEMPTY" : $"{column}ISNOTEMPTY";
                }

                if (val is string strVal && string.IsNullOrEmpty(strVal))
                {
                    return isEqual ? $"{column}ISEMPTY" : $"{column}ISNOTEMPTY";
                }

                if (val is bool bVal)
                {
                    bool effective = isEqual ? bVal : !bVal;
                    return $"{column}={(effective ? "true" : "false")}";
                }

                string formattedVal = EscapeCaret(FormatConstant(val));
                return isEqual ? $"{column}={formattedVal}" : $"{column}!={formattedVal}";
            }

            ErrorMessage ??= $"Comparison right side must be constant or pre-evaluated value: {valExpr}";
            return string.Empty;
        }

        private string TranslateRelational(Expression left, Expression right, string op)
        {
            if (!TryResolveColumnPath(left, _modelType, out string? column) || column is null)
            {
                ErrorMessage ??= $"Cannot resolve column in relational expression: {left}";
                return string.Empty;
            }

            if (right is ConstantExpression constExpr && constExpr.Value is not null)
            {
                string val = EscapeCaret(FormatConstant(constExpr.Value));
                return $"{column}{op}{val}";
            }

            ErrorMessage ??= $"Relational right side must be constant: {right}";
            return string.Empty;
        }

        private string? TranslateContainsCall(MethodCallExpression call, bool isNegated)
        {
            // Case A: string.Contains("value")
            if (call.Method.DeclaringType == typeof(string) && call.Object is not null && call.Arguments.Count >= 1)
            {
                if (TryResolveColumnPath(call.Object, _modelType, out string? col) && col is not null &&
                    call.Arguments[0] is ConstantExpression constArg && constArg.Value is not null)
                {
                    string val = EscapeCaret(constArg.Value.ToString()!);
                    return isNegated ? $"{col}NOT LIKE{val}" : $"{col}LIKE{val}";
                }
            }

            // Case B: collection.Contains(x.Col)
            Expression? collectionExpr = null;
            Expression? itemExpr = null;

            if (call.Method.IsStatic && call.Arguments.Count >= 2 && call.Method.Name == "Contains")
            {
                // Enumerable.Contains(collection, item)
                collectionExpr = call.Arguments[0];
                itemExpr = call.Arguments[1];
            }
            else if (!call.Method.IsStatic && call.Object is not null && call.Arguments.Count == 1 && call.Method.Name == "Contains")
            {
                // collection.Contains(item)
                collectionExpr = call.Object;
                itemExpr = call.Arguments[0];
            }

            if (collectionExpr is ConstantExpression collConst && itemExpr is not null)
            {
                if (TryResolveColumnPath(itemExpr, _modelType, out string? col) && col is not null)
                {
                    if (collConst.Value is IEnumerable enumerable and not string)
                    {
                        var items = new List<string>();
                        foreach (object? itm in enumerable)
                        {
                            if (itm is not null)
                            {
                                items.Add(EscapeCaret(FormatConstant(itm)));
                            }
                        }

                        string inClause = string.Join(",", items);
                        return isNegated ? $"{col}NOT IN{inClause}" : $"{col}IN{inClause}";
                    }
                }
            }

            return null;
        }

        private static string FormatConstant(object val)
        {
            if (val is bool b)
            {
                return b ? "true" : "false";
            }

            if (val is DateTime dt)
            {
                return dt.ToString("yyyy-MM-dd HH:mm:ss");
            }

            if (val is DateTimeOffset dto)
            {
                return dto.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss");
            }

            return val.ToString() ?? string.Empty;
        }

        private static string EscapeCaret(string input)
        {
            return input.Replace("^", "^^");
        }
    }

    private static bool TryResolveColumnPath(Expression expr, Type rootType, out string? columnPath)
    {
        columnPath = null;
        if (expr is UnaryExpression unary && unary.NodeType == ExpressionType.Convert)
        {
            expr = unary.Operand;
        }

        // Handle ServiceNowRow.Field<T>("field_name")
        if (expr is MethodCallExpression methodCall &&
            methodCall.Method.Name == "Field" &&
            methodCall.Arguments.Count >= 1 &&
            methodCall.Arguments[0] is ConstantExpression constArg &&
            constArg.Value is not null)
        {
            columnPath = constArg.Value.ToString();
            return true;
        }

        if (expr is not MemberExpression member)
        {
            return false;
        }

        var segments = new List<string>();
        Expression current = member;

        while (current is MemberExpression currentMember)
        {
            string memberName = currentMember.Member.Name;

            // If referencing .Value on ReferenceLink, we skip "Value" as it refers to the underlying column sys_id
            if (memberName == nameof(ReferenceLink.Value) && typeof(ReferenceLink).IsAssignableFrom(currentMember.Expression?.Type))
            {
                current = currentMember.Expression!;
                continue;
            }

            // If referencing .Record on ReferenceLink<T>, we skip "Record" and dot-walk
            if (memberName == "Record" &&
                currentMember.Expression?.Type.IsGenericType == true &&
                currentMember.Expression.Type.GetGenericTypeDefinition() == typeof(ReferenceLink<>))
            {
                current = currentMember.Expression!;
                continue;
            }

            PropertyInfo? prop = currentMember.Member as PropertyInfo;
            string colName = prop?.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? memberName;
            segments.Add(colName);

            current = currentMember.Expression!;
            if (current is UnaryExpression un && un.NodeType == ExpressionType.Convert)
            {
                current = un.Operand;
            }
        }

        if (current.NodeType == ExpressionType.Parameter)
        {
            segments.Reverse();
            columnPath = string.Join(".", segments);
            return true;
        }

        return false;
    }
}
