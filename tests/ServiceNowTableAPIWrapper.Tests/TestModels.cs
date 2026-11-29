namespace Blacus.ServiceNowTableAPIWrapper.Tests;

using System;
using System.Text.Json.Serialization;
using Blacus.ServiceNowTableAPIWrapper.Abstractions;
using Blacus.ServiceNowTableAPIWrapper.Attributes;
using Blacus.ServiceNowTableAPIWrapper.Models;

[ServiceNowTable("sys_user")]
public sealed class TestUser : IServiceNowRecord
{
    [JsonPropertyName("sys_id")]
    public string? SysId { get; set; }

    [JsonPropertyName("user_name")]
    public string? UserName { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }
}

[ServiceNowTable("incident")]
[SysParmDisplayValue(SysParmDisplayValueOptions.All)]
[SysParmLimit(500)]
public sealed class TestIncident : IServiceNowRecord
{
    [JsonPropertyName("sys_id")]
    public string? SysId { get; set; }

    [ServiceNowReadOnly]
    [JsonPropertyName("number")]
    public string? Number { get; set; }

    [JsonPropertyName("short_description")]
    public string? ShortDescription { get; set; }

    [JsonPropertyName("priority")]
    public long? Priority { get; set; }

    [JsonPropertyName("active")]
    public bool Active { get; set; }

    [ServiceNowEagerLoad]
    [JsonPropertyName("caller_id")]
    public ReferenceLink<TestUser>? Caller { get; set; }

    [JsonPropertyName("assigned_to")]
    public ReferenceLink<TestUser>? AssignedTo { get; set; }
}
