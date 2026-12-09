using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

using NUnit.Framework;

namespace PersonalLogManager.IntegrationTests
{
    [TestFixture]
    public sealed class PersonalLogBatchIntegrationTests : PersonalLogApiTestBase
    {
        private const string FirstDate = "2026-09-18";
        private const string SecondDate = "2026-09-19";
        private const string ThirdDate = "2026-09-20";
        private const string TextTemplate = "Text";

        [Test]
        public async Task GivenRepeatedIdsQueryParameters_WhenGettingBatch_ThenRecordsAreReturned()
        {
            string firstId = await CreateLogAsync(FirstDate, template: TextTemplate);
            string secondId = await CreateLogAsync(SecondDate, template: TextTemplate);

            JsonDocument response = await GetJsonAsync(
                $"/PersonalLog/batch?ids={firstId}&ids={secondId}");

            Assert.That(
                GetIdentifiers(response),
                Is.EqualTo(new[] { firstId, secondId }));
        }

        [Test]
        public async Task GivenCommaSeparatedIds_WhenGettingBatch_ThenRecordsAreReturned()
        {
            string firstId = await CreateLogAsync(FirstDate, template: TextTemplate);
            string secondId = await CreateLogAsync(SecondDate, template: TextTemplate);

            JsonDocument response = await GetJsonAsync(
                $"/PersonalLog/batch?ids={firstId},{secondId}");

            Assert.That(
                GetIdentifiers(response),
                Is.EqualTo(new[] { firstId, secondId }));
        }

        [Test]
        public async Task GivenMixedQueryForms_WhenGettingBatch_ThenBothFormatsAreAccepted()
        {
            string firstId = await CreateLogAsync(FirstDate, template: TextTemplate);
            string secondId = await CreateLogAsync(SecondDate, template: TextTemplate);
            string thirdId = await CreateLogAsync(ThirdDate, template: TextTemplate);

            JsonDocument response = await GetJsonAsync(
                $"/PersonalLog/batch?ids={firstId},{secondId}&ids={thirdId}");

            Assert.That(
                GetIdentifiers(response),
                Is.EqualTo(new[] { firstId, secondId, thirdId }));
        }

        [Test]
        public async Task GivenDuplicateIds_WhenGettingBatch_ThenEachRecordIsReturnedOnce()
        {
            string identifier = await CreateLogAsync(FirstDate, template: TextTemplate);

            JsonDocument response = await GetJsonAsync(
                $"/PersonalLog/batch?ids={identifier},%20{identifier.ToLowerInvariant()}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.RootElement.GetProperty("logs").GetArrayLength(), Is.EqualTo(1));
                Assert.That(response.RootElement.GetProperty("count").GetInt32(), Is.EqualTo(1));
            }
        }

        [Test]
        public async Task GivenUnknownIds_WhenGettingBatch_ThenMissingIdsAreReturnedWithStatusOk()
        {
            JsonDocument response = await GetJsonAsync(
                "/PersonalLog/batch?ids=L000000613,L000000873");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.RootElement.GetProperty("logs").GetArrayLength(), Is.Zero);
                Assert.That(
                    response.RootElement.GetProperty("missingIds").GetArrayLength(),
                    Is.EqualTo(2));
                Assert.That(response.RootElement.GetProperty("omittedIds").GetArrayLength(), Is.Zero);
            }
        }

        [Test]
        public async Task GivenNoIds_WhenGettingBatch_ThenBadRequestIsReturned()
        {
            HttpResponseMessage response = await fixture.Client.GetAsync("/PersonalLog/batch");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task GivenBlankIdSegment_WhenGettingBatch_ThenBadRequestIsReturned()
        {
            HttpResponseMessage response = await fixture.Client.GetAsync(
                "/PersonalLog/batch?ids=L000000613,%20");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task GivenIdentifiersAboveTheConfiguredMaximum_WhenGettingBatch_ThenBadRequestIsReturned()
        {
            using Infrastructure.PersonalLogApiFixture cappedFixture = new(new Dictionary<string, string?>
            {
                ["LimitsSettings:MaxBatchIdentifiers"] = "2"
            });

            HttpResponseMessage response = await cappedFixture.Client.GetAsync(
                "/PersonalLog/batch?ids=L000000613,L000000873,L000001024");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task GivenLiteralBatchSegment_WhenRequesting_ThenTheBatchActionIsSelected()
        {
            HttpResponseMessage response = await fixture.Client.GetAsync(
                "/PersonalLog/batch?ids=L000000613");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [Test]
        public async Task GivenStandardIdentifier_WhenRequestingSingleLog_ThenTheByIdActionIsStillSelected()
        {
            string identifier = await CreateLogAsync(FirstDate, template: TextTemplate);

            JsonDocument response = await GetJsonAsync($"/PersonalLog/{identifier}");

            Assert.That(response.RootElement.GetProperty("id").GetString(), Is.EqualTo(identifier));
        }

        [Test]
        public async Task GivenBatchRecords_WhenGettingBatch_ThenRecordsAreStructured()
        {
            string identifier = await CreateLogAsync(FirstDate, template: TextTemplate);

            JsonDocument response = await GetJsonAsync($"/PersonalLog/batch?ids={identifier}");
            JsonElement log = response.RootElement.GetProperty("logs")[0];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(log.GetProperty("id").GetString(), Is.EqualTo(identifier));
                Assert.That(log.TryGetProperty("date", out _), Is.True);
                Assert.That(log.TryGetProperty("logs", out _), Is.False);
                Assert.That(response.RootElement.TryGetProperty("page", out _), Is.False);
            }
        }

        private static string[] GetIdentifiers(JsonDocument response)
        {
            List<string> identifiers = [];

            foreach (JsonElement log in response.RootElement.GetProperty("logs").EnumerateArray())
            {
                identifiers.Add(log.GetProperty("id").GetString()!);
            }

            return identifiers.ToArray();
        }
    }
}
