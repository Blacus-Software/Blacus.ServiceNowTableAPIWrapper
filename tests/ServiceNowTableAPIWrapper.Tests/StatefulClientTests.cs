namespace Blacus.ServiceNowTableAPIWrapper.Tests;

using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Blacus.ServiceNowTableAPIWrapper.Abstractions;
using Blacus.ServiceNowTableAPIWrapper.Authentication;
using Blacus.ServiceNowTableAPIWrapper.Models;
using Blacus.ServiceNowTableAPIWrapper.Stateful;
using Xunit;

public sealed class StatefulClientTests
{
    [Fact]
    public void StatefulAssembly_DoesNotReferenceHttpOrJsonNamespaces()
    {
        Type clientType = typeof(ServiceNowClient);
        Assembly assembly = clientType.Assembly;

        Type[] statefulTypes = assembly.GetTypes()
            .Where(t => t.Namespace?.Contains("Stateful") == true)
            .ToArray();

        Assert.NotEmpty(statefulTypes);

        foreach (Type type in statefulTypes)
        {
            // Check method parameters and return types
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
            {
                Assert.DoesNotContain("System.Net.Http", method.ReturnType.FullName ?? string.Empty);
                Assert.DoesNotContain("System.Text.Json", method.ReturnType.FullName ?? string.Empty);

                foreach (ParameterInfo param in method.GetParameters())
                {
                    Assert.DoesNotContain("System.Net.Http", param.ParameterType.FullName ?? string.Empty);
                    Assert.DoesNotContain("System.Text.Json", param.ParameterType.FullName ?? string.Empty);
                }
            }

            // Check fields and properties
            foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
            {
                Assert.DoesNotContain("System.Net.Http", field.FieldType.FullName ?? string.Empty);
                Assert.DoesNotContain("System.Text.Json", field.FieldType.FullName ?? string.Empty);
            }
        }
    }

    [Fact]
    public async Task ServiceNowClient_DelegatesCallsToStatelessWithBoundConnection()
    {
        var connection = new ServiceNowConnection(new Uri("https://test.service-now.com"), new BasicCredentialProvider("admin", "secret"));
        var handler = new MockHttpMessageHandler(req =>
        {
            string json = """{ "result": { "sys_id": "stateful_1", "number": "INC999" } }""";
            return new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new System.Net.Http.StringContent(json, System.Text.Encoding.UTF8, "application/json")
            };
        });

        var stateless = new Blacus.ServiceNowTableAPIWrapper.Stateless.ServiceNowStatelessClient(
            new System.Net.Http.HttpClient(handler));

        var client = new ServiceNowClient(connection, stateless);

        Assert.Same(connection, client.Connection);
        Assert.Same(stateless, client.Stateless);

        ServiceNowResult<TestIncident> result = await client.GetByIdAsync<TestIncident>("stateful_1");

        Assert.True(result.IsSuccess);
        Assert.Equal("stateful_1", result.Value?.SysId);
        Assert.Single(handler.SentRequests);
        Assert.Contains("/api/now/table/incident/stateful_1", handler.SentRequests[0].RequestUri!.ToString());
    }

    [Fact]
    public void ServiceNowClientFactory_CreatesClientBoundToConnection()
    {
        var connection = new ServiceNowConnection(new Uri("https://test.service-now.com"), new BasicCredentialProvider("admin", "secret"));
        var stateless = new Blacus.ServiceNowTableAPIWrapper.Stateless.ServiceNowStatelessClient(
            new System.Net.Http.HttpClient(new MockHttpMessageHandler(r => new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK))));

        var factory = new ServiceNowClientFactory(stateless);
        IServiceNowTableClient client = factory.CreateClient(connection);

        Assert.NotNull(client);
        Assert.Same(connection, client.Connection);
        Assert.Same(stateless, client.Stateless);
    }
}
