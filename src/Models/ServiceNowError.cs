namespace Blacus.ServiceNowTableAPIWrapper.Models;

/// <summary>
/// Categorizes the kind of failure that occurred during a ServiceNow Table API operation.
/// </summary>
public enum ServiceNowErrorKind
{
    /// <summary>No error occurred.</summary>
    None = 0,

    /// <summary>ServiceNow JSON API error response ({ "error": { "message", "detail" }, "status": "failure" }).</summary>
    ApiError,

    /// <summary>Non-success HTTP status with non-JSON body (e.g., HTML proxy error or instance hibernation page).</summary>
    HttpProtocolError,

    /// <summary>JSON payload did not match the target CLR contract.</summary>
    DeserializationError,

    /// <summary>Network, DNS, socket, TLS failure or request timeout.</summary>
    TransportError,

    /// <summary>Missing required parameter, null record, missing sys_id, or unbound ReferenceLink.</summary>
    InvalidRequest,

    /// <summary>LINQ expression contains C# constructs that cannot be translated to sysparm_query.</summary>
    UnsupportedQueryExpression
}

/// <summary>
/// Represents structured error details returned from a failed ServiceNow Table API operation.
/// </summary>
/// <param name="Kind">The error categorization kind.</param>
/// <param name="Message">The primary error message.</param>
/// <param name="Detail">Additional error details or trace information, if available.</param>
/// <param name="ServerStatus">The status field returned by the ServiceNow server, if available.</param>
public sealed record ServiceNowError(
    ServiceNowErrorKind Kind,
    string? Message,
    string? Detail = null,
    string? ServerStatus = null);
