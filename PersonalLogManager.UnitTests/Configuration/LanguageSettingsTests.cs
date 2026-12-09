using System;
using System.Collections.Generic;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using NUnit.Framework;

using PersonalLogManager.Configuration;

namespace PersonalLogManager.UnitTests.Configuration
{
    [TestFixture]
    public sealed class LanguageSettingsTests
    {
        [Test]
        public void GivenNoLanguageConfiguration_WhenBinding_ThenBritishEnglishIsEnforcedByDefault()
        {
            LanguageSettings settings = BindLanguage([]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(settings.Language, Is.EqualTo("British English"));
                Assert.That(settings.IsLanguageEnforced, Is.True);
            }
        }

        [Test]
        public void GivenOverriddenLanguageConfiguration_WhenBinding_ThenOverridesAreApplied()
        {
            Dictionary<string, string?> overrides = new()
            {
                ["LanguageSettings:Language"] = "American English",
                ["LanguageSettings:IsLanguageEnforced"] = "false"
            };

            LanguageSettings settings = BindLanguage(overrides);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(settings.Language, Is.EqualTo("American English"));
                Assert.That(settings.IsLanguageEnforced, Is.False);
            }
        }

        [Test]
        public void GivenEnforcementEnabledAndBlankLanguage_WhenStarting_ThenInvalidOperationExceptionIsThrown()
        {
            Dictionary<string, string?> settings = new()
            {
                ["LanguageSettings:IsLanguageEnforced"] = "true",
                ["LanguageSettings:Language"] = ""
            };

            AssertConfigurationRejected(settings);
        }

        [Test]
        public void GivenEnforcementDisabledAndBlankLanguage_WhenStarting_ThenStartupSucceeds()
        {
            Dictionary<string, string?> settings = new()
            {
                ["LanguageSettings:IsLanguageEnforced"] = "false",
                ["LanguageSettings:Language"] = ""
            };

            IServiceCollection services = new ServiceCollection();

            Assert.That(
                () => services.AddConfigurations(BuildConfiguration(settings)),
                Throws.Nothing);
        }

        [Test]
        public void GivenValidLanguageConfiguration_WhenResolvingServices_ThenASingleLanguageSettingsInstanceIsResolved()
        {
            IServiceCollection services = new ServiceCollection();
            services.AddConfigurations(BuildConfiguration([]));
            using ServiceProvider provider = services.BuildServiceProvider();

            LanguageSettings first = provider.GetRequiredService<LanguageSettings>();
            LanguageSettings second = provider.GetRequiredService<LanguageSettings>();

            Assert.That(first, Is.SameAs(second));
            Assert.That(provider.GetServices<LanguageSettings>(), Has.Exactly(1).Items);
        }

        private static LanguageSettings BindLanguage(IEnumerable<KeyValuePair<string, string?>> settings)
        {
            IConfiguration configuration = BuildConfiguration(settings);
            LanguageSettings language = new();
            configuration.Bind(nameof(LanguageSettings), language);

            return language;
        }

        private static IConfiguration BuildConfiguration(IEnumerable<KeyValuePair<string, string?>> settings) => new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        private static void AssertConfigurationRejected(IEnumerable<KeyValuePair<string, string?>> settings)
        {
            IServiceCollection services = new ServiceCollection();

            Assert.That(
                () => services.AddConfigurations(BuildConfiguration(settings)),
                Throws.TypeOf<InvalidOperationException>());
        }
    }
}
