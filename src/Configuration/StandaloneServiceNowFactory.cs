namespace Blacus.ServiceNowTableAPIWrapper.Configuration;

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Blacus.ServiceNowTableAPIWrapper.Abstractions;
using Blacus.ServiceNowTableAPIWrapper.Authentication;
using Blacus.ServiceNowTableAPIWrapper.Models;
using Blacus.ServiceNowTableAPIWrapper.Stateful;
using Blacus.ServiceNowTableAPIWrapper.Stateless;

/// <summary>
/// Provides factory methods for creating standalone, socket-safe, disposable ServiceNow clients
/// outside of a Dependency Injection container.
/// </summary>
public static class StandaloneServiceNowFactory
{
    /// <summary>
    /// Creates a standalone, disposable <see cref="IStandaloneServiceNowStatelessClient"/>
    /// backed by a <see cref="SocketsHttpHandler"/> with pooled connection lifetime and cookies disabled.
    /// </summary>
    /// <param name="options">Optional transport options.</param>
    /// <returns>A disposable stateless client wrapper.</returns>
    public static IStandaloneServiceNowStatelessClient CreateStateless(ServiceNowTransportOptions? options = null)
    {
        ServiceNowTransportOptions effectiveOptions = options ?? new ServiceNowTransportOptions();

        var handler = new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            UseCookies = false
        };

        var httpClient = new HttpClient(handler, disposeHandler: true)
        {
            Timeout = effectiveOptions.Timeout
        };

        var innerClient = new ServiceNowStatelessClient(httpClient, effectiveOptions);
        return new StandaloneStatelessClient(innerClient, httpClient);
    }

    /// <summary>
    /// Creates a standalone, disposable <see cref="IStandaloneServiceNowClient"/> bound to the specified connection.
    /// </summary>
    /// <param name="connection">The target ServiceNow connection.</param>
    /// <param name="options">Optional transport options.</param>
    /// <returns>A disposable bound client wrapper.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="connection"/> is null.</exception>
    public static IStandaloneServiceNowClient CreateClient(ServiceNowConnection connection, ServiceNowTransportOptions? options = null)
    {
        if (connection is null)
        {
            throw new ArgumentNullException(nameof(connection));
        }

        IStandaloneServiceNowStatelessClient stateless = CreateStateless(options);
        var innerClient = new ServiceNowTableClient(connection, stateless);
        return new StandaloneClient(innerClient, stateless);
    }

    private sealed class StandaloneStatelessClient : IStandaloneServiceNowStatelessClient
    {
        private readonly IServiceNowStatelessClient _inner;
        private readonly HttpClient _httpClient;
        private bool _disposed;

        public StandaloneStatelessClient(IServiceNowStatelessClient inner, HttpClient httpClient)
        {
            _inner = inner;
            _httpClient = httpClient;
        }

        public IServiceNowQueryable<T> Query<T>(ServiceNowConnection connection, TableRequestOptions? options = null) where T : class, IServiceNowRecord =>
            _inner.Query<T>(connection, options);

        public IServiceNowDynamicQueryable Query(ServiceNowConnection connection, TableRequestOptions options) =>
            _inner.Query(connection, options);

        public Task<ServiceNowResult<T>> GetByIdAsync<T>(ServiceNowConnection connection, string sysId, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.GetByIdAsync<T>(connection, sysId, options, cancellationToken);

        public Task<ServiceNowResult<dynamic>> GetByIdAsync(ServiceNowConnection connection, string sysId, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.GetByIdAsync(connection, sysId, options, cancellationToken);

        public Task<ServiceNowResult<T>> GetByLinkAsync<T>(ServiceNowConnection connection, ReferenceLink<T> link, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.GetByLinkAsync<T>(connection, link, options, cancellationToken);

        public Task<ServiceNowResult<dynamic>> GetByLinkAsync(ServiceNowConnection connection, ReferenceLink link, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.GetByLinkAsync(connection, link, options, cancellationToken);

        public Task<ServiceNowResult<T>> GetByUriAsync<T>(ServiceNowConnection connection, Uri recordUri, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.GetByUriAsync<T>(connection, recordUri, options, cancellationToken);

        public Task<ServiceNowResult<dynamic>> GetByUriAsync(ServiceNowConnection connection, Uri recordUri, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.GetByUriAsync(connection, recordUri, options, cancellationToken);

        public Task<ServiceNowPageResult<T>> ListPageAsync<T>(ServiceNowConnection connection, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.ListPageAsync<T>(connection, options, cancellationToken);

        public Task<ServiceNowPageResult<dynamic>> ListPageAsync(ServiceNowConnection connection, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.ListPageAsync(connection, options, cancellationToken);

        public Task<ServiceNowPageResult<T>> ListPageByUriAsync<T>(ServiceNowConnection connection, Uri pageUri, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.ListPageByUriAsync<T>(connection, pageUri, options, cancellationToken);

        public Task<ServiceNowPageResult<dynamic>> ListPageByUriAsync(ServiceNowConnection connection, Uri pageUri, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.ListPageByUriAsync(connection, pageUri, options, cancellationToken);

        public Task<ServiceNowResult<IReadOnlyList<T>>> ListAllAsync<T>(ServiceNowConnection connection, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.ListAllAsync<T>(connection, options, cancellationToken);

        public Task<ServiceNowResult<IReadOnlyList<dynamic>>> ListAllAsync(ServiceNowConnection connection, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.ListAllAsync(connection, options, cancellationToken);

        public IAsyncEnumerable<ServiceNowPageResult<T>> StreamPagesAsync<T>(ServiceNowConnection connection, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.StreamPagesAsync<T>(connection, options, cancellationToken);

        public IAsyncEnumerable<ServiceNowPageResult<dynamic>> StreamPagesAsync(ServiceNowConnection connection, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.StreamPagesAsync(connection, options, cancellationToken);

        public IAsyncEnumerable<ServiceNowResult<T>> StreamRecordsAsync<T>(ServiceNowConnection connection, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.StreamRecordsAsync<T>(connection, options, cancellationToken);

        public IAsyncEnumerable<ServiceNowResult<dynamic>> StreamRecordsAsync(ServiceNowConnection connection, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.StreamRecordsAsync(connection, options, cancellationToken);

        public Task<ServiceNowResult<T>> CreateAsync<T>(ServiceNowConnection connection, T record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.CreateAsync<T>(connection, record, options, cancellationToken);

        public Task<ServiceNowResult<dynamic>> CreateAsync(ServiceNowConnection connection, dynamic record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.CreateAsync(connection, (object)record, options, cancellationToken);

        public Task<ServiceNowResult<T>> PatchAsync<T>(ServiceNowConnection connection, string sysId, object partialPayload, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.PatchAsync<T>(connection, sysId, partialPayload, options, cancellationToken);

        public Task<ServiceNowResult<dynamic>> PatchAsync(ServiceNowConnection connection, string sysId, object partialPayload, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.PatchAsync(connection, sysId, partialPayload, options, cancellationToken);

        public Task<ServiceNowResult<T>> PatchAsync<T>(ServiceNowConnection connection, T record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.PatchAsync<T>(connection, record, options, cancellationToken);

        public Task<ServiceNowResult<dynamic>> PatchAsync(ServiceNowConnection connection, dynamic record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.PatchAsync(connection, (object)record, options, cancellationToken);

        public Task<ServiceNowResult<T>> ReplaceAsync<T>(ServiceNowConnection connection, T record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.ReplaceAsync<T>(connection, record, options, cancellationToken);

        public Task<ServiceNowResult<dynamic>> ReplaceAsync(ServiceNowConnection connection, dynamic record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.ReplaceAsync(connection, (object)record, options, cancellationToken);

        public Task<ServiceNowResult<T>> UpsertAsync<T>(ServiceNowConnection connection, T record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.UpsertAsync<T>(connection, record, options, cancellationToken);

        public Task<ServiceNowResult<dynamic>> UpsertAsync(ServiceNowConnection connection, dynamic record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.UpsertAsync(connection, (object)record, options, cancellationToken);

        public Task<ServiceNowDeleteResult> DeleteAsync<T>(ServiceNowConnection connection, string sysId, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.DeleteAsync<T>(connection, sysId, options, cancellationToken);

        public Task<ServiceNowDeleteResult> DeleteAsync(ServiceNowConnection connection, string sysId, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.DeleteAsync(connection, sysId, options, cancellationToken);

        public void Dispose()
        {
            if (!_disposed)
            {
                _httpClient.Dispose();
                _disposed = true;
            }
        }
    }

    private sealed class StandaloneClient : IStandaloneServiceNowClient
    {
        private readonly IServiceNowTableClient _inner;
        private readonly IDisposable _disposableStateless;
        private bool _disposed;

        public StandaloneClient(IServiceNowTableClient inner, IDisposable disposableStateless)
        {
            _inner = inner;
            _disposableStateless = disposableStateless;
        }

        public ServiceNowConnection Connection => _inner.Connection;
        public IServiceNowStatelessClient Stateless => _inner.Stateless;

        public IServiceNowQueryable<T> Query<T>(TableRequestOptions? options = null) where T : class, IServiceNowRecord =>
            _inner.Query<T>(options);

        public IServiceNowDynamicQueryable Query(TableRequestOptions options) =>
            _inner.Query(options);

        public Task<ServiceNowResult<T>> GetByIdAsync<T>(string sysId, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.GetByIdAsync<T>(sysId, options, cancellationToken);

        public Task<ServiceNowResult<dynamic>> GetByIdAsync(string sysId, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.GetByIdAsync(sysId, options, cancellationToken);

        public Task<ServiceNowResult<T>> GetByLinkAsync<T>(ReferenceLink<T> link, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.GetByLinkAsync<T>(link, options, cancellationToken);

        public Task<ServiceNowResult<dynamic>> GetByLinkAsync(ReferenceLink link, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.GetByLinkAsync(link, options, cancellationToken);

        public Task<ServiceNowResult<T>> GetByUriAsync<T>(Uri recordUri, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.GetByUriAsync<T>(recordUri, options, cancellationToken);

        public Task<ServiceNowResult<dynamic>> GetByUriAsync(Uri recordUri, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.GetByUriAsync(recordUri, options, cancellationToken);

        public Task<ServiceNowPageResult<T>> ListPageAsync<T>(TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.ListPageAsync<T>(options, cancellationToken);

        public Task<ServiceNowPageResult<dynamic>> ListPageAsync(TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.ListPageAsync(options, cancellationToken);

        public Task<ServiceNowPageResult<T>> ListPageByUriAsync<T>(Uri pageUri, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.ListPageByUriAsync<T>(pageUri, options, cancellationToken);

        public Task<ServiceNowPageResult<dynamic>> ListPageByUriAsync(Uri pageUri, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.ListPageByUriAsync(pageUri, options, cancellationToken);

        public Task<ServiceNowResult<IReadOnlyList<T>>> ListAllAsync<T>(TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.ListAllAsync<T>(options, cancellationToken);

        public Task<ServiceNowResult<IReadOnlyList<dynamic>>> ListAllAsync(TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.ListAllAsync(options, cancellationToken);

        public IAsyncEnumerable<ServiceNowPageResult<T>> StreamPagesAsync<T>(TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.StreamPagesAsync<T>(options, cancellationToken);

        public IAsyncEnumerable<ServiceNowPageResult<dynamic>> StreamPagesAsync(TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.StreamPagesAsync(options, cancellationToken);

        public IAsyncEnumerable<ServiceNowResult<T>> StreamRecordsAsync<T>(TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.StreamRecordsAsync<T>(options, cancellationToken);

        public IAsyncEnumerable<ServiceNowResult<dynamic>> StreamRecordsAsync(TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.StreamRecordsAsync(options, cancellationToken);

        public Task<ServiceNowResult<T>> CreateAsync<T>(T record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.CreateAsync<T>(record, options, cancellationToken);

        public Task<ServiceNowResult<dynamic>> CreateAsync(dynamic record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.CreateAsync((object)record, options, cancellationToken);

        public Task<ServiceNowResult<T>> PatchAsync<T>(string sysId, object partialPayload, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.PatchAsync<T>(sysId, partialPayload, options, cancellationToken);

        public Task<ServiceNowResult<dynamic>> PatchAsync(string sysId, object partialPayload, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.PatchAsync(sysId, partialPayload, options, cancellationToken);

        public Task<ServiceNowResult<T>> PatchAsync<T>(T record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.PatchAsync<T>(record, options, cancellationToken);

        public Task<ServiceNowResult<dynamic>> PatchAsync(dynamic record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.PatchAsync((object)record, options, cancellationToken);

        public Task<ServiceNowResult<T>> ReplaceAsync<T>(T record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.ReplaceAsync<T>(record, options, cancellationToken);

        public Task<ServiceNowResult<dynamic>> ReplaceAsync(dynamic record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.ReplaceAsync((object)record, options, cancellationToken);

        public Task<ServiceNowResult<T>> UpsertAsync<T>(T record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.UpsertAsync<T>(record, options, cancellationToken);

        public Task<ServiceNowResult<dynamic>> UpsertAsync(dynamic record, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.UpsertAsync((object)record, options, cancellationToken);

        public Task<ServiceNowDeleteResult> DeleteAsync<T>(string sysId, TableRequestOptions? options = null, CancellationToken cancellationToken = default) where T : class, IServiceNowRecord =>
            _inner.DeleteAsync<T>(sysId, options, cancellationToken);

        public Task<ServiceNowDeleteResult> DeleteAsync(string sysId, TableRequestOptions? options = null, CancellationToken cancellationToken = default) =>
            _inner.DeleteAsync(sysId, options, cancellationToken);

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposableStateless.Dispose();
                _disposed = true;
            }
        }
    }
}
