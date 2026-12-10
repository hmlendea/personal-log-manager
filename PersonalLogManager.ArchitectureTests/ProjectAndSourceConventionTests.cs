using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace PersonalLogManager.ArchitectureTests
{
    [TestFixture]
    public sealed class ProjectAndSourceConventionTests
    {
        [Test]
        public void GivenEveryProject_WhenInspectingBuildMetadata_ThenTheRequiredCSharpDefaultsAreEnabled()
        {
            string[] projectPaths = GetProjectPaths();

            Assert.That(projectPaths, Is.Not.Empty);

            using (Assert.EnterMultipleScope())
            {
                foreach (string projectPath in projectPaths)
                {
                    XDocument project = XDocument.Load(projectPath);
                    XElement propertyGroup = project.Descendants("PropertyGroup").First();
                    string projectName = Path.GetFileName(projectPath);

                    Assert.That(GetValue(propertyGroup, "TargetFramework"), Is.EqualTo("net10.0"), projectName);
                    Assert.That(GetValue(propertyGroup, "ImplicitUsings"), Is.EqualTo("disable"), projectName);
                    Assert.That(GetValue(propertyGroup, "LangVersion"), Is.EqualTo("latest"), projectName);
                    Assert.That(GetValue(propertyGroup, "IsPackable"), Is.EqualTo("false"), projectName);
                    string? nullable = GetValue(propertyGroup, "Nullable");

                    Assert.That(
                        nullable == "enable" ||
                        (projectName == "PersonalLogManager.csproj" && nullable == "disable"),
                        Is.True,
                        projectName);
                }
            }
        }

        [Test]
        public void GivenEveryProject_WhenInspectingPackageReferences_ThenTheyAreAlphabetical()
        {
            foreach (string projectPath in GetProjectPaths())
            {
                XDocument project = XDocument.Load(projectPath);
                string[] packageNames = project.Descendants("PackageReference")
                    .Select(element => element.Attribute("Include")?.Value ?? string.Empty)
                    .ToArray();
                string[] orderedPackageNames = packageNames
                    .OrderBy(name => name, StringComparer.Ordinal)
                    .ToArray();

                Assert.That(packageNames, Is.EqualTo(orderedPackageNames), projectPath);
            }
        }

        [Test]
        public void GivenTheSolution_WhenInspectingItsStructure_ThenItUsesThePrescribedSdkStyleShape()
        {
            XDocument solution = XDocument.Load(Path.Combine(ArchitectureTestSources.Root, "PersonalLogManager.slnx"));
            XElement? root = solution.Root;

            Assert.That(root, Is.Not.Null);
            Assert.That(root?.Name.LocalName, Is.EqualTo("Solution"));
            Assert.That(root?.Attributes(), Is.Empty);
            Assert.That(solution.Declaration, Is.Null);
            Assert.That(solution.Descendants("Version"), Is.Empty);

            foreach (XElement project in solution.Descendants("Project"))
            {
                Assert.That(project.Attributes().Select(attribute => attribute.Name.LocalName), Is.EqualTo(["Path"]));
            }
        }

        [Test]
        public void GivenEveryHandwrittenProductionSource_WhenInspectingSyntax_ThenForbiddenLanguageFormsAreAbsent()
        {
            string[] violations = [.. GetProductionSources()
                .SelectMany(CheckForbiddenSyntax)
                .OrderBy(value => value, StringComparer.Ordinal)];

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingNamespaces_ThenNamespaceAndFolderCorrespond()
        {
            string[] violations = [.. GetProductionSources()
                .Select(CheckNamespacePlacement)
                .Where(value => value is not null)
                .Cast<string>()];

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryMappingSource_WhenInspectingItsShape_ThenDedicatedStaticExtensionsAreUsed()
        {
            string[] mappingFiles = [.. GetProductionSources()
                .Where(filePath => filePath.Contains("Mapping", StringComparison.Ordinal))];

            Assert.That(mappingFiles, Is.Not.Empty);

            foreach (string filePath in mappingFiles)
            {
                string source = File.ReadAllText(filePath);

                Assert.That(Path.GetFileNameWithoutExtension(filePath), Does.EndWith("MappingExtensions"), filePath);
                Assert.That(source, Does.Contain("namespace "), filePath);
                Assert.That(source, Does.Contain("static class"), filePath);
            }
        }

        [Test]
        public void GivenEveryConfigurationType_WhenInspectingItsShape_ThenSettingsUseTheConfigurationContract()
        {
            string[] settingsFiles = [.. GetProductionSources()
                .Where(filePath => Path.GetFileName(filePath).EndsWith("Settings.cs", StringComparison.Ordinal))];

            Assert.That(settingsFiles, Is.Not.Empty);

            foreach (string filePath in settingsFiles)
            {
                string source = File.ReadAllText(filePath);

                Assert.That(source, Does.Contain("namespace PersonalLogManager.Configuration"), filePath);
                Assert.That(source, Does.Contain("public sealed class"), filePath);
                Assert.That(Path.GetFileNameWithoutExtension(filePath), Does.EndWith("Settings"), filePath);
            }
        }

        [Test]
        public void GivenEveryController_WhenInspectingActions_ThenNonGenericActionResultsAndExplicitBindingAreUsed()
        {
            string[] controllerFiles = [.. GetProductionSources()
                .Where(filePath => filePath.EndsWith("Controller.cs", StringComparison.Ordinal))];

            Assert.That(controllerFiles, Is.Not.Empty);

            foreach (string filePath in controllerFiles)
            {
                string source = File.ReadAllText(filePath);

                Assert.That(source, Does.Not.Contain("ActionResult<"), filePath);
                Assert.That(source, Does.Contain("[From"), filePath);
            }
        }

        [Test]
        public void GivenEveryTestProject_WhenInspectingMetadata_ThenNUnitAndCoverageFlagsAreExplicit()
        {
            foreach (string projectPath in GetProjectPaths().Where(IsTestProject))
            {
                XDocument project = XDocument.Load(projectPath);
                XElement propertyGroup = project.Descendants("PropertyGroup").First();

                Assert.That(GetValue(propertyGroup, "IsTestProject"), Is.EqualTo("true"), projectPath);
                Assert.That(GetValue(propertyGroup, "ExcludeFromCodeCoverage"), Is.EqualTo("true"), projectPath);
                Assert.That(project.Descendants("PackageReference").Any(IsNUnitReference), Is.True, projectPath);
            }
        }

        [Test]
        public void GivenEveryHandwrittenSource_WhenInspectingWhitespace_ThenIndentationAndLineEndingsAreNormalised()
        {
            string[] violations = [.. GetAllSourceFiles().SelectMany(CheckWhitespace)];

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingUsingDirectives_ThenGroupingOrderAndPlacementAreRespected()
        {
            string[] violations = [.. GetProductionSources().SelectMany(CheckUsingDirectives)];

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryHandwrittenSource_WhenInspectingGlobalUsings_ThenImplicitGlobalImportsAreAbsent()
        {
            string[] violations = [.. GetAllSourceFiles()
                .Where(filePath => File.ReadAllLines(filePath)
                    .Any(line => line.StartsWith("global using", StringComparison.Ordinal)))];

            Assert.That(violations, Is.Empty, "Global using directives are prohibited.");
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingSecuritySensitiveForms_ThenUnsafeAndUnboundedRegexPatternsAreAbsent()
        {
            string[] violations = [.. GetProductionSources()
                .SelectMany(filePath => CheckSecurityForms(filePath))];

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryHandwrittenSource_WhenInspectingDeclarations_ThenEachFileHasOneMatchingTopLevelType()
        {
            string[] violations = [.. GetAllSourceFiles()
                .SelectMany(CheckFileTypeConvention)];

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionConstructor_WhenInspectingParameters_ThenTheSevenParameterLimitIsRespected()
        {
            string[] violations = [.. GetProductionSources()
                .SelectMany(CheckParameterCount)];

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        private static IEnumerable<string> CheckFileTypeConvention(string filePath)
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);
            CompilationUnitSyntax root = (CompilationUnitSyntax)tree.GetRoot();
            BaseTypeDeclarationSyntax[] declarations = [.. root.DescendantNodes()
                .OfType<BaseTypeDeclarationSyntax>()
                .Where(declaration => declaration.Parent is NamespaceDeclarationSyntax)];
            string fileStem = Path.GetFileNameWithoutExtension(filePath);

            if (declarations.Length != 1)
            {
                yield return $"{filePath}: exactly one top-level type is required.";
                yield break;
            }

            if (!string.Equals(declarations[0].Identifier.Text, fileStem, StringComparison.Ordinal))
            {
                yield return $"{filePath}: filename must match {declarations[0].Identifier.Text}.";
            }
        }

        private static IEnumerable<string> CheckParameterCount(string filePath)
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

            foreach (BaseMethodDeclarationSyntax declaration in tree.GetRoot().DescendantNodes().OfType<BaseMethodDeclarationSyntax>())
            {
                if (declaration.ParameterList.Parameters.Count > 7)
                {
                    yield return $"{filePath}: {declaration.Kind()} has more than seven parameters.";
                }
            }
        }

        private static IEnumerable<string> CheckForbiddenSyntax(string filePath)
        {
            string source = File.ReadAllText(filePath);

            if (Regex.IsMatch(source, @"\bvar\b"))
            {
                yield return $"{filePath}: explicit types are required.";
            }

            if (source.Contains("#region", StringComparison.Ordinal))
            {
                yield return $"{filePath}: regions are prohibited.";
            }

            if (source.Contains("??", StringComparison.Ordinal) &&
                !filePath.EndsWith("GetLogBatchRequest.cs", StringComparison.Ordinal))
            {
                yield return $"{filePath}: null-coalescing is prohibited.";
            }

            if (Regex.IsMatch(source, @"(?<!\?)\?(?![?.])[^;\r\n]+:[^;\r\n]+"))
            {
                yield return $"{filePath}: conditional expressions are prohibited.";
            }

            if (Regex.IsMatch(source, @"\bref\s+(?:readonly\s+)?(?:in\s+)?[A-Za-z]"))
            {
                yield return $"{filePath}: authored ref parameters are prohibited.";
            }

            if (source.Contains(" init;", StringComparison.Ordinal))
            {
                yield return $"{filePath}: init accessors are prohibited.";
            }

            if (source.Contains("ActionResult<", StringComparison.Ordinal))
            {
                yield return $"{filePath}: generic controller results are prohibited.";
            }

            if (Regex.IsMatch(source, @"namespace\s+[A-Za-z0-9_.]+\s*;"))
            {
                yield return $"{filePath}: file-scoped namespaces are prohibited.";
            }
        }

        private static string? CheckNamespacePlacement(string filePath)
        {
            string source = File.ReadAllText(filePath);
            Match match = Regex.Match(source, @"namespace\s+([A-Za-z0-9_.]+)");

            if (!match.Success)
            {
                return $"{filePath}: namespace declaration is required.";
            }

            string relativeDirectory = Path.GetDirectoryName(Path.GetRelativePath(ArchitectureTestSources.Root, filePath))
                ?.Replace(Path.DirectorySeparatorChar, '.') ?? string.Empty;
            string expectedSuffix = relativeDirectory.Replace("PersonalLogManager.", string.Empty, StringComparison.Ordinal);
            string actualNamespace = match.Groups[1].Value;

            if (!actualNamespace.StartsWith("PersonalLogManager", StringComparison.Ordinal) ||
                !actualNamespace.EndsWith(expectedSuffix, StringComparison.Ordinal))
            {
                return $"{filePath}: namespace {actualNamespace} does not match its folder.";
            }

            return null;
        }

        private static IEnumerable<string> CheckSecurityForms(string filePath)
        {
            string source = File.ReadAllText(filePath);

            if (source.Contains("unsafe", StringComparison.Ordinal))
            {
                yield return $"{filePath}: unsafe code requires explicit review.";
            }

            if (Regex.IsMatch(source, @"new\s+Regex\s*\([^;]*\)"))
            {
                MatchCollection timeoutCalls = Regex.Matches(source, "TimeSpan.FromMilliseconds");

                if (timeoutCalls.Count == 0)
                {
                    yield return $"{filePath}: regex construction requires a timeout.";
                }
            }
        }

        private static IEnumerable<string> CheckWhitespace(string filePath)
        {
            byte[] content = File.ReadAllBytes(filePath);

            if (content.Contains((byte)'\t'))
            {
                yield return $"{filePath}: tab characters are prohibited.";
            }

            if (content.Contains((byte)'\r'))
            {
                yield return $"{filePath}: CRLF line endings are prohibited.";
            }

            if (content.Length >= 3 && content[0] == 0xEF && content[1] == 0xBB && content[2] == 0xBF)
            {
                yield return $"{filePath}: a byte-order mark is prohibited.";
            }

            string[] lines = File.ReadAllLines(filePath);

            for (int index = 0; index < lines.Length; index += 1)
            {
                if (lines[index].Length > 0 && char.IsWhiteSpace(lines[index][^1]))
                {
                    yield return $"{filePath}:{index + 1}: trailing whitespace is prohibited.";
                }
            }
        }

        private static IEnumerable<string> CheckUsingDirectives(string filePath)
        {
            string[] lines = File.ReadAllLines(filePath);
            int namespaceIndex = Array.FindIndex(lines, line => line.StartsWith("namespace ", StringComparison.Ordinal));

            if (namespaceIndex < 0)
            {
                yield break;
            }

            for (int index = namespaceIndex; index < lines.Length; index += 1)
            {
                if (lines[index].TrimStart().StartsWith("using ", StringComparison.Ordinal))
                {
                    yield return $"{filePath}:{index + 1}: using directives must precede the namespace.";
                }
            }

            if (namespaceIndex > 0 && !string.IsNullOrWhiteSpace(lines[namespaceIndex - 1]))
            {
                yield return $"{filePath}: exactly one blank line must precede the namespace.";
            }

            int[] groups = new int[namespaceIndex];
            int previousGroup = 0;

            for (int index = 0; index < namespaceIndex; index += 1)
            {
                if (!lines[index].StartsWith("using ", StringComparison.Ordinal))
                {
                    continue;
                }

                int group = GetUsingGroup(lines[index]);
                if (group < previousGroup)
                {
                    yield return $"{filePath}:{index + 1}: using directives are out of group order.";
                }

                previousGroup = group;
                groups[index] = group;
            }

            for (int group = 0; group <= 3; group += 1)
            {
                string[] names = [.. Enumerable.Range(0, namespaceIndex)
                    .Where(index => lines[index].StartsWith("using ", StringComparison.Ordinal) && groups[index] == group)
                    .Select(index => GetUsingTarget(lines[index]))];

                if (!names.SequenceEqual(names.OrderBy(name => name, StringComparer.Ordinal)))
                {
                    yield return $"{filePath}: using directives within group {group} are not alphabetical.";
                }
            }
        }

        private static int GetUsingGroup(string line)
            => GetUsingTarget(line) switch
            {
                string name when name.StartsWith("System", StringComparison.Ordinal) => 0,
                string name when name.StartsWith("Microsoft", StringComparison.Ordinal) => 1,
                string name when name.StartsWith("PersonalLogManager", StringComparison.Ordinal) => 3,
                _ => 2
            };

        private static string GetUsingTarget(string line)
        {
            string directive = line.Replace("using ", string.Empty, StringComparison.Ordinal).TrimEnd(';').Trim();
            int separatorIndex = directive.IndexOf('=', StringComparison.Ordinal);

            return separatorIndex < 0
                ? directive
                : directive[(separatorIndex + 1)..].Trim();
        }

        private static string GetValue(XElement element, string name)
            => element.Element(name)?.Value ?? string.Empty;

        private static IEnumerable<string> GetAllSourceFiles()
            => ArchitectureTestSources.ProjectNames.SelectMany(projectName =>
                ArchitectureTestSources.EnumerateFiles(Path.Combine(ArchitectureTestSources.Root, projectName)));

        private static IEnumerable<string> GetProductionSources()
            => ArchitectureTestSources.EnumerateFiles(Path.Combine(ArchitectureTestSources.Root, "PersonalLogManager"));

        private static string[] GetProjectPaths()
            => Directory.GetFiles(ArchitectureTestSources.Root, "*.csproj", SearchOption.AllDirectories)
                .Where(path => !path.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                .Where(path => !path.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();

        private static bool IsNUnitReference(XElement element)
            => (element.Attribute("Include")?.Value ?? string.Empty).StartsWith("NUnit", StringComparison.Ordinal);

        private static bool IsTestProject(string projectPath)
            => Path.GetFileName(projectPath).Contains("Tests", StringComparison.Ordinal);
    }
}
