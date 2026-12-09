using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

using NUnit.Framework;

using PersonalLogManager.IntegrationTests.Infrastructure;

namespace PersonalLogManager.IntegrationTests
{
    public abstract class PersonalLogApiTestBase
    {
        protected PersonalLogApiFixture fixture = null!;

        [SetUp]
        public void SetUp()
        {
            fixture = new PersonalLogApiFixture();
        }

        [TearDown]
        public void TearDown()
        {
            fixture.Dispose();
        }

        protected async Task<string> CreateLogAsync(
            string date,
            string? time = null,
            string? timeZone = null,
            string? template = null,
            Dictionary<string, string>? data = null)
        {
            HttpResponseMessage createResponse = await fixture.Client.PostAsJsonAsync(
                "/PersonalLog",
                new
                {
                    date,
                    time,
                    timeZone,
                    template,
                    data
                });

            Assert.That(createResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            JsonDocument response = await GetJsonAsync($"/PersonalLog?date={date}&count=100");
            string logText = response.RootElement.GetProperty("logs")[0].GetString()!;

            return logText[..10];
        }

        protected async Task<JsonDocument> GetJsonAsync(string path)
        {
            HttpResponseMessage response = await fixture.Client.GetAsync(path);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            return (await response.Content.ReadFromJsonAsync<JsonDocument>())!;
        }
    }
}
