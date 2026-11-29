namespace Blacus.ServiceNowTableAPIWrapper.Tests;

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Blacus.ServiceNowTableAPIWrapper.Authentication;
using Blacus.ServiceNowTableAPIWrapper.Configuration;
using Blacus.ServiceNowTableAPIWrapper.Models;
using Blacus.ServiceNowTableAPIWrapper.Stateless;
using Xunit;

public sealed class StatelessClientTests
{
    private static readonly ServiceNowConnection TestConnection = new(
        new Uri("https://instance.service-now.com"),
        new BasicCredentialProvider("admin", "secret"));

    [Fact]
    public async Task GetByIdAsync_Success_ReturnsHydratedRecord()
    {
        string json = """
        {
            "result": {
                "sys_id": "inc_999",
                "number": "INC0010999",
                "short_description": "Network Outage",
                "active": true
            }
        }
        """;

        var handler = new MockHttpMessageHandler(req =>
        {
            Assert.Equal(HttpMethod.Get, req.Method);
            Assert.Contains("/api/now/table/incident/inc_999", req.RequestUri!.ToString());
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        });

        var client = new ServiceNowStatelessClient(new HttpClient(handler));
        var connection = TestConnection;

        ServiceNowResult<TestIncident> result = await client.GetByIdAsync<TestIncident>(connection, "inc_999");

        Assert.True(result.IsSuccess);
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.NotNull(result.Value);
        Assert.Equal("inc_999", result.Value.SysId);
        Assert.Equal("Network Outage", result.Value.ShortDescription);
    }

    [Fact]
    public async Task GetByIdAsync_400Error_ReturnsApiErrorWithoutThrowing()
    {
        string errorJson = """
        {
            "error": {
                "message": "Invalid table specified",
                "detail": "Table non_existent does not exist."
            },
            "status": "failure"
        }
        """;

        var handler = new MockHttpMessageHandler(req => new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent(errorJson, Encoding.UTF8, "application/json")
        });

        var client = new ServiceNowStatelessClient(new HttpClient(handler));
        var connection = TestConnection;

        ServiceNowResult<TestIncident> result = await client.GetByIdAsync<TestIncident>(connection, "bad_id");

        Assert.False(result.IsSuccess);
        Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
        Assert.NotNull(result.Error);
        Assert.Equal(ServiceNowErrorKind.ApiError, result.Error.Kind);
        Assert.Equal("Invalid table specified", result.Error.Message);
        Assert.Equal("Table non_existent does not exist.", result.Error.Detail);
    }

    [Fact]
    public async Task GetByIdAsync_502HtmlProxy_ReturnsHttpProtocolError()
    {
        string htmlBody = "<html><body>502 Bad Gateway</body></html>";

        var handler = new MockHttpMessageHandler(req => new HttpResponseMessage(HttpStatusCode.BadGateway)
        {
            Content = new StringContent(htmlBody, Encoding.UTF8, "text/html")
        });

        var client = new ServiceNowStatelessClient(new HttpClient(handler));
        var connection = TestConnection;

        ServiceNowResult<TestIncident> result = await client.GetByIdAsync<TestIncident>(connection, "inc_1");

        Assert.False(result.IsSuccess);
        Assert.Equal(HttpStatusCode.BadGateway, result.StatusCode);
        Assert.NotNull(result.Error);
        Assert.Equal(ServiceNowErrorKind.HttpProtocolError, result.Error.Kind);
    }

    [Fact]
    public async Task ListPageAsync_ParsesPaginationHeadersAndTotalCount()
    {
        string json = """
        {
            "result": [
                { "sys_id": "1", "number": "INC001" },
                { "sys_id": "2", "number": "INC002" }
            ]
        }
        """;

        var handler = new MockHttpMessageHandler(req =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
            response.Headers.Add("Link", "<https://instance.service-now.com/api/now/table/incident?sysparm_offset=10>; rel=\"next\", <https://instance.service-now.com/api/now/table/incident?sysparm_offset=0>; rel=\"first\"");
            response.Headers.Add("X-Total-Count", "42");
            return response;
        });

        var client = new ServiceNowStatelessClient(new HttpClient(handler));
        var connection = TestConnection;

        ServiceNowPageResult<TestIncident> page = await client.ListPageAsync<TestIncident>(connection);

        Assert.True(page.IsSuccess);
        Assert.Equal(2, page.Items.Count);
        Assert.Equal(42, page.TotalCount);
        Assert.True(page.HasNextPage);
        Assert.NotNull(page.Links.Next);
        Assert.NotNull(page.Links.First);
    }

    [Fact]
    public async Task CreateAsync_AppendsShapeControllingParametersToUri()
    {
        string responseJson = """
        {
            "result": {
                "sys_id": "created_1",
                "short_description": "New Issue"
            }
        }
        """;

        Uri? capturedUri = null;
        var handler = new MockHttpMessageHandler(req =>
        {
            capturedUri = req.RequestUri;
            return new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent(responseJson, Encoding.UTF8, "application/json")
            };
        });

        var client = new ServiceNowStatelessClient(new HttpClient(handler));
        var connection = TestConnection;

        var incident = new TestIncident { ShortDescription = "New Issue" };
        ServiceNowResult<TestIncident> result = await client.CreateAsync(connection, incident);

        Assert.True(result.IsSuccess);
        Assert.NotNull(capturedUri);
        // Rule 6: Shape controlling parameters must be present on write URI
        Assert.Contains("sysparm_display_value=all", capturedUri.Query);
    }

    [Fact]
    public async Task ReferenceLink_EagerLoading_BatchLoadsReferencedRecords()
    {
        string incidentJson = """
        {
            "result": [
                {
                    "sys_id": "inc_1",
                    "short_description": "Ticket 1",
                    "caller_id": {
                        "value": "user_1",
                        "display_value": "User One",
                        "link": "https://instance.service-now.com/api/now/table/sys_user/user_1"
                    }
                }
            ]
        }
        """;

        string userBatchJson = """
        {
            "result": [
                {
                    "sys_id": "user_1",
                    "user_name": "user.one",
                    "email": "user1@acme.com"
                }
            ]
        }
        """;

        var handler = new MockHttpMessageHandler(req =>
        {
            string url = req.RequestUri!.ToString();
            if (url.Contains("/api/now/table/incident"))
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(incidentJson, Encoding.UTF8, "application/json")
                };
            }

            if (url.Contains("/api/now/table/sys_user") && url.Contains("sys_idINuser_1"))
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(userBatchJson, Encoding.UTF8, "application/json")
                };
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });

        var client = new ServiceNowStatelessClient(new HttpClient(handler));
        var connection = TestConnection;

        ServiceNowPageResult<TestIncident> page = await client.ListPageAsync<TestIncident>(connection);

        Assert.True(page.IsSuccess);
        Assert.Single(page.Items);

        TestIncident item = page.Items[0];
        Assert.NotNull(item.Caller);
        // Eager-loaded via [ServiceNowEagerLoad]
        Assert.NotNull(item.Caller.Record);
        Assert.Equal("user_1", item.Caller.Record.SysId);
        Assert.Equal("user.one", item.Caller.Record.UserName);
        Assert.Equal("user1@acme.com", item.Caller.Record.Email);
    }

    [Fact]
    public async Task DeleteAsync_MissingSysId_ReturnsInvalidRequestWithoutThrowing()
    {
        var client = new ServiceNowStatelessClient(new HttpClient(new MockHttpMessageHandler(r => new HttpResponseMessage(HttpStatusCode.OK))));
        var connection = TestConnection;

        ServiceNowDeleteResult result = await client.DeleteAsync<TestIncident>(connection, "");
        Assert.False(result.IsSuccess);
        Assert.Equal(ServiceNowErrorKind.InvalidRequest, result.Error?.Kind);
    }
}
