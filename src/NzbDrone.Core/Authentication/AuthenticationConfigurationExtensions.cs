using System;
using System.Security.Cryptography;
using System.Text.Json;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;

namespace NzbDrone.Core.Authentication
{
    public static class AuthenticationConfigurationExtensions
    {
        public static bool IsOidcConfigured(this IConfigFileProvider configFileProvider)
        {
            return configFileProvider.HasOidcSettings() && configFileProvider.IsOidcAuthoritySecure();
        }

        public static bool HasOidcSettings(this IConfigFileProvider configFileProvider)
        {
            return configFileProvider.OidcAuthority.IsNotNullOrWhiteSpace() &&
                   configFileProvider.OidcClientId.IsNotNullOrWhiteSpace() &&
                   configFileProvider.OidcClientSecret.IsNotNullOrWhiteSpace() &&
                   configFileProvider.OidcUserIdentifier.IsNotNullOrWhiteSpace() &&
                   GetOidcScopes(configFileProvider.OidcScopes).Contains("openid");
        }

        public static bool IsOidcAuthoritySecure(this IConfigFileProvider configFileProvider)
        {
            return IsOidcAuthoritySecure(configFileProvider.OidcAuthority);
        }

        public static bool IsOidcAuthoritySecure(string authority)
        {
            return Uri.TryCreate(authority, UriKind.Absolute, out var uri) &&
                   uri.Scheme == Uri.UriSchemeHttps &&
                   uri.UserInfo.Length == 0 &&
                   uri.Query.Length == 0 &&
                   uri.Fragment.Length == 0;
        }

        public static string GetOidcSessionStamp(this IConfigFileProvider configFileProvider)
        {
            var settings = JsonSerializer.SerializeToUtf8Bytes(new[]
            {
                configFileProvider.AuthenticationMethod.ToString(),
                configFileProvider.OidcAuthority,
                configFileProvider.OidcClientId,
                configFileProvider.OidcClientSecret,
                configFileProvider.OidcUserIdentifier,
                configFileProvider.OidcScopes,
                configFileProvider.UrlBase
            });

            return Convert.ToHexString(SHA256.HashData(settings));
        }

        public static string[] GetOidcScopes(string scopes)
        {
            return scopes?.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];
        }

        public static AuthenticationType EffectiveAuthenticationMethod(this IConfigFileProvider configFileProvider)
        {
            var authenticationMethod = configFileProvider.AuthenticationMethod;

            return authenticationMethod == AuthenticationType.Oidc && !configFileProvider.IsOidcConfigured()
                ? AuthenticationType.Forms
                : authenticationMethod;
        }
    }
}
