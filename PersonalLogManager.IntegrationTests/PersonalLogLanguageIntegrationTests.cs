using System;
using System.Collections.Generic;

using Microsoft.Extensions.DependencyInjection;

using NUnit.Framework;

using PersonalLogManager.Configuration;
using PersonalLogManager.IntegrationTests.Infrastructure;

namespace PersonalLogManager.IntegrationTests
{
    [TestFixture]
    public sealed class PersonalLogLanguageIntegrationTests
    {
        [Test]
        public void GivenCustomLanguageInConfiguration_WhenStarting_ThenTheCustomValueIsUsed()
        {
            Dictionary<string, string?> overrides = new()
            {
                ["LanguageSettings:Language"] = "Norwegian",
                ["LanguageSettings:IsLanguageEnforced"] = "true"
            };

            using PersonalLogApiFixture fixture = new(overrides);

            LanguageSettings settings = fixture.Services.GetRequiredService<LanguageSettings>();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(settings.Language, Is.EqualTo("Norwegian"));
                Assert.That(settings.IsLanguageEnforced, Is.True);
            }
        }

        [Test]
        public void GivenEnforcementEnabledAndBlankLanguageInConfiguration_WhenStarting_ThenInvalidOperationExceptionIsThrown()
        {
            Dictionary<string, string?> overrides = new()
            {
                ["LanguageSettings:Language"] = "",
                ["LanguageSettings:IsLanguageEnforced"] = "true"
            };

            Assert.That(
                () => new PersonalLogApiFixture(overrides),
                Throws.TypeOf<InvalidOperationException>());
        }
    }
}
