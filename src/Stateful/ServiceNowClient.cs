namespace Blacus.ServiceNowTableAPIWrapper.Stateful;

using System;
using Blacus.ServiceNowTableAPIWrapper.Abstractions;
using Blacus.ServiceNowTableAPIWrapper.Authentication;

/// <summary>
/// Alias for <see cref="ServiceNowTableClient"/> implementing <see cref="IServiceNowClient"/>.
/// </summary>
public sealed class ServiceNowClient : ServiceNowTableClient
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ServiceNowClient"/> class.
    /// </summary>
    /// <param name="connection">The bound ServiceNow connection.</param>
    /// <param name="statelessClient">The underlying stateless client.</param>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="connection"/> or <paramref name="statelessClient"/> is null.</exception>
    public ServiceNowClient(ServiceNowConnection connection, IServiceNowStatelessClient statelessClient)
        : base(connection, statelessClient)
    {
    }
}
