namespace Blacus.ServiceNowTableAPIWrapper.Abstractions;

using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Blacus.ServiceNowTableAPIWrapper.Linq;
using Blacus.ServiceNowTableAPIWrapper.Models;

/// <summary>
/// Strongly typed LINQ query builder compiling C# expressions into server-side ServiceNow sysparm_query parameters.
/// </summary>
/// <typeparam name="T">The record model type.</typeparam>
public interface IServiceNowQueryable<T> where T : class, IServiceNowRecord
{
    /// <summary>Filters records using a strongly typed predicate expression.</summary>
    IServiceNowQueryable<T> Where(Expression<Func<T, bool>> predicate);

    /// <summary>Sorts records ascending by the specified property.</summary>
    IServiceNowQueryable<T> OrderBy<TKey>(Expression<Func<T, TKey>> keySelector);

    /// <summary>Sorts records descending by the specified property.</summary>
    IServiceNowQueryable<T> OrderByDescending<TKey>(Expression<Func<T, TKey>> keySelector);

    /// <summary>Performs a subsequent ascending sort on records.</summary>
    IServiceNowQueryable<T> ThenBy<TKey>(Expression<Func<T, TKey>> keySelector);

    /// <summary>Performs a subsequent descending sort on records.</summary>
    IServiceNowQueryable<T> ThenByDescending<TKey>(Expression<Func<T, TKey>> keySelector);

    /// <summary>Specifies which fields to project in the query.</summary>
    IServiceNowQueryable<T> SelectFields<TProjection>(Expression<Func<T, TProjection>> fieldSelector);

    /// <summary>Limits the number of records returned.</summary>
    IServiceNowQueryable<T> Take(int count);

    /// <summary>Bypasses the specified number of records.</summary>
    IServiceNowQueryable<T> Skip(int count);

    /// <summary>Merges custom request options with the compiled query.</summary>
    IServiceNowQueryable<T> WithOptions(TableRequestOptions options);

    /// <summary>Compiles the expression tree into a <see cref="TableRequestOptions"/> instance.</summary>
    ServiceNowResult<TableRequestOptions> ToRequestOptions();

    /// <summary>Executes the query and returns a single page of results.</summary>
    Task<ServiceNowPageResult<T>> ToPageAsync(CancellationToken cancellationToken = default);

    /// <summary>Executes the query and retrieves all matching records across all pages.</summary>
    Task<ServiceNowResult<IReadOnlyList<T>>> ToListAsync(CancellationToken cancellationToken = default);

    /// <summary>Executes the query and returns the first record or default.</summary>
    Task<ServiceNowResult<T?>> FirstOrDefaultAsync(CancellationToken cancellationToken = default);

    /// <summary>Streams result pages asynchronously.</summary>
    IAsyncEnumerable<ServiceNowPageResult<T>> StreamPagesAsync(CancellationToken cancellationToken = default);

    /// <summary>Streams individual records asynchronously.</summary>
    IAsyncEnumerable<ServiceNowResult<T>> StreamRecordsAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Dynamic non-generic query builder compiling clauses into server-side ServiceNow sysparm_query parameters.
/// </summary>
public interface IServiceNowDynamicQueryable
{
    /// <summary>Filters records using a predicate on dynamic rows.</summary>
    IServiceNowDynamicQueryable Where(Expression<Func<ServiceNowRow, bool>> predicate);

    /// <summary>Sorts records ascending by field name.</summary>
    IServiceNowDynamicQueryable OrderBy(string fieldName);

    /// <summary>Sorts records descending by field name.</summary>
    IServiceNowDynamicQueryable OrderByDescending(string fieldName);

    /// <summary>Performs a subsequent ascending sort by field name.</summary>
    IServiceNowDynamicQueryable ThenBy(string fieldName);

    /// <summary>Performs a subsequent descending sort by field name.</summary>
    IServiceNowDynamicQueryable ThenByDescending(string fieldName);

    /// <summary>Specifies which fields to project in the query.</summary>
    IServiceNowDynamicQueryable SelectFields(params string[] fields);

    /// <summary>Limits the number of records returned.</summary>
    IServiceNowDynamicQueryable Take(int count);

    /// <summary>Bypasses the specified number of records.</summary>
    IServiceNowDynamicQueryable Skip(int count);

    /// <summary>Merges custom request options with the compiled query.</summary>
    IServiceNowDynamicQueryable WithOptions(TableRequestOptions options);

    /// <summary>Compiles the expression tree into a <see cref="TableRequestOptions"/> instance.</summary>
    ServiceNowResult<TableRequestOptions> ToRequestOptions();

    /// <summary>Executes the query and returns a single page of dynamic results.</summary>
    Task<ServiceNowPageResult<dynamic>> ToPageAsync(CancellationToken cancellationToken = default);

    /// <summary>Executes the query and retrieves all matching dynamic records across all pages.</summary>
    Task<ServiceNowResult<IReadOnlyList<dynamic>>> ToListAsync(CancellationToken cancellationToken = default);

    /// <summary>Executes the query and returns the first dynamic record or default.</summary>
    Task<ServiceNowResult<dynamic?>> FirstOrDefaultAsync(CancellationToken cancellationToken = default);

    /// <summary>Streams result pages asynchronously.</summary>
    IAsyncEnumerable<ServiceNowPageResult<dynamic>> StreamPagesAsync(CancellationToken cancellationToken = default);

    /// <summary>Streams individual dynamic records asynchronously.</summary>
    IAsyncEnumerable<ServiceNowResult<dynamic>> StreamRecordsAsync(CancellationToken cancellationToken = default);
}
