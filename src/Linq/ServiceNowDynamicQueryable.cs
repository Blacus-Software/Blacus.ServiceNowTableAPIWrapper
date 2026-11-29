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
/// Non-generic dynamic query builder compiling fluent clauses into server-side ServiceNow Table API query parameters.
/// </summary>
public sealed class ServiceNowDynamicQueryable : IServiceNowDynamicQueryable
{
    private readonly IServiceNowStatelessClient _client;
    private readonly ServiceNowConnection _connection;
    private readonly TableRequestOptions _options;
    private readonly ServiceNowError? _translationError;

    /// <summary>
    /// Initializes a new instance of the <see cref="ServiceNowDynamicQueryable"/> class.
    /// </summary>
    /// <param name="client">The stateless client executing the query.</param>
    /// <param name="connection">The target ServiceNow connection.</param>
    /// <param name="options">Initial table request options containing at least TableName.</param>
    public ServiceNowDynamicQueryable(
        IServiceNowStatelessClient client,
        ServiceNowConnection connection,
        TableRequestOptions options)
        : this(client, connection, options, null)
    {
    }

    private ServiceNowDynamicQueryable(
        IServiceNowStatelessClient client,
        ServiceNowConnection connection,
        TableRequestOptions options,
        ServiceNowError? translationError)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _translationError = translationError;
    }

    /// <inheritdoc />
    public IServiceNowDynamicQueryable Where(Expression<Func<ServiceNowRow, bool>> predicate)
    {
        if (_translationError is not null)
        {
            return this;
        }

        ServiceNowResult<string> result = ServiceNowExpressionTranslator.TranslateDynamicFilter(predicate);
        if (!result.IsSuccess)
        {
            return new ServiceNowDynamicQueryable(_client, _connection, _options, result.Error);
        }

        string clause = result.Value ?? string.Empty;
        if (string.IsNullOrWhiteSpace(clause))
        {
            return this;
        }

        string combinedQuery = string.IsNullOrWhiteSpace(_options.Query)
            ? clause
            : $"{_options.Query}^{clause}";

        return new ServiceNowDynamicQueryable(_client, _connection, _options with { Query = combinedQuery }, null);
    }

    /// <inheritdoc />
    public IServiceNowDynamicQueryable OrderBy(string fieldName)
    {
        return AppendOrderClause(fieldName, descending: false);
    }

    /// <inheritdoc />
    public IServiceNowDynamicQueryable OrderByDescending(string fieldName)
    {
        return AppendOrderClause(fieldName, descending: true);
    }

    /// <inheritdoc />
    public IServiceNowDynamicQueryable ThenBy(string fieldName)
    {
        return AppendOrderClause(fieldName, descending: false);
    }

    /// <inheritdoc />
    public IServiceNowDynamicQueryable ThenByDescending(string fieldName)
    {
        return AppendOrderClause(fieldName, descending: true);
    }

    /// <inheritdoc />
    public IServiceNowDynamicQueryable SelectFields(params string[] fields)
    {
        return new ServiceNowDynamicQueryable(_client, _connection, _options with { Fields = fields }, _translationError);
    }

    /// <inheritdoc />
    public IServiceNowDynamicQueryable Take(int count)
    {
        return new ServiceNowDynamicQueryable(_client, _connection, _options with { Limit = count }, _translationError);
    }

    /// <inheritdoc />
    public IServiceNowDynamicQueryable Skip(int count)
    {
        return new ServiceNowDynamicQueryable(_client, _connection, _options with { Offset = count }, _translationError);
    }

    /// <inheritdoc />
    public IServiceNowDynamicQueryable WithOptions(TableRequestOptions options)
    {
        return new ServiceNowDynamicQueryable(_client, _connection, _options.MergeWith(options), _translationError);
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
    public Task<ServiceNowPageResult<dynamic>> ToPageAsync(CancellationToken cancellationToken = default)
    {
        if (_translationError is not null)
        {
            return Task.FromResult(new ServiceNowPageResult<dynamic>(
                false,
                null,
                Array.Empty<dynamic>(),
                null,
                PaginationLinks.Empty,
                _translationError));
        }

        return _client.ListPageAsync(_connection, _options, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ServiceNowResult<IReadOnlyList<dynamic>>> ToListAsync(CancellationToken cancellationToken = default)
    {
        if (_translationError is not null)
        {
            return Task.FromResult(ServiceNowResult<IReadOnlyList<dynamic>>.Failure(
                _translationError.Kind,
                _translationError.Message,
                _translationError.Detail));
        }

        return _client.ListAllAsync(_connection, _options, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ServiceNowResult<dynamic?>> FirstOrDefaultAsync(CancellationToken cancellationToken = default)
    {
        if (_translationError is not null)
        {
            return ServiceNowResult<dynamic?>.Failure(
                _translationError.Kind,
                _translationError.Message,
                _translationError.Detail);
        }

        TableRequestOptions singleOption = _options with { Limit = 1 };
        ServiceNowPageResult<dynamic> page = await _client.ListPageAsync(_connection, singleOption, cancellationToken).ConfigureAwait(false);
        if (!page.IsSuccess)
        {
            return ServiceNowResult<dynamic?>.Failure(
                page.Error?.Kind ?? ServiceNowErrorKind.ApiError,
                page.Error?.Message,
                page.Error?.Detail,
                page.StatusCode,
                page.Error?.ServerStatus,
                page.RawJson);
        }

        dynamic? first = page.Items.Count > 0 ? page.Items[0] : null;
        return ServiceNowResult<dynamic?>.Success(first, page.StatusCode ?? HttpStatusCode.OK, page.RawJson);
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<ServiceNowPageResult<dynamic>> StreamPagesAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (_translationError is not null)
        {
            yield return new ServiceNowPageResult<dynamic>(
                false,
                null,
                Array.Empty<dynamic>(),
                null,
                PaginationLinks.Empty,
                _translationError);
            yield break;
        }

        await foreach (ServiceNowPageResult<dynamic> page in _client.StreamPagesAsync(_connection, _options, cancellationToken).ConfigureAwait(false))
        {
            yield return page;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<ServiceNowResult<dynamic>> StreamRecordsAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (_translationError is not null)
        {
            yield return ServiceNowResult<dynamic>.Failure(
                _translationError.Kind,
                _translationError.Message,
                _translationError.Detail);
            yield break;
        }

        await foreach (ServiceNowResult<dynamic> record in _client.StreamRecordsAsync(_connection, _options, cancellationToken).ConfigureAwait(false))
        {
            yield return record;
        }
    }

    private ServiceNowDynamicQueryable AppendOrderClause(string fieldName, bool descending)
    {
        if (string.IsNullOrWhiteSpace(fieldName))
        {
            return this;
        }

        string prefix = descending ? "^ORDERBYDESC" : "^ORDERBY";
        string combinedQuery = string.IsNullOrWhiteSpace(_options.Query)
            ? $"{prefix.TrimStart('^')}{fieldName}"
            : $"{_options.Query}{prefix}{fieldName}";

        return new ServiceNowDynamicQueryable(_client, _connection, _options with { Query = combinedQuery }, _translationError);
    }
}
