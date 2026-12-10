using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

using Microsoft.Extensions.DependencyInjection;

using NUnit.Framework;

using PersonalLogManager.IntegrationTests.Infrastructure;
using PersonalLogManager.Service;

namespace PersonalLogManager.IntegrationTests
{
    [TestFixture]
    public sealed class PersonalLogLimitsIntegrationTests : PersonalLogApiTestBase
    {
        [Test]
        public void GivenCustomLimitsInConfiguration_WhenStarting_ThenTheCustomValuesAreUsed()
        {
            Dictionary<string, string?> overrides = new()
            {
                ["LimitsSettings:MaxContentLength"] = "22000",
                ["LimitsSettings:MaxSummaryLength"] = "400",
                ["LimitsSettings:MaxResponseCharacters"] = "30000",
                ["LimitsSettings:MaxFullMemoryPageCharacters"] = "25000",
                ["LimitsSettings:MaxSummaryPageCharacters"] = "10000",
                ["LimitsSettings:RecordMetadataReserveCharacters"] = "128",
                ["LimitsSettings:MaxTagsPerMemory"] = "15",
                ["LimitsSettings:MaxTagLength"] = "48",
                ["LimitsSettings:DefaultPageSize"] = "10",
                ["LimitsSettings:MaxPageSize"] = "25",
                ["LimitsSettings:MaxBatchIdentifiers"] = "50",
                ["LimitsSettings:MaxSearchPatternLength"] = "128",
                ["LimitsSettings:SearchTimeoutMilliseconds"] = "500"
            };

            using PersonalLogApiFixture fixture = new(overrides);

            PersonalLogLimits limits = fixture.Services.GetRequiredService<PersonalLogLimits>();

            Assert.That(limits.MaxContentLength, Is.EqualTo(22000));
            Assert.That(limits.MaxSummaryLength, Is.EqualTo(400));
            Assert.That(limits.MaxResponseCharacters, Is.EqualTo(30000));
            Assert.That(limits.MaxFullMemoryPageCharacters, Is.EqualTo(25000));
            Assert.That(limits.MaxSummaryPageCharacters, Is.EqualTo(10000));
            Assert.That(limits.RecordMetadataReserveCharacters, Is.EqualTo(128));
            Assert.That(limits.MaxTagsPerMemory, Is.EqualTo(15));
            Assert.That(limits.MaxTagLength, Is.EqualTo(48));
            Assert.That(limits.DefaultPageSize, Is.EqualTo(10));
            Assert.That(limits.MaxPageSize, Is.EqualTo(25));
            Assert.That(limits.MaxBatchIdentifiers, Is.EqualTo(50));
            Assert.That(limits.MaxSearchPatternLength, Is.EqualTo(128));
            Assert.That(limits.SearchTimeoutMilliseconds, Is.EqualTo(500));
        }

        [Test]
        public void GivenInvalidLimitsInConfiguration_WhenStarting_ThenInvalidOperationExceptionIsThrown()
        {
            Dictionary<string, string?> overrides = new()
            {
                ["LimitsSettings:MaxContentLength"] = "30000"
            };

            Assert.That(
                () => new PersonalLogApiFixture(overrides),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public async Task GivenStoredLogAtTheDefaultLimits_WhenPosting_ThenSuccessIsReturned()
        {
            Dictionary<string, string> data = new()
            {
                ["content"] = new string('a', 20000)
            };

            HttpResponseMessage response = await fixture.Client.PostAsJsonAsync(
                "/PersonalLog",
                new { date = "2026-09-19", data });

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [Test]
        public async Task GivenStoredLogAboveTheDefaultContentLimit_WhenPosting_ThenBadRequestIsReturned()
        {
            Dictionary<string, string> data = new()
            {
                ["content"] = new string('a', 20001)
            };

            HttpResponseMessage response = await fixture.Client.PostAsJsonAsync(
                "/PersonalLog",
                new { date = "2026-09-19", data });

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task GivenStoredLogAboveTheDefaultDataKeyCount_WhenPosting_ThenBadRequestIsReturned()
        {
            Dictionary<string, string> data = BuildData(21);

            HttpResponseMessage response = await fixture.Client.PostAsJsonAsync(
                "/PersonalLog",
                new { date = "2026-09-19", data });

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task GivenStoredLogAboveTheDefaultDataKeyLength_WhenPosting_ThenBadRequestIsReturned()
        {
            Dictionary<string, string> data = new()
            {
                [new string('a', 65)] = "Astora"
            };

            HttpResponseMessage response = await fixture.Client.PostAsJsonAsync(
                "/PersonalLog",
                new { date = "2026-09-19", data });

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task GivenCustomLimitsInConfiguration_WhenPostingAboveThem_ThenBadRequestIsReturned()
        {
            Dictionary<string, string?> overrides = new()
            {
                ["LimitsSettings:MaxContentLength"] = "4"
            };

            using PersonalLogApiFixture limitedFixture = new(overrides);
            HttpResponseMessage response = await limitedFixture.Client.PostAsJsonAsync(
                "/PersonalLog",
                new
                {
                    date = "2026-09-19",
                    data = new Dictionary<string, string> { ["content"] = "Astora" }
                });

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task GivenCustomLimitsInConfiguration_WhenPostingBelowThem_ThenSuccessIsReturned()
        {
            Dictionary<string, string?> overrides = new()
            {
                ["LimitsSettings:MaxContentLength"] = "8"
            };

            using PersonalLogApiFixture limitedFixture = new(overrides);
            HttpResponseMessage response = await limitedFixture.Client.PostAsJsonAsync(
                "/PersonalLog",
                new
                {
                    date = "2026-09-19",
                    data = new Dictionary<string, string> { ["content"] = "Astora" }
                });

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [Test]
        public async Task GivenInvalidUpdate_WhenUpdating_ThenBadRequestIsReturnedAndTheRecordIsUnchanged()
        {
            string identifier = await CreateLogAsync(
                "2026-09-19",
                template: "Text",
                data: new Dictionary<string, string> { ["content"] = "Astora" });

            HttpResponseMessage response = await fixture.Client.PutAsJsonAsync(
                $"/PersonalLog/{identifier}",
                new { data = new Dictionary<string, string> { ["content"] = new string('a', 20001) } });

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

            JsonDocument stored = await GetJsonAsync($"/PersonalLog/{identifier}");
            Assert.That(stored.RootElement.GetProperty("data").GetProperty("content").GetString(), Is.EqualTo("Astora"));
        }

        private static Dictionary<string, string> BuildData(int count)
        {
            Dictionary<string, string> data = [];

            for (int index = 0; index < count; index += 1)
            {
                data[$"key{index}"] = "value";
            }

            return data;
        }
    }
}