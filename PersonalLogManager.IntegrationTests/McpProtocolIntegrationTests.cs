using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

using NUnit.Framework;

using PersonalLogManager.IntegrationTests.Infrastructure;

namespace PersonalLogManager.IntegrationTests
{
    [TestFixture]
    public sealed class McpProtocolIntegrationTests
    {
        private const string Authority = "https://issuer.example";
        private const string Resource = "https://logs.example/mcp";
        private const string RequiredScope = "logs";
        private const string LogDate = "2026-12-10";
        private const string LogTime = "09:00";
        private const string LogTimeZone = "UTC";
        private const string LogTemplate = "Text";

        private static readonly SymmetricSecurityKey SigningKey = new(RandomNumberGenerator.GetBytes(32));

        private PersonalLogApiFixture fixture = null!;
        private string temporaryDirectory = string.Empty;

        [SetUp]
        public void SetUp()
        {
            temporaryDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            fixture = CreateEnabledFixture();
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
        public async Task GivenAnUnauthenticatedProtocolClient_WhenConnecting_ThenTheServerChallengesIt()
        {
            fixture.Client.DefaultRequestHeaders.Remove("Authorization");

            Assert.That(
                async () => await McpClient.CreateAsync(CreateTransport()),
                Throws.Exception);
        }

        [Test]
        public async Task GivenAnAuthenticatedProtocolClient_WhenListingTools_ThenTheThreeLogToolsAreDiscovered()
        {
            await using McpClient client = await CreateAuthenticatedClientAsync();

            IList<McpClientTool> tools = await client.ListToolsAsync();

            Assert.That(
                tools.Select(tool => tool.Name),
                Is.EquivalentTo(["log_get", "log_get_many", "log_query"]));
        }

        [Test]
        public async Task GivenTheDiscoveredTools_WhenInspectingAnnotations_ThenEveryToolIsReadOnlyAndIdempotent()
        {
            await using McpClient client = await CreateAuthenticatedClientAsync();

            IList<McpClientTool> tools = await client.ListToolsAsync();

            using (Assert.EnterMultipleScope())
            {
                foreach (McpClientTool tool in tools)
                {
                    Assert.That(tool.ProtocolTool.Annotations, Is.Not.Null, tool.Name);
                    Assert.That(tool.ProtocolTool.Annotations!.ReadOnlyHint, Is.True, tool.Name);
                    Assert.That(tool.ProtocolTool.Annotations.IdempotentHint, Is.True, tool.Name);
                    Assert.That(tool.ProtocolTool.Annotations.OpenWorldHint, Is.Not.True, tool.Name);
                }
            }
        }

        [Test]
        public async Task GivenTheDiscoveredTools_WhenInspectingSchemas_ThenOptionalInputsAreAbsentFromRequired()
        {
            await using McpClient client = await CreateAuthenticatedClientAsync();
            IList<McpClientTool> tools = await client.ListToolsAsync();

            JsonElement querySchema = FindTool(tools, "log_query").ProtocolTool.InputSchema;
            string[] optionalInputs = ["date", "time", "template", "localisation", "data", "page", "pageSize"];

            using (Assert.EnterMultipleScope())
            {
                foreach (string parameter in optionalInputs)
                {
                    Assert.That(
                        querySchema.GetProperty("properties").TryGetProperty(parameter, out _),
                        Is.True,
                        parameter);
                }

                Assert.That(GetRequiredInputs(querySchema), Has.None.AnyOf(optionalInputs));
                Assert.That(GetRequiredInputs(FindTool(tools, "log_get").ProtocolTool.InputSchema), Does.Contain("id"));
                Assert.That(GetRequiredInputs(FindTool(tools, "log_get_many").ProtocolTool.InputSchema), Does.Contain("ids"));
            }
        }

        [Test]
        public async Task GivenStructuredContent_WhenCallingEachTool_ThenTheDocumentedPropertySetsAreReturned()
        {
            string identifier = await CreateLogAsync();

            await using McpClient client = await CreateAuthenticatedClientAsync();

            CallToolResult query = await client.CallToolAsync("log_query", null);
            CallToolResult get = await client.CallToolAsync(
                "log_get",
                new Dictionary<string, object?> { ["id"] = identifier });
            CallToolResult batch = await client.CallToolAsync(
                "log_get_many",
                new Dictionary<string, object?> { ["ids"] = new[] { identifier } });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(query.IsError, Is.Not.True);
                Assert.That(get.IsError, Is.Not.True);
                Assert.That(batch.IsError, Is.Not.True);
                Assert.That(
                    GetPropertyNames(query),
                    Is.EquivalentTo(["logs", "count", "page", "pageSize", "totalCount", "totalPages", "hasMore", "nextPage"]));
                Assert.That(
                    GetPropertyNames(get),
                    Is.EquivalentTo(["id", "date", "time", "timeZone", "template", "data", "createdDateTime", "updatedDateTime"]));
                Assert.That(
                    GetPropertyNames(batch),
                    Is.EquivalentTo(["logs", "count", "missingIds", "omittedIds"]));
            }
        }

        [Test]
        public async Task GivenTheMcpDescription_WhenListingTools_ThenNoWriteToolExists()
        {
            await using McpClient client = await CreateAuthenticatedClientAsync();

            IList<McpClientTool> tools = await client.ListToolsAsync();
            string[] writeVerbs = ["add", "create", "delete", "remove", "update", "write"];

            using (Assert.EnterMultipleScope())
            {
                foreach (McpClientTool tool in tools)
                {
                    Assert.That(
                        writeVerbs.Where(verb => tool.Name.Contains(verb, StringComparison.OrdinalIgnoreCase)),
                        Is.Empty,
                        tool.Name);
                    Assert.That(tool.ProtocolTool.Annotations!.ReadOnlyHint, Is.True, tool.Name);
                }
            }
        }

        [Test]
        public async Task GivenTheMcpTools_WhenListing_ThenNoLanguageSentenceIsAppendedToAnyDescription()
        {
            await using McpClient client = await CreateAuthenticatedClientAsync();

            IList<McpClientTool> tools = await client.ListToolsAsync();
            string[] languageEnforcementMarkers =
            [
                "Always write",
                "British English",
                "must use it",
                "whatever language the user wrote in"
            ];

            using (Assert.EnterMultipleScope())
            {
                foreach (McpClientTool tool in tools)
                {
                    string description = tool.ProtocolTool.Description ?? string.Empty;

                    Assert.That(description, Is.Not.Empty, tool.Name);
                    Assert.That(
                        languageEnforcementMarkers.Where(
                            marker => description.Contains(marker, StringComparison.Ordinal)),
                        Is.Empty,
                        tool.Name);
                }
            }
        }

        [Test]
        public async Task GivenNoFilters_WhenCallingQueryOverTheProtocol_ThenOneBudgetSafePageIsReturned()
        {
            await CreateLogAsync();

            await using McpClient client = await CreateAuthenticatedClientAsync();

            CallToolResult result = await client.CallToolAsync("log_query", null);
            JsonElement structured = result.StructuredContent!.Value;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.IsError, Is.Not.True);
                Assert.That(structured.GetProperty("logs").GetArrayLength(), Is.EqualTo(1));
                Assert.That(structured.GetProperty("count").GetInt32(), Is.EqualTo(1));
                Assert.That(structured.GetProperty("page").GetInt32(), Is.EqualTo(1));
                Assert.That(structured.GetProperty("pageSize").GetInt32(), Is.EqualTo(50));
                Assert.That(structured.GetProperty("totalCount").GetInt32(), Is.EqualTo(1));
                Assert.That(structured.GetProperty("totalPages").GetInt32(), Is.EqualTo(1));
                Assert.That(structured.GetProperty("hasMore").GetBoolean(), Is.False);
                Assert.That(structured.GetProperty("nextPage").ValueKind, Is.EqualTo(JsonValueKind.Null));
            }
        }

        [Test]
        public async Task GivenRomanianLocalisation_WhenCallingQueryOverTheProtocol_ThenRomanianTextIsReturned()
        {
            await CreateWaterDrinkingLogAsync();

            await using McpClient client = await CreateAuthenticatedClientAsync();

            CallToolResult result = await client.CallToolAsync(
                "log_query",
                new Dictionary<string, object?> { ["localisation"] = "ro" });
            JsonElement structured = result.StructuredContent!.Value;
            string logText = structured.GetProperty("logs")[0].GetString()!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.IsError, Is.Not.True);
                Assert.That(logText, Does.Contain("Am b\u0103ut ap\u0103"));
            }
        }

        [Test]
        public async Task GivenNoLocalisation_WhenCallingQueryOverTheProtocol_ThenEnglishTextIsReturned()
        {
            await CreateWaterDrinkingLogAsync();

            await using McpClient client = await CreateAuthenticatedClientAsync();

            CallToolResult result = await client.CallToolAsync("log_query", null);
            JsonElement structured = result.StructuredContent!.Value;
            string logText = structured.GetProperty("logs")[0].GetString()!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.IsError, Is.Not.True);
                Assert.That(logText, Does.Contain("I have drunk water"));
            }
        }

        [Test]
        public async Task GivenAPageSizeAboveTheConfiguredMaximum_WhenCallingQuery_ThenTheToolFails()
        {
            await using McpClient client = await CreateAuthenticatedClientAsync();

            CallToolResult result = await client.CallToolAsync(
                "log_query",
                new Dictionary<string, object?> { ["pageSize"] = 201 });

            Assert.That(result.IsError, Is.True);
        }

        [Test]
        public async Task GivenTheSameFilters_WhenCallingQueryAndTheRestEndpoint_ThenEquivalentLogsAreReturned()
        {
            await CreateLogAsync();

            await using McpClient client = await CreateAuthenticatedClientAsync();

            CallToolResult mcpResult = await client.CallToolAsync(
                "log_query",
                new Dictionary<string, object?> { ["date"] = LogDate, ["pageSize"] = 5 });
            JsonElement restDocument = await GetRestJsonAsync($"/PersonalLog?date={LogDate}&page=1&pageSize=5");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(mcpResult.IsError, Is.Not.True);
                Assert.That(
                    GetStrings(mcpResult.StructuredContent!.Value.GetProperty("logs")),
                    Is.EqualTo(GetStrings(restDocument.GetProperty("logs"))));
            }
        }

        [Test]
        public async Task GivenAStructuredRecord_WhenCallingGetByIdAndTheRestEndpoint_ThenEquivalentRecordsAreReturned()
        {
            string identifier = await CreateLogAsync();

            await using McpClient client = await CreateAuthenticatedClientAsync();

            CallToolResult mcpResult = await client.CallToolAsync(
                "log_get",
                new Dictionary<string, object?> { ["id"] = identifier });
            JsonElement restDocument = await GetRestJsonAsync($"/PersonalLog/{identifier}");
            JsonElement mcpRecord = mcpResult.StructuredContent!.Value;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(mcpResult.IsError, Is.Not.True);
                Assert.That(mcpRecord.GetProperty("id").GetString(), Is.EqualTo(restDocument.GetProperty("id").GetString()));
                Assert.That(mcpRecord.GetProperty("date").GetString(), Is.EqualTo(restDocument.GetProperty("date").GetString()));
                Assert.That(mcpRecord.GetProperty("time").GetString(), Is.EqualTo(restDocument.GetProperty("time").GetString()));
                Assert.That(mcpRecord.GetProperty("timeZone").GetString(), Is.EqualTo(restDocument.GetProperty("timeZone").GetString()));
                Assert.That(mcpRecord.GetProperty("template").GetString(), Is.EqualTo(restDocument.GetProperty("template").GetString()));
            }
        }

        [Test]
        public async Task GivenTheSameIdentifiers_WhenCallingGetManyAndTheRestEndpoint_ThenEquivalentRecordsAreReturned()
        {
            string firstIdentifier = await CreateLogAsync();
            string secondIdentifier = await CreateLogAsync();

            await using McpClient client = await CreateAuthenticatedClientAsync();

            CallToolResult mcpResult = await client.CallToolAsync(
                "log_get_many",
                new Dictionary<string, object?> { ["ids"] = new[] { secondIdentifier, firstIdentifier } });
            JsonElement restDocument = await GetRestJsonAsync(
                $"/PersonalLog/batch?ids={secondIdentifier},{firstIdentifier}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(mcpResult.IsError, Is.Not.True);
                Assert.That(
                    GetIdentifiers(mcpResult.StructuredContent!.Value),
                    Is.EqualTo(new[] { secondIdentifier, firstIdentifier }));
                Assert.That(
                    GetIdentifiers(mcpResult.StructuredContent!.Value),
                    Is.EqualTo(GetIdentifiers(restDocument)));
            }
        }

        [Test]
        public async Task GivenAnUnknownIdentifier_WhenCallingGetManyOverTheProtocol_ThenItIsReportedAsMissing()
        {
            string identifier = await CreateLogAsync();

            await using McpClient client = await CreateAuthenticatedClientAsync();

            CallToolResult result = await client.CallToolAsync(
                "log_get_many",
                new Dictionary<string, object?> { ["ids"] = new[] { identifier, "L000000613" } });
            JsonElement structured = result.StructuredContent!.Value;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.IsError, Is.Not.True);
                Assert.That(structured.GetProperty("count").GetInt32(), Is.EqualTo(1));
                Assert.That(GetStrings(structured.GetProperty("missingIds")), Is.EqualTo(new[] { "L000000613" }));
                Assert.That(structured.GetProperty("omittedIds").GetArrayLength(), Is.Zero);
            }
        }

        private static IEnumerable<string> GetPropertyNames(CallToolResult result)
            => result.StructuredContent!.Value.EnumerateObject().Select(property => property.Name);

        private static IEnumerable<string> GetRequiredInputs(JsonElement schema)
        {
            if (!schema.TryGetProperty("required", out JsonElement required) ||
                required.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            return required
                .EnumerateArray()
                .Select(value => value.GetString()!)
                .ToArray();
        }

        private static IEnumerable<string> GetStrings(JsonElement array)
            => array.EnumerateArray().Select(value => value.GetString()!);

        private static IEnumerable<string> GetIdentifiers(JsonElement document)
            => document
                .GetProperty("logs")
                .EnumerateArray()
                .Select(log => log.GetProperty("id").GetString()!)
                .ToArray();

        private static McpClientTool FindTool(IEnumerable<McpClientTool> tools, string name)
            => tools.Single(tool => string.Equals(tool.Name, name, StringComparison.Ordinal));

        private HttpClientTransport CreateTransport()
        {
            HttpClientTransportOptions options = new()
            {
                Endpoint = new Uri("https://localhost/mcp"),
                TransportMode = HttpTransportMode.StreamableHttp
            };

            return new(options, fixture.Client, null, false);
        }

        private PersonalLogApiFixture CreateEnabledFixture()
        {
            Dictionary<string, string?> settings = new()
            {
                ["McpSettings:IsEnabled"] = "true",
                ["McpSettings:Authority"] = Authority,
                ["McpSettings:Resource"] = Resource,
                ["McpSettings:RequiredScope"] = RequiredScope,
                ["dataStoreSettings:logStorePath"] = Path.Combine(temporaryDirectory, "logs.json"),
                ["nuciLoggerSettings:logFilePath"] = Path.Combine(temporaryDirectory, "application.log")
            };

            return new PersonalLogApiFixture(settings, services =>
                services.PostConfigure<JwtBearerOptions>("McpBearer", options =>
                {
                    options.Configuration = new OpenIdConnectConfiguration { Issuer = Authority };
                    options.TokenValidationParameters.IssuerSigningKey = SigningKey;
                }));
        }

        private async Task<McpClient> CreateAuthenticatedClientAsync()
        {
            fixture.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                CreateToken(RequiredScope));

            return await McpClient.CreateAsync(CreateTransport());
        }

        private async Task<JsonElement> GetRestJsonAsync(string path)
        {
            fixture.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                PersonalLogApiFixture.ApiKey);

            using HttpResponseMessage response = await fixture.Client.GetAsync(path);

            Assert.That(response.IsSuccessStatusCode, Is.True, path);

            using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

            return document.RootElement.Clone();
        }

        private async Task<string> CreateLogAsync()
        {
            fixture.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                PersonalLogApiFixture.ApiKey);

            using StringContent content = new(
                $"{{\"date\":\"{LogDate}\",\"time\":\"{LogTime}\",\"timeZone\":\"{LogTimeZone}\",\"template\":\"{LogTemplate}\",\"data\":{{\"text\":\"protocol test\"}}}}",
                Encoding.UTF8,
                "application/json");

            using HttpResponseMessage response = await fixture.Client.PostAsync("/PersonalLog", content);

            Assert.That(response.IsSuccessStatusCode, Is.True);

            JsonElement document = await GetRestJsonAsync($"/PersonalLog?date={LogDate}&count=100");

            return GetStrings(document.GetProperty("logs")).Last()[..10];
        }

        private async Task CreateWaterDrinkingLogAsync()
        {
            fixture.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                PersonalLogApiFixture.ApiKey);

            using StringContent content = new(
                $"{{\"date\":\"{LogDate}\",\"template\":\"WaterDrinking\",\"data\":{{\"amount\":\"300\",\"amount_currency\":\"ml\"}}}}",
                Encoding.UTF8,
                "application/json");

            using HttpResponseMessage response = await fixture.Client.PostAsync("/PersonalLog", content);

            Assert.That(response.IsSuccessStatusCode, Is.True);
        }

        private static string CreateToken(string scope)
        {
            SecurityTokenDescriptor descriptor = new()
            {
                Issuer = Authority,
                Audience = Resource,
                Claims = new Dictionary<string, object> { ["scope"] = scope },
                SigningCredentials = new(SigningKey, SecurityAlgorithms.HmacSha256),
                Expires = DateTime.UtcNow.AddMinutes(5)
            };

            return new JsonWebTokenHandler().CreateToken(descriptor);
        }
    }
}
