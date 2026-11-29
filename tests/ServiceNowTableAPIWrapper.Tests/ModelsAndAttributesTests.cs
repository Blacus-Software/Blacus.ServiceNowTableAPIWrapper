namespace Blacus.ServiceNowTableAPIWrapper.Tests;

using System;
using System.Text.Json;
using Blacus.ServiceNowTableAPIWrapper.Metadata;
using Blacus.ServiceNowTableAPIWrapper.Models;
using Blacus.ServiceNowTableAPIWrapper.Serialization;
using Xunit;

public sealed class ModelsAndAttributesTests
{
    [Fact]
    public void TableMetadata_ExtractsAttributesAndFieldMappingsCorrectly()
    {
        Assert.Equal("incident", TableMetadata<TestIncident>.TableName);
        Assert.Equal(500, TableMetadata<TestIncident>.DefaultOptions.Limit);
        Assert.Equal(SysParmDisplayValueOptions.All, TableMetadata<TestIncident>.DefaultOptions.DisplayValue);

        Assert.Contains("number", TableMetadata<TestIncident>.ReadOnlyFields);
        Assert.Contains("caller_id", TableMetadata<TestIncident>.AllFields);
        Assert.Contains("sys_id", TableMetadata<TestIncident>.AllFields);

        Assert.True(TableMetadata<TestIncident>.PropertyByColumnName.ContainsKey("short_description"));
        Assert.Equal("short_description", TableMetadata<TestIncident>.ColumnNameByPropertyName["ShortDescription"]);

        ReferencePropertyMetadata? callerProp = null;
        foreach (var prop in TableMetadata<TestIncident>.ReferenceProperties)
        {
            if (prop.ColumnName == "caller_id")
            {
                callerProp = prop;
                break;
            }
        }

        Assert.NotNull(callerProp);
        Assert.True(callerProp.IsEagerLoad);
        Assert.Equal(typeof(TestUser), callerProp.TargetRecordType);
    }

    [Fact]
    public void TableRequestOptions_MergeWith_PreservesOverrides()
    {
        var original = new TableRequestOptions
        {
            TableName = "incident",
            Limit = 100,
            DisplayValue = SysParmDisplayValueOptions.False
        };

        var overrides = new TableRequestOptions
        {
            Limit = 50,
            Query = "active=true"
        };

        TableRequestOptions merged = original.MergeWith(overrides);

        Assert.Equal("incident", merged.TableName);
        Assert.Equal(50, merged.Limit);
        Assert.Equal("active=true", merged.Query);
        Assert.Equal(SysParmDisplayValueOptions.False, merged.DisplayValue);
    }

    [Fact]
    public void ReferenceLink_ValueFallsBackToTrailingPathSegmentOfLink()
    {
        var link = new ReferenceLink
        {
            Link = new Uri("https://instance.service-now.com/api/now/table/sys_user/46d44a23a9fe199500ac495597705234")
        };

        Assert.Equal("46d44a23a9fe199500ac495597705234", link.Value);
    }

    [Fact]
    public void ReferenceLink_ImplicitConversionToAndFromRecord()
    {
        var user = new TestUser { SysId = "user123", UserName = "admin" };
        ReferenceLink<TestUser>? link = user;

        Assert.NotNull(link);
        Assert.Equal("user123", link.Value);
        Assert.Same(user, link.Record);

        TestUser? extracted = link;
        Assert.Same(user, extracted);
    }

    [Fact]
    public void ReferenceLink_SerializesAsBareSysIdString()
    {
        var user = new TestUser { SysId = "user_abc" };
        var incident = new TestIncident
        {
            SysId = "inc_123",
            ShortDescription = "Email down",
            Caller = user
        };

        string json = JsonSerializer.Serialize(incident, ServiceNowJsonOptions.Write);
        using var doc = JsonDocument.Parse(json);

        Assert.Equal("user_abc", doc.RootElement.GetProperty("caller_id").GetString());
    }

    [Fact]
    public void ReadOnlyPropertyModifier_ExcludesReadOnlyPropertiesOnWrite()
    {
        var incident = new TestIncident
        {
            SysId = "inc_123",
            Number = "INC0010001", // Marked [ServiceNowReadOnly]
            ShortDescription = "Server unreachable"
        };

        string writeJson = JsonSerializer.Serialize(incident, ServiceNowJsonOptions.Write);
        using var writeDoc = JsonDocument.Parse(writeJson);
        Assert.False(writeDoc.RootElement.TryGetProperty("number", out _));

        string readJson = JsonSerializer.Serialize(incident, ServiceNowJsonOptions.Default);
        using var readDoc = JsonDocument.Parse(readJson);
        Assert.True(readDoc.RootElement.TryGetProperty("number", out _));
        Assert.Equal("INC0010001", readDoc.RootElement.GetProperty("number").GetString());
    }
}
