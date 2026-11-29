namespace Blacus.ServiceNowTableAPIWrapper.Stateful;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Blacus.ServiceNowTableAPIWrapper.Abstractions;
using Blacus.ServiceNowTableAPIWrapper.Authentication;
using Blacus.ServiceNowTableAPIWrapper.Models;

/// <summary>
/// Implements the Tier 2 stateful ServiceNow Table API client. Binds a <see cref="ServiceNowConnection"/>
/// and delegates all operations directly to <see cref="IServiceNowStatelessClient"/>.
/// </summary>
public class ServiceNowTableClient : IServiceNowClient
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ServiceNowTableClient"/> class.
    /// </summary>
    /// <param name="connection">The bound ServiceNow connection.</param>
    /// <param name="statelessClient">The underlying stateless client.</param>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="connection"/> or <paramref name="statelessClient"/> is null.</exception>
    public ServiceNowTableClient(ServiceNowConnection connection, IServiceNowStatelessClient statelessClient)
    {
        Connection = connection ?? throw new ArgumentNullException(nameof(connection));
        Stateless = statelessClient ?? throw new ArgumentNullException(nameof(statelessClient));
    }

    /// <inheritdoc />
    public ServiceNowConnection Connection { get; }

    /// <inheritdoc />
    public IServiceNowStatelessClient Stateless { get; }

    /// <inheritdoc />
    public IServiceNowQueryable<T> Query<T>(TableRequestOptions? options = null) where T : class, IServiceNowRecord =>
        Stateless.Query<T>(Connection, options);

    /// <inheritdoc />
    public IServiceNowDynamicQueryable Query(TableRequestOptions options) =>
        Stateless.Query(Connection, options);

    /// <inheritdoc />
    public Task<ServiceNowResult<T>> GetByIdAsync<T>(string sysId, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
        Stateless.GetByIdAsync<T>(Connection, sysId, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowResult<dynamic>> GetByIdAsync(string sysId, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
        Stateless.GetByIdAsync(Connection, sysId, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowResult<T>> GetByLinkAsync<T>(ReferenceLink<T> link, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
        Stateless.GetByLinkAsync<T>(Connection, link, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowResult<dynamic>> GetByLinkAsync(ReferenceLink link, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
        Stateless.GetByLinkAsync(Connection, link, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowResult<T>> GetByUriAsync<T>(Uri recordUri, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
        Stateless.GetByUriAsync<T>(Connection, recordUri, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowResult<dynamic>> GetByUriAsync(Uri recordUri, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
        Stateless.GetByUriAsync(Connection, recordUri, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowPageResult<T>> ListPageAsync<T>(TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
        Stateless.ListPageAsync<T>(Connection, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowPageResult<dynamic>> ListPageAsync(TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
        Stateless.ListPageAsync(Connection, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowPageResult<T>> ListPageByUriAsync<T>(Uri pageUri, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
        Stateless.ListPageByUriAsync<T>(Connection, pageUri, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowPageResult<dynamic>> ListPageByUriAsync(Uri pageUri, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
        Stateless.ListPageByUriAsync(Connection, pageUri, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowResult<IReadOnlyList<T>>> ListAllAsync<T>(TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
        Stateless.ListAllAsync<T>(Connection, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowResult<IReadOnlyList<dynamic>>> ListAllAsync(TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
        Stateless.ListAllAsync(Connection, options, cancellationToken);

    /// <inheritdoc />
    public IAsyncEnumerable<ServiceNowPageResult<T>> StreamPagesAsync<T>(TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
        Stateless.StreamPagesAsync<T>(Connection, options, cancellationToken);

    /// <inheritdoc />
    public IAsyncEnumerable<ServiceNowPageResult<dynamic>> StreamPagesAsync(TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
        Stateless.StreamPagesAsync(Connection, options, cancellationToken);

    /// <inheritdoc />
    public IAsyncEnumerable<ServiceNowResult<T>> StreamRecordsAsync<T>(TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
        Stateless.StreamRecordsAsync<T>(Connection, options, cancellationToken);

    /// <inheritdoc />
    public IAsyncEnumerable<ServiceNowResult<dynamic>> StreamRecordsAsync(TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
        Stateless.StreamRecordsAsync(Connection, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowResult<T>> CreateAsync<T>(T record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
        Stateless.CreateAsync<T>(Connection, record, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowResult<dynamic>> CreateAsync(dynamic record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
        Stateless.CreateAsync(Connection, (object)record, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowResult<T>> PatchAsync<T>(string sysId, object partialPayload, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
        Stateless.PatchAsync<T>(Connection, sysId, partialPayload, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowResult<dynamic>> PatchAsync(string sysId, object partialPayload, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
        Stateless.PatchAsync(Connection, sysId, partialPayload, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowResult<T>> PatchAsync<T>(T record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
        Stateless.PatchAsync<T>(Connection, record, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowResult<dynamic>> PatchAsync(dynamic record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
        Stateless.PatchAsync(Connection, (object)record, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowResult<T>> ReplaceAsync<T>(T record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
        Stateless.ReplaceAsync<T>(Connection, record, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowResult<dynamic>> ReplaceAsync(dynamic record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
        Stateless.ReplaceAsync(Connection, (object)record, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowResult<T>> UpsertAsync<T>(T record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
        Stateless.UpsertAsync<T>(Connection, record, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowResult<dynamic>> UpsertAsync(dynamic record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
        Stateless.UpsertAsync(Connection, (object)record, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowDeleteResult> DeleteAsync<T>(string sysId, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
        Stateless.DeleteAsync<T>(Connection, sysId, options, cancellationToken);

    /// <inheritdoc />
    public Task<ServiceNowDeleteResult> DeleteAsync(string sysId, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
        Stateless.DeleteAsync(Connection, sysId, options, cancellationToken);
}
