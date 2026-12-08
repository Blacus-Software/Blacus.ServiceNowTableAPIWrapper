namespace Blacus.ServiceNowTableAPIWrapper.Authentication;

using System;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using Blacus.ServiceNowTableAPIWrapper;
using Blacus.ServiceNowTableAPIWrapper.Abstractions;

/// <summary>
/// Encapsulates connection details for a ServiceNow instance, including the base URL and credential provider.
/// </summary>
public sealed class ServiceNowConnection
{
    
    /// <summary>
    /// Initializes a new instance of the <see cref="ServiceNowConnection"/> class.
    /// </summary>
    /// <param name="instanceUrl">The base URL of the ServiceNow instance.</param>
    /// <param name="credentialProvider">The credential provider used to authenticate requests.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="instanceUrl"/> or <paramref name="credentialProvider"/> is <see langword="null"/>.</exception>
    public ServiceNowConnection(Uri instanceUrl, IServiceNowCredentialProvider credentialProvider)
    {
        ArgumentNullException.ThrowIfNull(instanceUrl);
        ArgumentNullException.ThrowIfNull(credentialProvider);

        if (!instanceUrl.IsAbsoluteUri)
        {
            throw new ArgumentException("The instance URL must be an absolute URI.", nameof(instanceUrl));
        }

        InstanceUrl = instanceUrl;
        CredentialProvider = credentialProvider;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ServiceNowConnection"/> class from an <see cref="IServiceNowCredential"/>.
    /// </summary>
    /// <param name="credential">The ServiceNow credential.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="credential"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <see cref="IServiceNowCredential.Url"/> is invalid or not an absolute URI.</exception>
    public ServiceNowConnection(IServiceNowCredential credential)
    {

        ArgumentNullException.ThrowIfNull(credential);

        if (string.IsNullOrWhiteSpace(credential.Url))
        {
            throw new ArgumentException("The credential instance URL cannot be null or empty.", nameof(credential));
        }

        if (!Uri.TryCreate(credential.Url, UriKind.Absolute, out var uri))
        {
            // throw new ArgumentException($"The credential URL '{credential.Url}' is not a valid absolute URI.", nameof(credential));
            uri = new Uri($"https://{credential.Url}");
        }

        InstanceUrl = uri;
        CredentialProvider = new CredentialProviderAdapter(credential);

    }

    /// <summary>
    /// Gets the base URL of the ServiceNow instance.
    /// </summary>
    public Uri InstanceUrl { get; }

    /// <summary>
    /// Gets the base URL of the ServiceNow instance. Alias for <see cref="InstanceUrl"/>.
    /// </summary>
    public Uri BaseUri => InstanceUrl;

    /// <summary>
    /// Gets the credential provider used to authenticate requests to the ServiceNow instance.
    /// </summary>
    public IServiceNowCredentialProvider CredentialProvider { get; }

    private sealed class CredentialProviderAdapter : IServiceNowCredentialProvider
    {
        private readonly IServiceNowCredential _credential;

        public CredentialProviderAdapter(IServiceNowCredential credential)
        {
            _credential = credential;
        }

        public ValueTask<AuthenticationHeaderValue?> GetAuthorizationHeaderAsync(CancellationToken ct = default)
        {
            if (_credential is ServiceNowCredentialBearerToken bearer)
            {
                return new ValueTask<AuthenticationHeaderValue?>(new AuthenticationHeaderValue("Bearer", bearer.Token));
            }

            if (_credential is ServiceNowCredentialUsername username)
            {
                return new ValueTask<AuthenticationHeaderValue?>(new AuthenticationHeaderValue("Basic", username.BearerString));
            }

            string raw = _credential.BearerString;
            if (raw.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                return new ValueTask<AuthenticationHeaderValue?>(new AuthenticationHeaderValue("Bearer", raw.Substring(7).Trim()));
            }

            return new ValueTask<AuthenticationHeaderValue?>(new AuthenticationHeaderValue("Basic", raw));
        }
    }
}
