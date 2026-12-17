using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Authentication;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Authentication
{
    [TestFixture]
    public class OidcDiscoveryServiceFixture : TestBase<OidcDiscoveryService>
    {
        private const string Authority = "https://identity.example.com/realm";
        private const string Discovery = "{\"issuer\":\"https://identity.example.com/realm\",\"authorization_endpoint\":\"https://identity.example.com/authorize\",\"token_endpoint\":\"https://identity.example.com/token\",\"jwks_uri\":\"https://identity.example.com/keys\"}";

        [TestCase(Discovery, HttpStatusCode.OK, true)]
        [TestCase(Discovery, HttpStatusCode.ServiceUnavailable, false)]
        [TestCase("{}", HttpStatusCode.OK, false)]
        [TestCase("null", HttpStatusCode.OK, false)]
        [TestCase("invalid JSON", HttpStatusCode.OK, false)]
        [TestCase("{\"authorization_endpoint\":\"https://identity.example.com/authorize\",\"token_endpoint\":\"https://identity.example.com/token\"}", HttpStatusCode.OK, false)]
        public void should_require_usable_provider_metadata(string json, HttpStatusCode status, bool expected)
        {
            Mocker.GetMock<IHttpClient>()
                .Setup(client => client.Get<OidcDiscoveryDocument>(It.IsAny<HttpRequest>()))
                .Returns<HttpRequest>(request => new HttpResponse<OidcDiscoveryDocument>(new HttpResponse(request, new HttpHeader(), json, status)));

            Subject.IsDiscoverable(Authority).Should().Be(expected);
            Mocker.GetMock<IHttpClient>().Verify(client => client.Get<OidcDiscoveryDocument>(It.Is<HttpRequest>(request => request.Url.ToString() == Authority + "/.well-known/openid-configuration")), Times.Once());
        }

        [TestCase("http://identity.example.com")]
        [TestCase("https://")]
        public void should_not_request_an_invalid_authority(string authority)
        {
            Subject.IsDiscoverable(authority).Should().BeFalse();
            Mocker.GetMock<IHttpClient>().Verify(client => client.Get<OidcDiscoveryDocument>(It.IsAny<HttpRequest>()), Times.Never());
        }
    }
}
