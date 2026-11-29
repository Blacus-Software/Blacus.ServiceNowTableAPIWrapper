namespace Blacus.ServiceNowTableAPIWrapper.Tests;

using System;
using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Blacus.ServiceNowTableAPIWrapper;
using Blacus.ServiceNowTableAPIWrapper.Authentication;
using Xunit;

public sealed class CredentialTests
{
    [Fact]
    public void BearerToken_BearerStringAndSerialization_WorkCorrectly()
    {
        var cred = new ServiceNowCredentialBearerToken("https://instance.service-now.com", "my-token-123");
        Assert.Equal("Bearer my-token-123", cred.BearerString);

        string json = cred.ToJson();
        Assert.Contains("my-token-123", json);

        var deserialized = ServiceNowCredentialBearerToken.FromJson(json);
        Assert.NotNull(deserialized);
        Assert.Equal("https://instance.service-now.com", deserialized.Url);
        Assert.Equal("my-token-123", deserialized.Token);
        Assert.Equal("Bearer my-token-123", deserialized.BearerString);

        string listJson = $"[{json}]";
        List<ServiceNowCredentialBearerToken>? list = ServiceNowCredentialBearerToken.FromJsonList(listJson);
        Assert.NotNull(list);
        Assert.Single(list);
        Assert.Equal("my-token-123", list[0].Token);
    }

    [Fact]
    public void UsernamePassword_BearerStringAndSerialization_WorkCorrectly()
    {
        var cred = new ServiceNowCredentialUsername("https://instance.service-now.com", "admin", "secret123");
        string expectedBase64 = Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes("admin:secret123"));
        Assert.Equal(expectedBase64, cred.BearerString);

        string json = cred.ToJson();
        Assert.Contains("admin", json);

        var deserialized = ServiceNowCredentialUsername.FromJson(json);
        Assert.NotNull(deserialized);
        Assert.Equal("https://instance.service-now.com", deserialized.Url);
        Assert.Equal("admin", deserialized.Username);
        Assert.Equal("secret123", deserialized.Password);
        Assert.Equal(expectedBase64, deserialized.BearerString);

        string listJson = $"[{json}]";
        List<ServiceNowCredentialUsername>? list = ServiceNowCredentialUsername.FromJsonList(listJson);
        Assert.NotNull(list);
        Assert.Single(list);
        Assert.Equal("admin", list[0].Username);
    }

    [Fact]
    public async Task ServiceNowConnection_WithCredentials_CreatesValidHeaders()
    {
        var bearerCred = new ServiceNowCredentialBearerToken("https://bearer.service-now.com", "token-xyz");
        var bearerConn = new ServiceNowConnection(bearerCred);
        Assert.Equal(new Uri("https://bearer.service-now.com"), bearerConn.InstanceUrl);

        AuthenticationHeaderValue? bearerHeader = await bearerConn.CredentialProvider.GetAuthorizationHeaderAsync();
        Assert.NotNull(bearerHeader);
        Assert.Equal("Bearer", bearerHeader.Scheme);
        Assert.Equal("token-xyz", bearerHeader.Parameter);

        var userCred = new ServiceNowCredentialUsername("https://user.service-now.com", "user", "pass");
        var userConn = new ServiceNowConnection(userCred);
        Assert.Equal(new Uri("https://user.service-now.com"), userConn.InstanceUrl);

        AuthenticationHeaderValue? userHeader = await userConn.CredentialProvider.GetAuthorizationHeaderAsync();
        Assert.NotNull(userHeader);
        Assert.Equal("Basic", userHeader.Scheme);
        Assert.Equal(userCred.BearerString, userHeader.Parameter);
    }
}
