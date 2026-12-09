using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using NUnit.Framework;

namespace PersonalLogManager.ArchitectureTests
{
    [TestFixture]
    public sealed class SourceConventionRulesTests
    {
        [Test]
        public void GivenAnMcpServerToolMethodWithAnOptionalParameter_WhenCheckingConventions_ThenNoViolationIsReported()
        {
            string source = "using ModelContextProtocol.Server; namespace PersonalLogManager { " +
                "public sealed class PersonalLogTools { [McpServerTool] " +
                "public string Get(string id, string note = null) => id + note; } }";
            string[] violations = GetOptionalParameterViolations(source, "PersonalLogTools.cs");

            Assert.That(violations, Is.Empty);
        }

        [Test]
        public void GivenARegularMethodWithAnOptionalParameter_WhenCheckingConventions_ThenTheViolationIsStillReported()
        {
            string source = "namespace PersonalLogManager { public sealed class PersonalLogTools { " +
                "public string Get(string id, string note = null) => id + note; } }";
            string[] violations = GetOptionalParameterViolations(source, "PersonalLogTools.cs");

            Assert.That(violations, Has.Length.EqualTo(1));
        }

        [Test]
        public void GivenAMethodWithAnotherAttributeAndAnOptionalParameter_WhenCheckingConventions_ThenTheViolationIsReported()
        {
            string source = "namespace PersonalLogManager { public sealed class PersonalLogTools { " +
                "[System.Obsolete] public string Get(string id, string note = null) => id + note; } }";
            string[] violations = GetOptionalParameterViolations(source, "PersonalLogTools.cs");

            Assert.That(violations, Has.Length.EqualTo(1));
        }

        [Test]
        public void GivenEveryProductionSourceFile_WhenCheckingOptionalParameters_ThenNoUnexpectedViolationIsReported()
        {
            string[] violations = [.. FilterOptionalParameterViolations(
                GetViolations(ArchitectureTestSources.Compilations["PersonalLogManager"]))];

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        private static IEnumerable<string> GetViolations(CSharpCompilation compilation)
            => compilation.SyntaxTrees.SelectMany(tree =>
                SourceConventionRules.Check(tree, compilation.GetSemanticModel(tree)));

        private static IEnumerable<string> FilterOptionalParameterViolations(IEnumerable<string> violations)
            => violations.Where(violation =>
                violation.Contains("optional parameters", StringComparison.Ordinal));

        private static string[] GetOptionalParameterViolations(string source, string relativePath)
            => [.. FilterOptionalParameterViolations(CheckSource(source, relativePath))];

        private static IEnumerable<string> CheckSource(string source, string relativePath)
        {
            string path = Path.Combine(ArchitectureTestSources.Root, "PersonalLogManager", relativePath);
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source, path: path);
            CSharpCompilation compilation = ArchitectureTestSources.Compilations["PersonalLogManager"]
                .RemoveAllSyntaxTrees()
                .AddSyntaxTrees(tree);

            Assert.That(
                compilation.GetDiagnostics().Where(diagnostic =>
                    diagnostic.Severity == DiagnosticSeverity.Error &&
                    !string.Equals(diagnostic.Id, "CS0103", StringComparison.Ordinal)),
                Is.Empty);

            return SourceConventionRules.Check(tree, compilation.GetSemanticModel(tree));
        }
    }
}