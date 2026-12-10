using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;

using NUnit.Framework;

namespace PersonalLogManager.ArchitectureTests
{
    [TestFixture]
    public sealed class ConfigurationAndSecurityConventionTests
    {
        [Test]
        public void GivenTheApplicationConfiguration_WhenInspectingKeys_ThenSectionAndPropertyNamesAreCamelCase()
        {
            string configurationPath = Path.Combine(ArchitectureTestSources.Root, "PersonalLogManager", "appsettings.json");
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(configurationPath));

            foreach (JsonProperty section in document.RootElement.EnumerateObject())
            {
                Assert.That(section.Name, Does.Match("^[a-z][A-Za-z0-9]*$"), section.Name);

                foreach (JsonProperty property in section.Value.EnumerateObject())
                {
                    Assert.That(property.Name, Does.Match("^[a-z][A-Za-z0-9]*$"), $"{section.Name}.{property.Name}");
                }
            }
        }

        [Test]
        public void GivenEveryProductionConfigurationClass_WhenInspectingDeclarations_ThenSettingsAreSealedAndNamespaced()
        {
            Type[] settingsTypes = typeof(Program).Assembly.GetTypes()
                .Where(type => type.Name.EndsWith("Settings", StringComparison.Ordinal))
                .ToArray();

            Assert.That(settingsTypes, Is.Not.Empty);

            foreach (Type settingsType in settingsTypes)
            {
                Assert.That(settingsType.IsSealed, Is.True, settingsType.FullName);
                Assert.That(settingsType.Namespace, Is.EqualTo("PersonalLogManager.Configuration"), settingsType.FullName);
            }
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingRegexConstruction_ThenEachRegexHasAResourceLimit()
        {
            List<string> violations = [];

            foreach (string filePath in ArchitectureTestSources.EnumerateFiles(
                Path.Combine(ArchitectureTestSources.Root, "PersonalLogManager")))
            {
                string source = File.ReadAllText(filePath);

                foreach (Match match in Regex.Matches(source, @"new\s+Regex\s*\("))
                {
                    string suffix = source[match.Index..Math.Min(source.Length, match.Index + 600)];

                    if (!suffix.Contains("TimeSpan", StringComparison.Ordinal) &&
                        !suffix.Contains("NonBacktracking", StringComparison.Ordinal))
                    {
                        violations.Add($"{filePath}: regex construction lacks a timeout or non-backtracking option.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenTheApplicationConfiguration_WhenInspectingSecretValues_ThenOnlyPlaceholdersAreTracked()
        {
            string configurationPath = Path.Combine(ArchitectureTestSources.Root, "PersonalLogManager", "appsettings.json");
            string configuration = File.ReadAllText(configurationPath);

            Assert.That(
                Regex.IsMatch(configuration, @"(?i)(password|passwd|pwd|passphrase|secret|token|api[_-]?key)"),
                Is.True);
            Assert.That(configuration, Does.Not.Contain("ghp_"));
            Assert.That(configuration, Does.Not.Contain("sk-"));
            Assert.That(configuration, Does.Not.Contain("-----BEGIN"));
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingUnsafeAndWeakTransportForms_ThenTheyAreAbsent()
        {
            List<string> violations = [];

            foreach (string filePath in ArchitectureTestSources.EnumerateFiles(
                Path.Combine(ArchitectureTestSources.Root, "PersonalLogManager")))
            {
                string source = File.ReadAllText(filePath);

                if (Regex.IsMatch(source, @"\bunsafe\b|AllowAnyOrigin\(|IgnoreAntiforgeryToken|DangerousAcceptAnyServerCertificateValidator"))
                {
                    violations.Add($"{filePath}: unsafe or unrestricted transport form detected.");
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenProductionSourceFiles_WhenInspectingTrackedSecrets_ThenCredentialAssignmentsAreAbsent()
        {
            List<string> violations = [];

            foreach (string filePath in ArchitectureTestSources.EnumerateFiles(
                Path.Combine(ArchitectureTestSources.Root, "PersonalLogManager")))
            {
                string source = File.ReadAllText(filePath);

                if (Regex.IsMatch(source, "(?i)(password|passwd|pwd|passphrase|secret|token|api[_-]?key)\\s*[:=]\\s*[\\\"'][^\\\"']{8,}[\\\"']"))
                {
                    violations.Add($"{filePath}: hardcoded credential assignment detected.");
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenTheProductionAssembly_WhenInspectingFriendAssemblies_ThenInternalsVisibleToIsAbsent()
            => Assert.That(
                typeof(Program).Assembly.GetCustomAttributes<InternalsVisibleToAttribute>(),
                Is.Empty);
    }
}
