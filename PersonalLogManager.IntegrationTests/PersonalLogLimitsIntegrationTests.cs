using System;
using System.Collections.Generic;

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
    }
}