namespace Blacus.ServiceNowTableAPIWrapper.Stateful;

using System;
using Blacus.ServiceNowTableAPIWrapper.Abstractions;
using Blacus.ServiceNowTableAPIWrapper.Authentication;

/// <summary>
/// Factory for creating bound <see cref="IServiceNowTableClient"/> instances backed by a shared <see cref="IServiceNowStatelessClient"/>.
/// </summary>
public sealed class ServiceNowClientFactory : IServiceNowClientFactory
{
    private readonly IServiceNowStatelessClient _statelessClient;

    /// <summary>
    /// Initializes a new instance of the <see cref="ServiceNowClientFactory"/> class.
    /// </summary>
    /// <param name="statelessClient">The underlying stateless client.</param>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="statelessClient"/> is null.</exception>
    public ServiceNowClientFactory(IServiceNowStatelessClient statelessClient)
    {
        _statelessClient = statelessClient ?? throw new ArgumentNullException(nameof(statelessClient));
    }

    /// <inheritdoc />
    public IServiceNowTableClient CreateClient(ServiceNowConnection connection)
    {
        if (connection is null)
        {
            throw new ArgumentNullException(nameof(connection));
        }

        return new ServiceNowTableClient(connection, _statelessClient);
    }
}
