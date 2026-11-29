namespace Blacus.ServiceNowTableAPIWrapper.Abstractions;

using System.Text.Json.Serialization;

/// <summary>
/// Defines the core contract for a ServiceNow table record model.
/// </summary>
public interface IServiceNowRecord
{
    /// <summary>
    /// Gets or sets the unique 32-character sys_id of the record.
    /// </summary>
    [JsonPropertyName("sys_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? SysId { get; set; }
}
