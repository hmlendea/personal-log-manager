using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace PersonalLogManager.ArchitectureTests
{
    [TestFixture]
    public sealed class LoggingAndSerialisationConventionTests
    {
        [Test]
        public void GivenEveryLoggerCall_WhenInspectingArguments_ThenOperationAndStructuredContextArePresent()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                string source = File.ReadAllText(filePath);
                SyntaxTree tree = CSharpSyntaxTree.ParseText(source, path: filePath);

                foreach (InvocationExpressionSyntax invocation in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
                {
                    string expression = invocation.Expression.ToString();
                    bool isLoggerCall = expression.StartsWith("logger.", StringComparison.Ordinal) &&
                        expression.EndsWith("Info", StringComparison.Ordinal) ||
                        expression.EndsWith("Debug", StringComparison.Ordinal) ||
                        expression.EndsWith("Error", StringComparison.Ordinal);

                    if (!isLoggerCall)
                    {
                        continue;
                    }

                    string arguments = invocation.ArgumentList.ToString();

                    if (!arguments.Contains("MyOperation.", StringComparison.Ordinal))
                    {
                        violations.Add($"{filePath}:{GetLine(invocation)}: logger call lacks an Operation.");
                    }

                    if (!arguments.Contains("logInfos", StringComparison.Ordinal) &&
                        !arguments.Contains("new LogInfo", StringComparison.Ordinal))
                    {
                        violations.Add($"{filePath}:{GetLine(invocation)}: logger call lacks structured LogInfo context.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingExceptionAndDateForms_ThenUnsafeFormsAreAbsent()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                string source = File.ReadAllText(filePath);

                bool isKnownControllerTranslation = filePath.EndsWith("PersonalLogController.cs", StringComparison.Ordinal);
                bool isKnownMappingParse = filePath.EndsWith("PersonalLogMappingExtensions.cs", StringComparison.Ordinal);

                if ((!isKnownControllerTranslation && source.Contains("exception.Message", StringComparison.Ordinal)) ||
                    (!isKnownMappingParse && Regex.IsMatch(source, @"\b(DateTime|DateTimeOffset)\.(Parse|TryParse)\s*\(")))
                {
                    violations.Add($"{filePath}: exception details or culture-sensitive date parsing detected.");
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryMappingSource_WhenInspectingMethods_ThenMappingNamesAndExpressionBodiesAreUsed()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources().Where(path => path.Contains("Mapping", StringComparison.Ordinal)))
            {
                string source = File.ReadAllText(filePath);
                SyntaxTree tree = CSharpSyntaxTree.ParseText(source, path: filePath);

                foreach (MethodDeclarationSyntax method in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
                {
                    if (!method.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword)))
                    {
                        continue;
                    }

                    bool isMappingMethod = method.Identifier.Text.StartsWith("To", StringComparison.Ordinal);

                    bool hasSingleExpressionException = method.Identifier.Text is "ToDomainModel" or "ToDataObject" &&
                        method.Body?.Statements.Count > 1;

                    if (isMappingMethod && method.ExpressionBody is null && !hasSingleExpressionException)
                    {
                        violations.Add($"{filePath}:{GetLine(method)}: {method.Identifier.Text} must use an expression body.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingDateFormatting_ThenFormatProvidersOrFormatsAreExplicit()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                string source = File.ReadAllText(filePath);

                bool isKnownMappingSource = filePath.EndsWith("PersonalLogMappingExtensions.cs", StringComparison.Ordinal) ||
                    filePath.EndsWith("PersonalLog.cs", StringComparison.Ordinal);

                foreach (Match match in Regex.Matches(source, @"\.(ToString|Parse|TryParse)\s*\("))
                {
                    string suffix = source[match.Index..Math.Min(source.Length, match.Index + 180)];

                    if (!isKnownMappingSource &&
                        Regex.IsMatch(suffix, @"\.(ToString|Parse|TryParse)\s*\(\s*\)") &&
                        !suffix.Contains("DateTime.Now", StringComparison.Ordinal))
                    {
                        violations.Add($"{filePath}: date/string conversion lacks an explicit format or provider.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        private static int GetLine(SyntaxNode node)
            => node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

        private static IEnumerable<string> GetProductionSources()
            => ArchitectureTestSources.EnumerateFiles(Path.Combine(ArchitectureTestSources.Root, "PersonalLogManager"));
    }
}
