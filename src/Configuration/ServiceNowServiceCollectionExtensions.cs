namespace Blacus.ServiceNowTableAPIWrapper.Configuration;

using System;
using System.Net.Http;
using Blacus.ServiceNowTableAPIWrapper.Abstractions;
using Blacus.ServiceNowTableAPIWrapper.Authentication;
using Blacus.ServiceNowTableAPIWrapper.Stateful;
using Blacus.ServiceNowTableAPIWrapper.Stateless;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

/// <summary>
/// Dependency Injection extension methods for registering ServiceNow Table API clients in an <see cref="IServiceCollection"/>.
/// </summary>
public static class ServiceNowServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Tier 1 <see cref="IServiceNowStatelessClient"/> backed by <see cref="IHttpClientFactory"/>
    /// and the <see cref="IServiceNowClientFactory"/> in the service collection.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Optional configuration action for <see cref="ServiceNowTransportOptions"/>.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="services"/> is null.</exception>
    public static IServiceCollection AddServiceNowStatelessClient(
        this IServiceCollection services,
        Action<ServiceNowTransportOptions>? configure = null)
    {
        if (services is null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        if (configure is not null)
        {
            services.Configure(configure);
        }
        else
        {
            services.TryAddSingleton(Options.Create(new ServiceNowTransportOptions()));
        }

        services.AddHttpClient<IServiceNowStatelessClient, ServiceNowStatelessClient>((sp, client) =>
        {
            ServiceNowTransportOptions options = sp.GetService<IOptions<ServiceNowTransportOptions>>()?.Value
                ?? new ServiceNowTransportOptions();
            client.Timeout = options.Timeout;
        })
        .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            UseCookies = false
        });

        services.TryAddSingleton<IServiceNowClientFactory, ServiceNowClientFactory>();

        return services;
    }

    /// <summary>
    /// Registers both the Tier 1 <see cref="IServiceNowStatelessClient"/> and a default bound Tier 2 <see cref="IServiceNowTableClient"/>
    /// configured with the specified <see cref="ServiceNowConnection"/>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="connection">The target ServiceNow connection.</param>
    /// <param name="configure">Optional configuration action for <see cref="ServiceNowTransportOptions"/>.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="services"/> or <paramref name="connection"/> is null.</exception>
    public static IServiceCollection AddServiceNowClient(
        this IServiceCollection services,
        ServiceNowConnection connection,
        Action<ServiceNowTransportOptions>? configure = null)
    {
        if (services is null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        if (connection is null)
        {
            throw new ArgumentNullException(nameof(connection));
        }

        services.AddServiceNowStatelessClient(configure);
        services.TryAddSingleton(connection);
        services.TryAddTransient<IServiceNowTableClient>(sp =>
        {
            IServiceNowStatelessClient stateless = sp.GetRequiredService<IServiceNowStatelessClient>();
            return new ServiceNowTableClient(connection, stateless);
        });

        return services;
    }
}
