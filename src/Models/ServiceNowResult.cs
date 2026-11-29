namespace Blacus.ServiceNowTableAPIWrapper.Models;

using System.Net;

/// <summary>
/// Encapsulates the result envelope of a ServiceNow Table API operation.
/// </summary>
/// <typeparam name="T">The result payload type.</typeparam>
/// <param name="IsSuccess">Whether the operation succeeded.</param>
/// <param name="StatusCode">The HTTP response status code, if available.</param>
/// <param name="Value">The deserialized payload value on success; otherwise, default.</param>
/// <param name="Error">Error details on failure; otherwise, <see langword="null"/>.</param>
/// <param name="RawJson">The raw JSON response string, if captured.</param>
public sealed record ServiceNowResult<T>(
    bool IsSuccess,
    HttpStatusCode? StatusCode,
    T? Value,
    ServiceNowError? Error = null,
    string? RawJson = null)
{
    /// <summary>
    /// Creates a successful result envelope.
    /// </summary>
    /// <param name="value">The deserialized payload.</param>
    /// <param name="statusCode">The HTTP status code.</param>
    /// <param name="rawJson">Optional raw JSON response.</param>
    /// <returns>A successful <see cref="ServiceNowResult{T}"/> instance.</returns>
    public static ServiceNowResult<T> Success(T value, HttpStatusCode statusCode, string? rawJson = null) =>
        new(true, statusCode, value, null, rawJson);

    /// <summary>
    /// Creates a failed result envelope.
    /// </summary>
    /// <param name="kind">The failure categorization.</param>
    /// <param name="message">The failure message.</param>
    /// <param name="detail">Optional detail or exception message.</param>
    /// <param name="statusCode">Optional HTTP status code.</param>
    /// <param name="serverStatus">Optional server status string.</param>
    /// <param name="rawJson">Optional raw JSON response.</param>
    /// <returns>A failed <see cref="ServiceNowResult{T}"/> instance.</returns>
    public static ServiceNowResult<T> Failure(
        ServiceNowErrorKind kind,
        string? message,
        string? detail = null,
        HttpStatusCode? statusCode = null,
        string? serverStatus = null,
        string? rawJson = null) =>
        new(false, statusCode, default, new ServiceNowError(kind, message, detail, serverStatus), rawJson);
}

/// <summary>
/// Encapsulates the result of a ServiceNow Table API record deletion request.
/// </summary>
/// <param name="IsSuccess">Whether the deletion succeeded.</param>
/// <param name="StatusCode">The HTTP response status code, if available.</param>
/// <param name="Error">Error details on failure; otherwise, <see langword="null"/>.</param>
/// <param name="RawJson">The raw JSON response string, if captured.</param>
public sealed record ServiceNowDeleteResult(
    bool IsSuccess,
    HttpStatusCode? StatusCode,
    ServiceNowError? Error = null,
    string? RawJson = null);
