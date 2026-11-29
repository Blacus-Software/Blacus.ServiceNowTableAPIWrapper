namespace Blacus.ServiceNowTableAPIWrapper.Models;

/// <summary>
/// Specifies the display value mode for ServiceNow Table API responses (sysparm_display_value).
/// </summary>
public enum SysParmDisplayValueOptions
{
    /// <summary>
    /// Returns raw database values only (false).
    /// </summary>
    False,

    /// <summary>
    /// Returns display values where available (true).
    /// </summary>
    True,

    /// <summary>
    /// Returns both actual values and display values as a composite object (all).
    /// </summary>
    All
}
