namespace Blacus.ServiceNowTableAPIWrapper.Tests;

using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Text.Json;
using Blacus.ServiceNowTableAPIWrapper.Models;
using Blacus.ServiceNowTableAPIWrapper.Serialization;
using Xunit;

public sealed class SerializationTests
{
    [Fact]
    public void DynamicRecordConverter_MaterializesAsExpandoObjectWithoutJsonElementLeak()
    {
        string json = """
        {
            "sys_id": "abc123",
            "active": true,
            "count": 42,
            "score": 3.14,
            "items": ["apple", "banana"],
            "nested": {
                "key": "value"
            }
        }
        """;

        dynamic? result = JsonSerializer.Deserialize<dynamic>(json, ServiceNowJsonOptions.Default);

        Assert.NotNull(result);
        Assert.IsType<ExpandoObject>((object)result!);

        var dict = (IDictionary<string, object?>)result;
        Assert.Equal("abc123", dict["sys_id"]);
        Assert.Equal(true, dict["active"]);
        Assert.Equal(42L, dict["count"]);
        Assert.Equal(3.14, dict["score"]);

        Assert.IsType<List<object?>>(dict["items"]);
        Assert.IsType<ExpandoObject>(dict["nested"]);

        // Verify zero JsonElement leakage
        Assert.False(dict["sys_id"] is JsonElement);
        Assert.False(dict["items"] is JsonElement);
        Assert.False(dict["nested"] is JsonElement);
    }

    [Fact]
    public void ServiceNowBoolConverter_ParsesBothStringAndBooleanTokens()
    {
        string jsonTrueStr = "\"true\"";
        string jsonFalseStr = "\"false\"";
        string jsonTrue = "true";
        string jsonFalse = "false";

        bool b1 = JsonSerializer.Deserialize<bool>(jsonTrueStr, ServiceNowJsonOptions.Default);
        bool b2 = JsonSerializer.Deserialize<bool>(jsonFalseStr, ServiceNowJsonOptions.Default);
        bool b3 = JsonSerializer.Deserialize<bool>(jsonTrue, ServiceNowJsonOptions.Default);
        bool b4 = JsonSerializer.Deserialize<bool>(jsonFalse, ServiceNowJsonOptions.Default);

        Assert.True(b1);
        Assert.False(b2);
        Assert.True(b3);
        Assert.False(b4);
    }

    [Fact]
    public void ServiceNowDateConverters_ParsesEmptyStringAsNull()
    {
        string jsonEmpty = "\"\"";
        DateTime? dt = JsonSerializer.Deserialize<DateTime?>(jsonEmpty, ServiceNowJsonOptions.Default);
        DateTimeOffset? dto = JsonSerializer.Deserialize<DateTimeOffset?>(jsonEmpty, ServiceNowJsonOptions.Default);

        Assert.Null(dt);
        Assert.Null(dto);
    }

    [Fact]
    public void ReferenceLinkConverter_DeserializesCompositeObjectAndBareString()
    {
        string objectJson = """
        {
            "value": "user_123",
            "display_value": "Admin User",
            "link": "https://instance.service-now.com/api/now/table/sys_user/user_123"
        }
        """;

        ReferenceLink? linkObj = JsonSerializer.Deserialize<ReferenceLink>(objectJson, ServiceNowJsonOptions.Default);
        Assert.NotNull(linkObj);
        Assert.Equal("user_123", linkObj.Value);
        Assert.Equal("Admin User", linkObj.DisplayValue);

        string stringJson = "\"user_456\"";
        ReferenceLink? linkStr = JsonSerializer.Deserialize<ReferenceLink>(stringJson, ServiceNowJsonOptions.Default);
        Assert.NotNull(linkStr);
        Assert.Equal("user_456", linkStr.Value);
    }
}
