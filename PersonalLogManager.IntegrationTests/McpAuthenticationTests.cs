using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

using NUnit.Framework;

using PersonalLogManager.IntegrationTests.Infrastructure;

namespace PersonalLogManager.IntegrationTests
{
    [TestFixture]
    public sealed class McpAuthenticationTests
    {
        private static readonly SymmetricSecurityKey SigningKey = new(RandomNumberGenerator.GetBytes(32));

        private PersonalLogApiFixture fixture = null!;
        private string temporaryDirectory = string.Empty;

        [SetUp]
        public void SetUp()
        {
            fixture = new PersonalLogApiFixture();
            temporaryDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            fixture.Dispose();

            if (Directory.Exists(temporaryDirectory))
            {
                Directory.Delete(temporaryDirectory, true);
            }
        }

        [Test]
        public async Task GivenMcpDisabled_WhenRequestingTheMcpRoute_ThenNotFoundIsReturned()
        {
            using HttpResponseMessage response = await fixture.Client.GetAsync("/mcp");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        }

        [Test]
        public async Task GivenMcpEnabledAndAnUnauthenticatedRequest_WhenRequestingTheMcpRoute_ThenUnauthorizedIsReturned()
        {
            using PersonalLogApiFixture enabledFixture = CreateEnabledFixture();
            enabledFixture.Client.DefaultRequestHeaders.Remove("Authorization");

            using HttpRequestMessage request = CreateMcpRequest();
            using HttpResponseMessage response = await enabledFixture.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        }

        [TestCase("logs", HttpStatusCode.OK)]
        [TestCase("other", HttpStatusCode.Forbidden)]
        public async Task GivenASignedToken_WhenListingTools_ThenTheScopeIsEnforced(
            string scope,
            HttpStatusCode expectedStatus)
        {
            using PersonalLogApiFixture enabledFixture = CreateEnabledFixture();
            enabledFixture.Client.DefaultRequestHeaders.Remove("Authorization");

            using HttpRequestMessage request = CreateMcpRequest();
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(scope));
            using HttpResponseMessage response = await enabledFixture.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(expectedStatus));
        }

        [Test]
        public void GivenMcpEnabledAndNonHttpsAuthority_WhenStarting_ThenStartupFails()
        {
            Dictionary<string, string?> settings = CreateEnabledSettings();
            settings["McpSettings:Authority"] = "http://issuer.example";

            Assert.That(() => new PersonalLogApiFixture(settings), Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenMcpEnabledAndBlankScope_WhenStarting_ThenStartupFails()
        {
            Dictionary<string, string?> settings = CreateEnabledSettings();
            settings["McpSettings:RequiredScope"] = " ";

            Assert.That(() => new PersonalLogApiFixture(settings), Throws.TypeOf<ArgumentException>());
        }

        [Test]
        public async Task GivenMcpSettings_WhenRequestingDiscovery_ThenProtectedResourceMetadataIsReturned()
        {
            using PersonalLogApiFixture enabledFixture = CreateEnabledFixture();

            using HttpResponseMessage response = await enabledFixture.Client.GetAsync(
                "/.well-known/oauth-protected-resource/mcp");
            string body = await response.Content.ReadAsStringAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Does.Contain("https://issuer.example"));
                Assert.That(body, Does.Contain("https://logs.example/mcp"));
                Assert.That(body, Does.Contain("logs"));
            }
        }

        [Test]
        public async Task GivenMcpEnabled_WhenRequestingTheMcpRouteWithTheRestApiKey_ThenUnauthorizedIsReturned()
        {
            using PersonalLogApiFixture enabledFixture = CreateEnabledFixture();

            using HttpRequestMessage request = CreateMcpRequest();
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", PersonalLogApiFixture.ApiKey);
            using HttpResponseMessage response = await enabledFixture.Client.SendAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        }

        private static Dictionary<string, string?> CreateEnabledSettings() => new()
        {
            ["McpSettings:IsEnabled"] = "true",
            ["McpSettings:Authority"] = "https://issuer.example",
            ["McpSettings:Resource"] = "https://logs.example/mcp",
            ["McpSettings:RequiredScope"] = "logs"
        };

        private static HttpRequestMessage CreateMcpRequest()
        {
            HttpRequestMessage request = new(HttpMethod.Post, "/mcp");
            request.Headers.Accept.ParseAdd("application/json, text/event-stream");
            request.Content = new StringContent(
                "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"tools/list\"}",
                Encoding.UTF8,
                "application/json");
            return request;
        }

        private static string CreateToken(string scope)
        {
            SecurityTokenDescriptor descriptor = new()
            {
                Issuer = "https://issuer.example",
                Audience = "https://logs.example/mcp",
                Claims = new Dictionary<string, object> { ["scope"] = scope },
                SigningCredentials = new(SigningKey, SecurityAlgorithms.HmacSha256),
                Expires = DateTime.UtcNow.AddMinutes(5)
            };

            return new JsonWebTokenHandler().CreateToken(descriptor);
        }

        private PersonalLogApiFixture CreateEnabledFixture()
        {
            Dictionary<string, string?> settings = CreateEnabledSettings();
            settings["dataStoreSettings:logStorePath"] = Path.Combine(temporaryDirectory, "logs.json");
            settings["nuciLoggerSettings:logFilePath"] = Path.Combine(temporaryDirectory, "application.log");

            return new PersonalLogApiFixture(settings, services =>
                services.PostConfigure<JwtBearerOptions>("McpBearer", options =>
                {
                    options.Configuration = new OpenIdConnectConfiguration
                    {
                        Issuer = "https://issuer.example"
                    };
                    options.TokenValidationParameters.IssuerSigningKey = SigningKey;
                }));
        }
    }
}
