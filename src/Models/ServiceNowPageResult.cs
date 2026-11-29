namespace Blacus.ServiceNowTableAPIWrapper.Models;

using System.Collections.Generic;
using System.Net;

/// <summary>
/// Encapsulates the result of a ServiceNow Table API pagination request.
/// </summary>
/// <typeparam name="T">The record model type.</typeparam>
/// <param name="IsSuccess">Whether the request completed successfully.</param>
/// <param name="StatusCode">The HTTP response status code, if available.</param>
/// <param name="Items">The retrieved record items for this page.</param>
/// <param name="TotalCount">The total count of records matching the query from X-Total-Count, if available.</param>
/// <param name="Links">The pagination links parsed from the Link header.</param>
/// <param name="Error">Error details if the request failed; otherwise, <see langword="null"/>.</param>
/// <param name="RawJson">The raw JSON response string, if captured.</param>
public sealed record ServiceNowPageResult<T>(
    bool IsSuccess,
    HttpStatusCode? StatusCode,
    IReadOnlyList<T> Items,
    int? TotalCount,
    PaginationLinks Links,
    ServiceNowError? Error = null,
    string? RawJson = null)
{
    /// <summary>
    /// Gets a value indicating whether there is a next page available.
    /// </summary>
    public bool HasNextPage => IsSuccess && Links.Next is not null;
}
