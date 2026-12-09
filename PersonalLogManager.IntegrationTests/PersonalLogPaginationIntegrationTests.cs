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
    [TestFixture]
    public class PersonalLogPaginationIntegrationTests : PersonalLogApiTestBase
    {
        private const int DefaultMaxResponseCharacters = 24000;
        private const int DefaultMaxFullPageCharacters = 21000;
        private const int DefaultRecordMetadataReserveCharacters = 256;

        private const string FirstDate = "2026-09-18";
        private const string SecondDate = "2026-09-19";
        private const string ThirdDate = "2026-09-20";
        private const string TextTemplate = "Text";

        [Test]
        public async Task GivenPaginationParameters_WhenGettingLogs_ThenThePageStopsAtTheCharacterBudget()
        {
            using PersonalLogApiFixture budgetFixture = CreateSingleRecordPageFixture();
            await CreateLogAsync(budgetFixture, FirstDate);
            await CreateLogAsync(budgetFixture, SecondDate);
            await CreateLogAsync(budgetFixture, ThirdDate);

            JsonDocument response = await GetJsonAsync(budgetFixture, "/PersonalLog?page=1&pageSize=50");

            Assert.That(response.RootElement.GetProperty("count").GetInt32(), Is.EqualTo(1));
            Assert.That(response.RootElement.GetProperty("logs").GetArrayLength(), Is.EqualTo(1));
        }

        [Test]
        public async Task GivenMoreRecordsThanOnePage_WhenGettingLogs_ThenHasMoreIsTrueAndNextPageIsTwo()
        {
            using PersonalLogApiFixture budgetFixture = CreateSingleRecordPageFixture();
            await CreateLogAsync(budgetFixture, FirstDate);
            await CreateLogAsync(budgetFixture, SecondDate);
            await CreateLogAsync(budgetFixture, ThirdDate);

            JsonDocument response = await GetJsonAsync(budgetFixture, "/PersonalLog?page=1&pageSize=50");
            JsonElement root = response.RootElement;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(root.GetProperty("hasMore").GetBoolean(), Is.True);
                Assert.That(root.GetProperty("nextPage").GetInt32(), Is.EqualTo(2));
                Assert.That(root.GetProperty("totalCount").GetInt32(), Is.EqualTo(3));
                Assert.That(root.GetProperty("totalPages").GetInt32(), Is.EqualTo(3));
            }
        }

        [Test]
        public async Task GivenSecondPage_WhenGettingLogs_ThenTheRemainderIsReturnedAndHasMoreIsFalse()
        {
            using PersonalLogApiFixture budgetFixture = CreateSingleRecordPageFixture();
            await CreateLogAsync(budgetFixture, FirstDate);
            await CreateLogAsync(budgetFixture, SecondDate);

            JsonDocument response = await GetJsonAsync(budgetFixture, "/PersonalLog?page=2&pageSize=50");
            JsonElement root = response.RootElement;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(root.GetProperty("count").GetInt32(), Is.EqualTo(1));
                Assert.That(root.GetProperty("hasMore").GetBoolean(), Is.False);
                Assert.That(root.GetProperty("nextPage").ValueKind, Is.EqualTo(JsonValueKind.Null));
            }
        }

        [Test]
        public async Task GivenEveryPage_WhenSerialisingTheResponse_ThenItStaysWithinConfiguredMaxResponseCharacters()
        {
            Dictionary<string, string?> overrides = new()
            {
                ["LimitsSettings:MaxContentLength"] = "400",
                ["LimitsSettings:MaxResponseCharacters"] = "5000",
                ["LimitsSettings:MaxFullMemoryPageCharacters"] = "500",
                ["LimitsSettings:MaxSummaryPageCharacters"] = "1000",
                ["LimitsSettings:RecordMetadataReserveCharacters"] = "50"
            };

            using PersonalLogApiFixture budgetFixture = new(overrides);

            int index = 0;

            while (index < 10)
            {
                await CreateLogAsync(budgetFixture, FirstDate, template: TextTemplate);
                index++;
            }

            int page = 1;

            while (page <= 3)
            {
                JsonDocument response = await GetJsonAsync(budgetFixture, $"/PersonalLog?page={page}&pageSize=50");
                JsonElement logs = response.RootElement.GetProperty("logs");

                int renderedCharacters = 0;

                foreach (JsonElement log in logs.EnumerateArray())
                {
                    renderedCharacters += log.GetString()!.Length + 50;
                }

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(renderedCharacters, Is.LessThanOrEqualTo(500));
                    Assert.That(logs.GetRawText().Length, Is.LessThan(5000));
                }

                if (!response.RootElement.GetProperty("hasMore").GetBoolean())
                {
                    break;
                }

                page++;
            }
        }

        [Test]
        public async Task GivenQueryPageZero_WhenGettingLogs_ThenBadRequestIsReturned()
        {
            HttpResponseMessage response = await fixture.Client.GetAsync("/PersonalLog?page=0");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task GivenQueryPageSizeZero_WhenGettingLogs_ThenBadRequestIsReturned()
        {
            HttpResponseMessage response = await fixture.Client.GetAsync("/PersonalLog?pageSize=0");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task GivenQueryPageSizeAboveTheConfiguredMaximum_WhenGettingLogs_ThenBadRequestIsReturned()
        {
            HttpResponseMessage response = await fixture.Client.GetAsync("/PersonalLog?pageSize=201");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task GivenCustomMaxPageSize_WhenRequestingAboveIt_ThenBadRequestIsReturned()
        {
            Dictionary<string, string?> overrides = new()
            {
                ["LimitsSettings:DefaultPageSize"] = "1",
                ["LimitsSettings:MaxPageSize"] = "2"
            };

            using PersonalLogApiFixture cappedFixture = new(overrides);

            HttpResponseMessage response = await cappedFixture.Client.GetAsync("/PersonalLog?pageSize=3");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task GivenNonNumericPaginationValue_WhenGettingLogs_ThenBadRequestIsReturned()
        {
            HttpResponseMessage response = await fixture.Client.GetAsync("/PersonalLog?page=abc");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task GivenPageBeyondRange_WhenGettingLogs_ThenEmptyCollectionTotalsAndHasMoreFalseAreReturned()
        {
            using PersonalLogApiFixture budgetFixture = CreateSingleRecordPageFixture();
            await CreateLogAsync(budgetFixture, FirstDate);
            await CreateLogAsync(budgetFixture, SecondDate);

            JsonDocument response = await GetJsonAsync(budgetFixture, "/PersonalLog?page=5&pageSize=50");
            JsonElement root = response.RootElement;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(root.GetProperty("logs").GetArrayLength(), Is.EqualTo(0));
                Assert.That(root.GetProperty("count").GetInt32(), Is.EqualTo(0));
                Assert.That(root.GetProperty("totalCount").GetInt32(), Is.EqualTo(2));
                Assert.That(root.GetProperty("totalPages").GetInt32(), Is.EqualTo(2));
                Assert.That(root.GetProperty("hasMore").GetBoolean(), Is.False);
                Assert.That(root.GetProperty("nextPage").ValueKind, Is.EqualTo(JsonValueKind.Null));
            }
        }

        [Test]
        public async Task GivenTwoPages_WhenConcatenatingResults_ThenGlobalOrderingIsPreserved()
        {
            using PersonalLogApiFixture budgetFixture = CreateSingleRecordPageFixture();
            await CreateLogAsync(budgetFixture, FirstDate);
            await CreateLogAsync(budgetFixture, SecondDate);
            await CreateLogAsync(budgetFixture, ThirdDate);

            JsonDocument firstPage = await GetJsonAsync(budgetFixture, "/PersonalLog?page=1&pageSize=50");
            JsonDocument secondPage = await GetJsonAsync(budgetFixture, "/PersonalLog?page=2&pageSize=50");

            string firstLog = firstPage.RootElement.GetProperty("logs")[0].GetString()!;
            string secondLog = secondPage.RootElement.GetProperty("logs")[0].GetString()!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(firstLog, Does.Contain(ThirdDate));
                Assert.That(secondLog, Does.Contain(SecondDate));
            }
        }

        [Test]
        public async Task GivenCustomDefaultPageSizeAndBudgetInConfiguration_WhenGettingLogs_ThenTheConfiguredValuesAreUsed()
        {
            Dictionary<string, string?> overrides = new()
            {
                ["LimitsSettings:MaxContentLength"] = "400",
                ["LimitsSettings:MaxResponseCharacters"] = "5000",
                ["LimitsSettings:MaxFullMemoryPageCharacters"] = "500",
                ["LimitsSettings:MaxSummaryPageCharacters"] = "1000",
                ["LimitsSettings:RecordMetadataReserveCharacters"] = "50",
                ["LimitsSettings:DefaultPageSize"] = "2"
            };

            using PersonalLogApiFixture customFixture = new(overrides);
            await CreateLogAsync(customFixture, FirstDate);

            JsonDocument response = await GetJsonAsync(customFixture, "/PersonalLog?page=1");

            Assert.That(response.RootElement.GetProperty("pageSize").GetInt32(), Is.EqualTo(2));
        }

        [Test]
        public async Task GivenLegacyCountParameter_WhenGettingLogs_ThenBehaviourIsUnchanged()
        {
            await CreateLogAsync(fixture, FirstDate);
            await CreateLogAsync(fixture, SecondDate);

            JsonDocument response = await GetJsonAsync(fixture, "/PersonalLog?count=1");
            JsonElement root = response.RootElement;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(root.GetProperty("logs").GetArrayLength(), Is.EqualTo(1));
                Assert.That(root.GetProperty("count").GetInt32(), Is.EqualTo(1));
                Assert.That(root.GetProperty("page").GetInt32(), Is.EqualTo(1));
                Assert.That(root.GetProperty("pageSize").GetInt32(), Is.EqualTo(1));
                Assert.That(root.GetProperty("totalCount").GetInt32(), Is.EqualTo(1));
                Assert.That(root.GetProperty("totalPages").GetInt32(), Is.EqualTo(0));
                Assert.That(root.GetProperty("hasMore").GetBoolean(), Is.False);
                Assert.That(root.GetProperty("nextPage").ValueKind, Is.EqualTo(JsonValueKind.Null));
            }
        }

        [Test]
        public async Task GivenLegacyCountParameterAboveThePageSizeCeiling_WhenGettingLogs_ThenItIsStillAccepted()
        {
            await CreateLogAsync(fixture, FirstDate);
            await CreateLogAsync(fixture, SecondDate);

            JsonDocument response = await GetJsonAsync(fixture, "/PersonalLog?count=100000");

            Assert.That(response.RootElement.GetProperty("logs").GetArrayLength(), Is.EqualTo(2));
        }

        [Test]
        public async Task GivenFilterValueAboveTheConfiguredMaximum_WhenGettingLogs_ThenBadRequestIsReturned()
        {
            Dictionary<string, string?> overrides = new()
            {
                ["LimitsSettings:MaxSearchPatternLength"] = "4"
            };

            using PersonalLogApiFixture cappedFixture = new(overrides);

            HttpResponseMessage createResponse = await cappedFixture.Client.PostAsJsonAsync(
                "/PersonalLog",
                new
                {
                    date = FirstDate,
                    template = TextTemplate
                });

            Assert.That(createResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            HttpResponseMessage response = await cappedFixture.Client.GetAsync($"/PersonalLog?date={FirstDate}");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task GivenCatastrophicFilterPattern_WhenGettingLogs_ThenBadRequestIsReturnedWithinTheTimeoutBudget()
        {
            Dictionary<string, string?> overrides = new()
            {
                ["LimitsSettings:SearchTimeoutMilliseconds"] = "1"
            };

            using PersonalLogApiFixture timeoutFixture = new(overrides);

            HttpResponseMessage createResponse = await timeoutFixture.Client.PostAsJsonAsync(
                "/PersonalLog",
                new
                {
                    date = new string('a', 40)
                });

            Assert.That(createResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            HttpResponseMessage response = await timeoutFixture.Client.GetAsync("/PersonalLog?date=(a%2B)%2Bb&count=10");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task GivenStoredLogs_WhenQueryingWithoutPaginationParameters_ThenTheLegacyDefaultsAreEchoed()
        {
            await CreateLogAsync(fixture, FirstDate);

            JsonDocument response = await GetJsonAsync(fixture, "/PersonalLog");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.RootElement.GetProperty("page").GetInt32(), Is.EqualTo(1));
                Assert.That(response.RootElement.GetProperty("pageSize").GetInt32(), Is.EqualTo(1));
                Assert.That(response.RootElement.GetProperty("hasMore").GetBoolean(), Is.False);
            }
        }

        private static PersonalLogApiFixture CreateSingleRecordPageFixture()
        {
            Dictionary<string, string?> overrides = new()
            {
                ["LimitsSettings:MaxContentLength"] = "1",
                ["LimitsSettings:MaxResponseCharacters"] = "2",
                ["LimitsSettings:MaxFullMemoryPageCharacters"] = "2",
                ["LimitsSettings:MaxSummaryPageCharacters"] = "2",
                ["LimitsSettings:RecordMetadataReserveCharacters"] = "1"
            };

            return new PersonalLogApiFixture(overrides);
        }

        private static async Task<string> CreateLogAsync(
            PersonalLogApiFixture target,
            string date,
            string template = "Text")
        {
            HttpResponseMessage createResponse = await target.Client.PostAsJsonAsync(
                "/PersonalLog",
                new
                {
                    date,
                    template
                });

            Assert.That(createResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            JsonDocument response = await GetJsonAsync(target, $"/PersonalLog?date={date}&count=100");
            string logText = response.RootElement.GetProperty("logs")[0].GetString()!;

            return logText[..10];
        }

        private static async Task<JsonDocument> GetJsonAsync(PersonalLogApiFixture target, string path)
        {
            HttpResponseMessage response = await target.Client.GetAsync(path);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            return (await response.Content.ReadFromJsonAsync<JsonDocument>())!;
        }
    }
}
