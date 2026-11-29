namespace Blacus.ServiceNowTableAPIWrapper.Models;

using System.Collections.Generic;

/// <summary>
/// Specifies query and shape-controlling parameters for ServiceNow Table API requests.
/// </summary>
public sealed record TableRequestOptions
{
    /// <summary>Gets the target ServiceNow table name.</summary>
    public string? TableName { get; init; }

    /// <summary>Gets the encoded query filter string (sysparm_query).</summary>
    public string? Query { get; init; }

    /// <summary>Gets the query category (sysparm_query_category).</summary>
    public string? QueryCategory { get; init; }

    /// <summary>Gets the form/list view name (sysparm_view).</summary>
    public string? View { get; init; }

    /// <summary>Gets a value indicating whether auto-projected model fields should be suppressed.</summary>
    public bool? DisableAutoFields { get; init; }

    /// <summary>Gets a value indicating whether reference links should be excluded (sysparm_exclude_reference_link).</summary>
    public bool? ExcludeReferenceLink { get; init; }

    /// <summary>Gets a value indicating whether total count calculation is suppressed (sysparm_no_count).</summary>
    public bool? NoCount { get; init; }

    /// <summary>Gets a value indicating whether to ignore user domain restrictions (sysparm_query_no_domain).</summary>
    public bool? QueryNoDomain { get; init; }

    /// <summary>Gets a value indicating whether Link pagination headers are suppressed (sysparm_suppress_pagination_header).</summary>
    public bool? SuppressPaginationHeader { get; init; }

    /// <summary>Gets the maximum number of records to return (sysparm_limit).</summary>
    public int? Limit { get; init; }

    /// <summary>Gets the starting record offset for pagination (sysparm_offset).</summary>
    public int? Offset { get; init; }

    /// <summary>Gets the maximum recursion depth for batch eager loading reference links.</summary>
    public int? MaxEagerReferenceDepth { get; init; }

    /// <summary>Gets the list of fields/columns to project (sysparm_fields).</summary>
    public IReadOnlyList<string>? Fields { get; init; }

    /// <summary>Gets the display value mode (sysparm_display_value).</summary>
    public SysParmDisplayValueOptions? DisplayValue { get; init; }

    /// <summary>
    /// Merges the current options with specified override options. Non-null properties in <paramref name="overrides"/> take precedence.
    /// </summary>
    /// <param name="overrides">The options to override current values with.</param>
    /// <returns>A new <see cref="TableRequestOptions"/> instance with merged values.</returns>
    public TableRequestOptions MergeWith(TableRequestOptions? overrides)
    {
        if (overrides is null)
        {
            return this;
        }

        return new TableRequestOptions
        {
            TableName = overrides.TableName ?? this.TableName,
            Query = overrides.Query ?? this.Query,
            Fields = overrides.Fields ?? this.Fields,
            DisableAutoFields = overrides.DisableAutoFields ?? this.DisableAutoFields,
            DisplayValue = overrides.DisplayValue ?? this.DisplayValue,
            ExcludeReferenceLink = overrides.ExcludeReferenceLink ?? this.ExcludeReferenceLink,
            View = overrides.View ?? this.View,
            Limit = overrides.Limit ?? this.Limit,
            Offset = overrides.Offset ?? this.Offset,
            NoCount = overrides.NoCount ?? this.NoCount,
            QueryCategory = overrides.QueryCategory ?? this.QueryCategory,
            QueryNoDomain = overrides.QueryNoDomain ?? this.QueryNoDomain,
            SuppressPaginationHeader = overrides.SuppressPaginationHeader ?? this.SuppressPaginationHeader,
            MaxEagerReferenceDepth = overrides.MaxEagerReferenceDepth ?? this.MaxEagerReferenceDepth
        };
    }
}
