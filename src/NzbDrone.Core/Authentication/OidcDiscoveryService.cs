using System;
using Newtonsoft.Json;
using NLog;
using NzbDrone.Common.Http;

namespace NzbDrone.Core.Authentication
{
    public interface IOidcDiscoveryService
    {
        bool IsDiscoverable(string authority);
    }

    public class OidcDiscoveryService : IOidcDiscoveryService
    {
        private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

        private readonly IHttpClient _httpClient;
        private readonly Logger _logger;

        public OidcDiscoveryService(IHttpClient httpClient, Logger logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public bool IsDiscoverable(string authority)
        {
            if (!AuthenticationConfigurationExtensions.IsOidcAuthoritySecure(authority))
            {
                return false;
            }

            try
            {
                var request = new HttpRequestBuilder(authority)
                    .Resource(".well-known/openid-configuration")
                    .Build();

                request.RequestTimeout = RequestTimeout;
                request.SuppressHttpError = true;

                var response = _httpClient.Get<OidcDiscoveryDocument>(request);

                if (response.HasHttpError)
                {
                    _logger.Debug("OIDC configuration request for {0} failed with status {1}", request.Url, response.StatusCode);

                    return false;
                }

                var document = response.Resource;

                if (document == null)
                {
                    _logger.Debug("OIDC configuration request for {0} returned an invalid response", request.Url);

                    return false;
                }

                if (!AuthenticationConfigurationExtensions.IsOidcAuthoritySecure(document.Issuer) ||
                    !IsHttpsEndpoint(document.AuthorizationEndpoint) ||
                    !IsHttpsEndpoint(document.TokenEndpoint) ||
                    !IsHttpsEndpoint(document.JwksUri))
                {
                    _logger.Debug("OIDC configuration from {0} is missing valid HTTPS issuer, authorization, token or signing key URLs", request.Url);

                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Unable to retrieve the OIDC configuration from {0}", authority);

                return false;
            }
        }

        private static bool IsHttpsEndpoint(string endpoint)
        {
            return Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) &&
                   uri.Scheme == Uri.UriSchemeHttps &&
                   uri.UserInfo.Length == 0 &&
                   uri.Fragment.Length == 0;
        }
    }

    public class OidcDiscoveryDocument
    {
        [JsonProperty("issuer")]
        public string Issuer { get; set; }

        [JsonProperty("jwks_uri")]
        public string JwksUri { get; set; }

        [JsonProperty("authorization_endpoint")]
        public string AuthorizationEndpoint { get; set; }

        [JsonProperty("token_endpoint")]
        public string TokenEndpoint { get; set; }
    }
}
