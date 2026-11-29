namespace Blacus.ServiceNowTableAPIWrapper.Abstractions;

using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Provides HTTP authorization headers for authenticating requests against ServiceNow.
/// </summary>
public interface IServiceNowCredentialProvider
{
    /// <summary>
    /// Asynchronously retrieves the authentication header value for an HTTP request.
    /// </summary>
    /// <param name="ct">A token to monitor for cancellation requests.</param>
    /// <returns>The authorization header value, or <see langword="null"/> if not authenticated.</returns>
    ValueTask<AuthenticationHeaderValue?> GetAuthorizationHeaderAsync(CancellationToken ct = default);
}
