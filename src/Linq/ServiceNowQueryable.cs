namespace Blacus.ServiceNowTableAPIWrapper.Linq;

using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Blacus.ServiceNowTableAPIWrapper.Abstractions;
using Blacus.ServiceNowTableAPIWrapper.Authentication;
using Blacus.ServiceNowTableAPIWrapper.Linq.Internal;
using Blacus.ServiceNowTableAPIWrapper.Models;

/// <summary>
/// Strongly typed query builder compiling C# LINQ expressions into server-side ServiceNow Table API query parameters.
/// </summary>
/// <typeparam name="T">The record model type.</typeparam>
public sealed class ServiceNowQueryable<T> : IServiceNowQueryable<T> where T : class, IServiceNowRecord
{
    private readonly IServiceNowStatelessClient _client;
    private readonly ServiceNowConnection _connection;
    private readonly TableRequestOptions _options;
    private readonly ServiceNowError? _translationError;

    /// <summary>
    /// Initializes a new instance of the <see cref="ServiceNowQueryable{T}"/> class.
    /// </summary>
    /// <param name="client">The stateless client executing the query.</param>
    /// <param name="connection">The target ServiceNow connection.</param>
    /// <param name="options">Optional initial table request options.</param>
    public ServiceNowQueryable(
        IServiceNowStatelessClient client,
        ServiceNowConnection connection,
        TableRequestOptions? options = null)
        : this(client, connection, options ?? new TableRequestOptions(), null)
    {
    }

    private ServiceNowQueryable(
        IServiceNowStatelessClient client,
        ServiceNowConnection connection,
        TableRequestOptions options,
        ServiceNowError? translationError)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        _options = options;
        _translationError = translationError;
    }

    /// <inheritdoc />
    public IServiceNowQueryable<T> Where(Expression<Func<T, bool>> predicate)
    {
        if (_translationError is not null)
        {
            return this;
        }

        ServiceNowResult<string> result = ServiceNowExpressionTranslator.TranslateFilter<T>(predicate);
        if (!result.IsSuccess)
        {
            return new ServiceNowQueryable<T>(_client, _connection, _options, result.Error);
        }

        string clause = result.Value ?? string.Empty;
        if (string.IsNullOrWhiteSpace(clause))
        {
            return this;
        }

        string combinedQuery = string.IsNullOrWhiteSpace(_options.Query)
            ? clause
            : $"{_options.Query}^{clause}";

        return new ServiceNowQueryable<T>(_client, _connection, _options with { Query = combinedQuery }, null);
    }

    /// <inheritdoc />
    public IServiceNowQueryable<T> OrderBy<TKey>(Expression<Func<T, TKey>> keySelector)
    {
        return AppendOrderClause(keySelector, descending: false);
    }

    /// <inheritdoc />
    public IServiceNowQueryable<T> OrderByDescending<TKey>(Expression<Func<T, TKey>> keySelector)
    {
        return AppendOrderClause(keySelector, descending: true);
    }

    /// <inheritdoc />
    public IServiceNowQueryable<T> ThenBy<TKey>(Expression<Func<T, TKey>> keySelector)
    {
        return AppendOrderClause(keySelector, descending: false);
    }

    /// <inheritdoc />
    public IServiceNowQueryable<T> ThenByDescending<TKey>(Expression<Func<T, TKey>> keySelector)
    {
        return AppendOrderClause(keySelector, descending: true);
    }

    /// <inheritdoc />
    public IServiceNowQueryable<T> SelectFields<TProjection>(Expression<Func<T, TProjection>> fieldSelector)
    {
        if (_translationError is not null)
        {
            return this;
        }

        ServiceNowResult<IReadOnlyList<string>> result = ServiceNowExpressionTranslator.TranslateFieldSelection(fieldSelector);
        if (!result.IsSuccess)
        {
            return new ServiceNowQueryable<T>(_client, _connection, _options, result.Error);
        }

        return new ServiceNowQueryable<T>(_client, _connection, _options with { Fields = result.Value }, null);
    }

    /// <inheritdoc />
    public IServiceNowQueryable<T> Take(int count)
    {
        return new ServiceNowQueryable<T>(_client, _connection, _options with { Limit = count }, _translationError);
    }

    /// <inheritdoc />
    public IServiceNowQueryable<T> Skip(int count)
    {
        return new ServiceNowQueryable<T>(_client, _connection, _options with { Offset = count }, _translationError);
    }

    /// <inheritdoc />
    public IServiceNowQueryable<T> WithOptions(TableRequestOptions options)
    {
        return new ServiceNowQueryable<T>(_client, _connection, _options.MergeWith(options), _translationError);
    }

    /// <inheritdoc />
    public ServiceNowResult<TableRequestOptions> ToRequestOptions()
    {
        if (_translationError is not null)
        {
            return ServiceNowResult<TableRequestOptions>.Failure(
                _translationError.Kind,
                _translationError.Message,
                _translationError.Detail);
        }

        return ServiceNowResult<TableRequestOptions>.Success(_options, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public Task<ServiceNowPageResult<T>> ToPageAsync(CancellationToken cancellationToken = default)
    {
        if (_translationError is not null)
        {
            return Task.FromResult(new ServiceNowPageResult<T>(
                false,
                null,
                Array.Empty<T>(),
                null,
                PaginationLinks.Empty,
                _translationError));
        }

        return _client.ListPageAsync<T>(_connection, _options, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ServiceNowResult<IReadOnlyList<T>>> ToListAsync(CancellationToken cancellationToken = default)
    {
        if (_translationError is not null)
        {
            return Task.FromResult(ServiceNowResult<IReadOnlyList<T>>.Failure(
                _translationError.Kind,
                _translationError.Message,
                _translationError.Detail));
        }

        return _client.ListAllAsync<T>(_connection, _options, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ServiceNowResult<T?>> FirstOrDefaultAsync(CancellationToken cancellationToken = default)
    {
        if (_translationError is not null)
        {
            return ServiceNowResult<T?>.Failure(
                _translationError.Kind,
                _translationError.Message,
                _translationError.Detail);
        }

        TableRequestOptions singleOption = _options with { Limit = 1 };
        ServiceNowPageResult<T> page = await _client.ListPageAsync<T>(_connection, singleOption, cancellationToken).ConfigureAwait(false);
        if (!page.IsSuccess)
        {
            return ServiceNowResult<T?>.Failure(
                page.Error?.Kind ?? ServiceNowErrorKind.ApiError,
                page.Error?.Message,
                page.Error?.Detail,
                page.StatusCode,
                page.Error?.ServerStatus,
                page.RawJson);
        }

        T? first = page.Items.Count > 0 ? page.Items[0] : default;
        return ServiceNowResult<T?>.Success(first, page.StatusCode ?? HttpStatusCode.OK, page.RawJson);
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<ServiceNowPageResult<T>> StreamPagesAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (_translationError is not null)
        {
            yield return new ServiceNowPageResult<T>(
                false,
                null,
                Array.Empty<T>(),
                null,
                PaginationLinks.Empty,
                _translationError);
            yield break;
        }

        await foreach (ServiceNowPageResult<T> page in _client.StreamPagesAsync<T>(_connection, _options, cancellationToken).ConfigureAwait(false))
        {
            yield return page;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<ServiceNowResult<T>> StreamRecordsAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (_translationError is not null)
        {
            yield return ServiceNowResult<T>.Failure(
                _translationError.Kind,
                _translationError.Message,
                _translationError.Detail);
            yield break;
        }

        await foreach (ServiceNowResult<T> record in _client.StreamRecordsAsync<T>(_connection, _options, cancellationToken).ConfigureAwait(false))
        {
            yield return record;
        }
    }

    private ServiceNowQueryable<T> AppendOrderClause<TKey>(Expression<Func<T, TKey>> keySelector, bool descending)
    {
        if (_translationError is not null)
        {
            return this;
        }

        ServiceNowResult<string> result = ServiceNowExpressionTranslator.TranslateOrderKey(keySelector);
        if (!result.IsSuccess)
        {
            return new ServiceNowQueryable<T>(_client, _connection, _options, result.Error);
        }

        string prefix = descending ? "^ORDERBYDESC" : "^ORDERBY";
        string combinedQuery = string.IsNullOrWhiteSpace(_options.Query)
            ? $"{prefix.TrimStart('^')}{result.Value}"
            : $"{_options.Query}{prefix}{result.Value}";

        return new ServiceNowQueryable<T>(_client, _connection, _options with { Query = combinedQuery }, null);
    }
}
