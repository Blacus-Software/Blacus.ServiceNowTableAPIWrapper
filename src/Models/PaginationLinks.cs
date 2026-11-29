namespace Blacus.ServiceNowTableAPIWrapper.Models;

using System;

/// <summary>
/// Holds parsed RFC 5988 pagination URLs returned from the ServiceNow Link response header.
/// </summary>
/// <param name="First">The URI for the first page of results, or <see langword="null"/>.</param>
/// <param name="Previous">The URI for the previous page of results, or <see langword="null"/>.</param>
/// <param name="Next">The URI for the next page of results, or <see langword="null"/>.</param>
/// <param name="Last">The URI for the last page of results, or <see langword="null"/>.</param>
public sealed record PaginationLinks(
    Uri? First = null,
    Uri? Previous = null,
    Uri? Next = null,
    Uri? Last = null)
{
    /// <summary>
    /// Gets an empty pagination links instance.
    /// </summary>
    public static PaginationLinks Empty { get; } = new();
}
