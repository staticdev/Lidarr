using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using FluentAssertions;
using Lidarr.Http.Authentication;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;

namespace NzbDrone.Api.Test.Authentication
{
    [TestFixture]
    public class OidcAuthorizationFixture
    {
        [TestCase("subject", "subject", null, null, true)]
        [TestCase("other", "subject", null, null, false)]
        [TestCase("SUBJECT", "subject", null, null, false)]
        [TestCase("LISTENER@example.com", "subject", "listener@example.com", "true", true)]
        [TestCase("listener@example.com", "subject", "listener@example.com", "true", true)]
        [TestCase("listener@example.com", "subject", "listener@example.com", "false", false)]
        [TestCase("listener@example.com", "subject", "listener@example.com", null, false)]
        [TestCase("", "subject", null, null, false)]
        [TestCase(" ", "subject", null, null, false)]
        [TestCase("subject", null, null, null, false)]
        public void should_only_authorize_configured_subject_or_verified_email(string configured, string subject, string email, string verified, bool expected)
        {
            var config = new Mock<IConfigFileProvider>();
            config.SetupGet(c => c.OidcUserIdentifier).Returns(configured);
            var identity = new ClaimsIdentity("Oidc");
            if (subject != null)
            {
                identity.AddClaim(new Claim("sub", subject));
            }

            if (email != null)
            {
                identity.AddClaim(new Claim("email", email));
            }

            if (verified != null)
            {
                identity.AddClaim(new Claim("email_verified", verified));
            }

            var principal = new ClaimsPrincipal(identity);
            var method = typeof(AuthenticationBuilderExtensions).GetMethod("TryAuthorize", BindingFlags.NonPublic | BindingFlags.Static);
            var result = (bool)method.Invoke(null, new object[] { config.Object, principal, null });
            result.Should().Be(expected);
            principal.HasClaim("user", configured).Should().Be(expected);
        }

        [TestCase("true", true)]
        [TestCase("\"true\"", true)]
        [TestCase("false", false)]
        [TestCase("null", false)]
        public void should_require_verified_userinfo_email(string verification, bool expected)
        {
            var config = new Mock<IConfigFileProvider>();
            config.SetupGet(c => c.OidcUserIdentifier).Returns("listener@example.com");
            var principal = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("email", "listener@example.com"), new Claim("email_verified", "true") }, "Oidc"));
            using var user = JsonDocument.Parse("{\"email\":\"listener@example.com\",\"email_verified\":" + verification + "}");
            var method = typeof(AuthenticationBuilderExtensions).GetMethod("TryAuthorize", BindingFlags.NonPublic | BindingFlags.Static);
            var result = (bool)method.Invoke(null, new object[] { config.Object, principal, user.RootElement });
            result.Should().Be(expected);
            principal.HasClaim("user", "listener@example.com").Should().Be(expected);
        }
    }
}
