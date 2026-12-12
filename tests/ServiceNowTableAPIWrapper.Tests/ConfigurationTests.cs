namespace Blacus.ServiceNowTableAPIWrapper.Tests;

using System;
using Blacus.ServiceNowTableAPIWrapper.Abstractions;
using Blacus.ServiceNowTableAPIWrapper.Authentication;
using Blacus.ServiceNowTableAPIWrapper.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public sealed class ConfigurationTests
{
    [Fact]
    public void StandaloneServiceNowFactory_CreatesDisposableClients()
    {
        var connection = new ServiceNowConnection(new Uri("https://test.service-now.com"), new BasicCredentialProvider("admin", "secret"));

        using IStandaloneServiceNowStatelessClient stateless = StandaloneServiceNowFactory.CreateStateless();
        Assert.NotNull(stateless);

        using IStandaloneServiceNowClient client = StandaloneServiceNowFactory.CreateClient(connection);
        Assert.NotNull(client);
        Assert.Same(connection, client.Connection);
    }

    [Fact]
    public void DependencyInjection_RegistersClientsAndFactory()
    {
        var services = new ServiceCollection();
        var connection = new ServiceNowConnection(new Uri("https://test.service-now.com"), new BasicCredentialProvider("admin", "secret"));

        services.AddServiceNowClient(connection, options =>
        {
            options.Timeout = TimeSpan.FromSeconds(45);
        });

        ServiceProvider sp = services.BuildServiceProvider();

        var stateless = sp.GetService<IServiceNowStatelessClient>();
        Assert.NotNull(stateless);

        var factory = sp.GetService<IServiceNowClientFactory>();
        Assert.NotNull(factory);

        var client = sp.GetService<IServiceNowTableClient>();
        Assert.NotNull(client);
        Assert.Same(connection, client.Connection);
    }
}
