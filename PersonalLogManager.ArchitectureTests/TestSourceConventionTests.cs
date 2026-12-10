using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis;

using NUnit.Framework;

namespace PersonalLogManager.ArchitectureTests
{
    [TestFixture]
    public sealed class TestSourceConventionTests
    {
        [Test]
        public void GivenEveryTestClass_WhenInspectingDeclarations_ThenSubjectBasedNamesAndNUnitFixturesAreUsed()
        {
            string[] testSources = [.. GetTestSources()];

            Assert.That(testSources, Is.Not.Empty);

            foreach (string filePath in testSources)
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (ClassDeclarationSyntax declaration in tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
                {
                    bool declaresTests = declaration.Members
                        .OfType<MethodDeclarationSyntax>()
                        .Any(method => HasAttribute(method.AttributeLists, "Test") ||
                            HasAttribute(method.AttributeLists, "TestCase"));

                    if (!declaresTests)
                    {
                        continue;
                    }

                    Assert.That(declaration.Identifier.Text, Does.EndWith("Tests"), filePath);
                    Assert.That(
                        HasAttribute(declaration.AttributeLists, "TestFixture"),
                        Is.True,
                        $"{filePath}: {declaration.Identifier.Text} requires [TestFixture].");
                }
            }
        }

        [Test]
        public void GivenEveryTestFixture_WhenInspectingMethodNames_ThenGivenWhenThenNamingIsUsed()
        {
            List<string> violations = [];

            foreach (string filePath in GetTestSources())
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (MethodDeclarationSyntax method in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
                {
                    bool isTest = HasAttribute(method.AttributeLists, "Test") ||
                        HasAttribute(method.AttributeLists, "TestCase");

                    if (!isTest)
                    {
                        continue;
                    }

                    if (!Regex.IsMatch(method.Identifier.Text, "^Given[A-Za-z0-9]+_When[A-Za-z0-9]+_Then[A-Za-z0-9]+$"))
                    {
                        violations.Add($"{filePath}: {method.Identifier.Text} must follow Given_When_Then.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryParameterisedTest_WhenInspectingCases_ThenAtLeastTwoCasesAreDeclared()
        {
            List<string> violations = [];

            foreach (string filePath in GetTestSources())
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (MethodDeclarationSyntax method in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
                {
                    int caseCount = method.AttributeLists
                        .SelectMany(list => list.Attributes)
                        .Count(attribute => attribute.Name.ToString().EndsWith("TestCase", StringComparison.Ordinal));

                    if (caseCount == 1)
                    {
                        violations.Add($"{filePath}: {method.Identifier.Text} declares a single case; parameterise with at least two.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryTestSource_WhenInspectingAssertionsAndFrameworks_ThenOnlyNUnitConstraintModelIsUsed()
        {
            List<string> violations = [];

            foreach (string filePath in GetBehaviouralTestSources())
            {
                string source = File.ReadAllText(filePath);

                if (Regex.IsMatch(source, @"Assert\.(AreEqual|AreNotEqual|IsTrue|IsFalse|IsNull|IsNotNull|Greater|Less|That\([^)]*\bIs\.True\b)\s*\("))
                {
                    violations.Add($"{filePath}: legacy NUnit assertion form detected.");
                }

                if (Regex.IsMatch(source, @"\b(using Xunit|\[Fact\]|\[Theory\])"))
                {
                    violations.Add($"{filePath}: xunit usage requires explicit framework selection.");
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryTestSource_WhenInspectingPortability_ThenHardCodedAndHostSpecificPathsAreAbsent()
        {
            List<string> violations = [];

            foreach (string filePath in GetBehaviouralTestSources())
            {
                string[] lines = File.ReadAllLines(filePath);

                for (int index = 0; index < lines.Length; index += 1)
                {
                    string line = lines[index];

                    if (Regex.IsMatch(line, "\"[^\"]*/(home|Users)/") || line.Contains("C:\\\\", StringComparison.Ordinal))
                    {
                        violations.Add($"{filePath}:{index + 1}: hardcoded host path detected.");
                    }

                    if (line.Contains("Console.BufferWidth", StringComparison.Ordinal) ||
                        line.Contains("Console.BufferHeight", StringComparison.Ordinal))
                    {
                        violations.Add($"{filePath}:{index + 1}: console geometry requires a headless guard.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryTestFixture_WhenInspectingHelpers_ThenBuildHelpersArePrivateAndStatic()
        {
            List<string> violations = [];

            foreach (string filePath in GetTestSources())
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (MethodDeclarationSyntax method in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
                {
                    if (!method.Identifier.Text.StartsWith("Build", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    bool isPrivate = method.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PrivateKeyword));
                    bool isStatic = method.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword));

                    if (!isPrivate || !isStatic)
                    {
                        violations.Add($"{filePath}: {method.Identifier.Text} must be a private static helper.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryTestFixture_WhenInspectingDummyImplementations_ThenTheyAreNotNestedPrivateClasses()
        {
            List<string> violations = [];

            foreach (string filePath in GetTestSources())
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (ClassDeclarationSyntax declaration in tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
                {
                    bool isNested = declaration.Parent is TypeDeclarationSyntax;
                    bool isPrivate = declaration.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PrivateKeyword));

                    if (isNested && isPrivate)
                    {
                        violations.Add($"{filePath}: nested private type {declaration.Identifier.Text} must be a top-level internal helper.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenTheUnitTestProject_WhenInspectingDependencies_ThenIntegrationToolingIsAbsent()
        {
            string projectPath = Path.Combine(ArchitectureTestSources.Root, "PersonalLogManager.UnitTests", "PersonalLogManager.UnitTests.csproj");
            string project = File.ReadAllText(projectPath);

            Assert.That(project, Does.Contain("Moq"));
            Assert.That(project, Does.Not.Contain("Mvc.Testing"));
        }

        [Test]
        public void GivenTheIntegrationTestProject_WhenInspectingDependencies_ThenAspNetTestHostIsPresent()
        {
            string projectPath = Path.Combine(ArchitectureTestSources.Root, "PersonalLogManager.IntegrationTests", "PersonalLogManager.IntegrationTests.csproj");
            string project = File.ReadAllText(projectPath);

            Assert.That(project, Does.Contain("Microsoft.AspNetCore.Mvc.Testing"));
        }

        [Test]
        public void GivenTheProductionProject_WhenInspectingTestAffordances_ThenInternalsVisibleToAndTestPackagesAreAbsent()
        {
            string projectPath = Path.Combine(ArchitectureTestSources.Root, "PersonalLogManager", "PersonalLogManager.csproj");
            string project = File.ReadAllText(projectPath);

            Assert.That(project, Does.Not.Contain("InternalsVisibleTo"));
            Assert.That(project, Does.Not.Contain("NUnit"));
            Assert.That(project, Does.Not.Contain("Moq"));
        }

        private static bool HasAttribute(SyntaxList<AttributeListSyntax> attributeLists, string name)
            => attributeLists
                .SelectMany(list => list.Attributes)
                .Any(attribute => attribute.Name.ToString().EndsWith(name, StringComparison.Ordinal));

        private static IEnumerable<string> GetTestSources()
            => new[] { "PersonalLogManager.UnitTests", "PersonalLogManager.IntegrationTests", "PersonalLogManager.ArchitectureTests" }
                .SelectMany(project => ArchitectureTestSources.EnumerateFiles(
                    Path.Combine(ArchitectureTestSources.Root, project)));

        private static IEnumerable<string> GetBehaviouralTestSources()
            => new[] { "PersonalLogManager.UnitTests", "PersonalLogManager.IntegrationTests" }
                .SelectMany(project => ArchitectureTestSources.EnumerateFiles(
                    Path.Combine(ArchitectureTestSources.Root, project)));
    }
}