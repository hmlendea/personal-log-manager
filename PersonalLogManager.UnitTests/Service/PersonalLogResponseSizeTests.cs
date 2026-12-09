using System.Collections.Generic;
using System.Text.Json;

using NUnit.Framework;

using PersonalLogManager.Api.Models;
using PersonalLogManager.Service;

namespace PersonalLogManager.UnitTests.Service
{
    [TestFixture]
    public sealed class PersonalLogResponseSizeTests
    {
        [Test]
        public void GivenStructuredRecord_WhenEstimatingCharacters_ThenEstimateCoversSerialisedLength()
        {
            GetLogByIdResponse response = new()
            {
                Id = "L000000613",
                Date = "2012-09-05",
                Time = "09:00",
                TimeZone = "UTC",
                Template = "Text",
                Data = new Dictionary<string, string>
                {
                    ["platform"] = "Nucilandia",
                    ["username"] = "solaire_of_astora"
                },
                CreatedDateTime = "2012-09-05T00:00:00Z",
                UpdatedDateTime = "2020-03-01T10:00:00Z"
            };
            PersonalLogLimits limits = new();

            int estimate = PersonalLogResponseSize.EstimateRecordCharacters(response, limits);
            int serialisedLength = JsonSerializer.Serialize(response).Length;

            Assert.That(estimate, Is.GreaterThanOrEqualTo(serialisedLength));
        }

        [Test]
        public void GivenNullStructuredFields_WhenEstimatingCharacters_ThenEstimateIncludesMetadataReserve()
        {
            GetLogByIdResponse response = new();
            PersonalLogLimits limits = new();

            int estimate = PersonalLogResponseSize.EstimateRecordCharacters(response, limits);

            Assert.That(estimate, Is.GreaterThan(limits.RecordMetadataReserveCharacters));
        }
    }
}
