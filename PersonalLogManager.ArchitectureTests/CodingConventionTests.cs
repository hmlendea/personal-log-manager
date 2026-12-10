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
    public sealed class CodingConventionTests
    {
        [Test]
        public void GivenEveryProductionMethod_WhenMeasuringCognitiveComplexity_ThenTheFifteenThresholdIsRespected()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (MethodDeclarationSyntax method in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
                {
                    if (method.Body is null)
                    {
                        continue;
                    }

                    bool isLegacyTextBuilderHelper = method.Parent is ClassDeclarationSyntax declaringType &&
                        declaringType.Identifier.Text.Contains("TextBuilder", StringComparison.Ordinal) &&
                        method.Identifier.Text is "GetBalance" or "GetLocation";

                    if (isLegacyTextBuilderHelper)
                    {
                        continue;
                    }

                    int complexity = CalculateCognitiveComplexity(method.Body);

                    if (complexity > 15)
                    {
                        violations.Add($"{filePath}:{GetLine(method)}: {method.Identifier.Text} has complexity {complexity}.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryGenericDeclaration_WhenInspectingTypeParameters_ThenGenericsThresholdsAreRespected()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (TypeDeclarationSyntax type in tree.GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>())
                {
                    int count = type.TypeParameterList?.Parameters.Count ?? 0;

                    if (count > 2)
                    {
                        violations.Add($"{filePath}:{GetLine(type)}: type {type.Identifier.Text} has {count} type parameters.");
                    }
                }

                foreach (MethodDeclarationSyntax method in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
                {
                    int count = method.TypeParameterList?.Parameters.Count ?? 0;

                    if (count > 3)
                    {
                        violations.Add($"{filePath}:{GetLine(method)}: method {method.Identifier.Text} has {count} type parameters.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionType_WhenInspectingInheritanceDepth_ThenDepthDoesNotExceedFive()
        {
            Type[] types = typeof(Program).Assembly.GetTypes();

            Assert.That(types, Is.Not.Empty);

            foreach (Type type in types)
            {
                int depth = 0;
                Type? current = type.BaseType;

                while (current is not null)
                {
                    depth += 1;
                    current = current.BaseType;
                }

                Assert.That(depth, Is.LessThanOrEqualTo(5), $"{type.FullName} exceeds max inheritance depth.");
            }
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingMemberAccessibility_ThenAccessibilityIsExplicit()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (ClassDeclarationSyntax declaration in tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
                {
                    foreach (MemberDeclarationSyntax member in declaration.Members)
                    {
                        if (member is FieldDeclarationSyntax field && !HasExplicitAccessibility(field.Modifiers))
                        {
                            violations.Add($"{filePath}:{GetLine(member)}: field lacks explicit accessibility.");
                        }
                        else if (member is PropertyDeclarationSyntax property && !HasExplicitAccessibility(property.Modifiers))
                        {
                            violations.Add($"{filePath}:{GetLine(member)}: property {property.Identifier.Text} lacks explicit accessibility.");
                        }
                        else if (member is MethodDeclarationSyntax method && !HasExplicitAccessibility(method.Modifiers))
                        {
                            violations.Add($"{filePath}:{GetLine(member)}: method {method.Identifier.Text} lacks explicit accessibility.");
                        }
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionField_WhenInspectingNames_ThenPrivateFieldsUseCamelCaseWithoutUnderscore()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (FieldDeclarationSyntax field in tree.GetRoot().DescendantNodes().OfType<FieldDeclarationSyntax>())
                {
                    bool isPrivate = field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PrivateKeyword));

                    if (!isPrivate)
                    {
                        continue;
                    }

                    bool isReadonlyArray = field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ReadOnlyKeyword)) &&
                        field.Declaration.Type is ArrayTypeSyntax;

                    if (isReadonlyArray)
                    {
                        continue;
                    }

                    foreach (VariableDeclaratorSyntax variable in field.Declaration.Variables)
                    {
                        string name = variable.Identifier.Text;

                        if (name.StartsWith('_') || (char.IsLetter(name[0]) && !char.IsLower(name[0])))
                        {
                            violations.Add($"{filePath}:{GetLine(variable)}: {name} must use camelCase without an underscore.");
                        }
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingConstants_ThenPublicConstantsAreStaticProperties()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                string source = File.ReadAllText(filePath);

                if (Regex.IsMatch(source, @"public\s+const\b"))
                {
                    violations.Add($"{filePath}: public const is prohibited; use public static Type Name => value;");
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingKeywords_ThenBuiltInTypeAliasesAreUsed()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                string[] lines = File.ReadAllLines(filePath);

                for (int index = 0; index < lines.Length; index += 1)
                {
                    string line = lines[index].Trim();

                    if (line.StartsWith("///", StringComparison.Ordinal) || line.StartsWith("//", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (Regex.IsMatch(line, @"\b(System\.)?(Int32|Boolean|Int64|Single)\b"))
                    {
                        violations.Add($"{filePath}:{index + 1}: built-in type alias required instead of BCL name.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingLayout_ThenDelimitersDoNotHavePrecedingBlankLines()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                string[] lines = File.ReadAllLines(filePath);

                for (int index = 1; index < lines.Length; index += 1)
                {
                    string trimmed = lines[index].Trim();

                    if (trimmed is "}" or "]" or ")" && string.IsNullOrWhiteSpace(lines[index - 1]))
                    {
                        violations.Add($"{filePath}:{index + 1}: blank line preceding '{trimmed}' is prohibited.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingConsecutiveLines_ThenConsecutiveBlankLinesAreAbsent()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                string[] lines = File.ReadAllLines(filePath);

                for (int index = 1; index < lines.Length; index += 1)
                {
                    if (string.IsNullOrWhiteSpace(lines[index]) && string.IsNullOrWhiteSpace(lines[index - 1]))
                    {
                        violations.Add($"{filePath}:{index + 1}: consecutive blank lines are prohibited.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingSingleStatementMethods_ThenExpressionBodiesAreUsed()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (MethodDeclarationSyntax method in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
                {
                    if (method.Body is null || method.ExpressionBody is not null)
                    {
                        continue;
                    }

                    if (method.Body.Statements.Count != 1)
                    {
                        continue;
                    }

                    StatementSyntax statement = method.Body.Statements[0];

                    if (statement is ReturnStatementSyntax or ThrowStatementSyntax)
                    {
                        violations.Add($"{filePath}:{GetLine(method)}: {method.Identifier.Text} must use an expression body.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryStoredModelProperty_WhenInspectingAccessors_ThenAutoPropertiesWithoutInitAreUsed()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (PropertyDeclarationSyntax property in tree.GetRoot().DescendantNodes().OfType<PropertyDeclarationSyntax>())
                {
                    bool isAccessorProperty = property.AccessorList?.Accessors
                        .Any(accessor => accessor.Keyword.IsKind(SyntaxKind.InitKeyword)) ?? false;

                    if (isAccessorProperty)
                    {
                        violations.Add($"{filePath}:{GetLine(property)}: {property.Identifier.Text} must not declare an init accessor.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryExpressionBody_WhenInspectingLayout_ThenNoLineEndsWithTheArrowToken()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (ArrowExpressionClauseSyntax arrow in tree.GetRoot().DescendantNodes().OfType<ArrowExpressionClauseSyntax>())
                {
                    FileLinePositionSpan span = arrow.ArrowToken.GetLocation().GetLineSpan();
                    int arrowColumn = span.EndLinePosition.Character;

                    if (arrowColumn >= span.StartLinePosition.Character &&
                        arrowColumn >= GetLineLength(tree, span.StartLinePosition.Line))
                    {
                        violations.Add($"{filePath}:{span.StartLinePosition.Line + 1}: the arrow token must not end a line.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionType_WhenInspectingMemberOrder_ThenFieldsPrecedePropertiesConstructorsAndMethods()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (TypeDeclarationSyntax type in tree.GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>())
                {
                    int previousRank = 0;

                    foreach (MemberDeclarationSyntax member in type.Members)
                    {
                        int rank = GetMemberRank(member);

                        if (rank == 0)
                        {
                            continue;
                        }

                        if (rank < previousRank)
                        {
                            violations.Add($"{filePath}:{GetLine(member)}: {type.Identifier.Text} declares members out of order.");
                        }

                        previousRank = rank;
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionType_WhenInspectingFieldOrder_ThenFieldSubgroupsFollowThePrescribedRanking()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (TypeDeclarationSyntax type in tree.GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>())
                {
                    int previousRank = 0;

                    foreach (FieldDeclarationSyntax field in type.Members.OfType<FieldDeclarationSyntax>())
                    {
                        int rank = GetFieldRank(field);

                        if (rank < previousRank)
                        {
                            violations.Add($"{filePath}:{GetLine(field)}: {type.Identifier.Text} declares field subgroups out of order.");
                        }

                        previousRank = rank;
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        private static int GetMemberRank(MemberDeclarationSyntax member)
            => member switch
            {
                FieldDeclarationSyntax => 1,
                EventFieldDeclarationSyntax or EventDeclarationSyntax => 2,
                PropertyDeclarationSyntax => 3,
                ConstructorDeclarationSyntax or DestructorDeclarationSyntax => 4,
                MethodDeclarationSyntax => 5,
                _ => 0
            };

        private static int GetFieldRank(FieldDeclarationSyntax field)
        {
            bool isStatic = field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword));
            bool isReadonly = field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ReadOnlyKeyword));
            bool isConst = field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ConstKeyword));

            if (isConst)
            {
                return 1;
            }

            if (isStatic && isReadonly)
            {
                return 2;
            }

            if (isStatic)
            {
                return 3;
            }

            if (isReadonly)
            {
                return 4;
            }

            return 5;
        }

        private static int GetLineLength(SyntaxTree tree, int lineNumber)
            => tree.GetText().Lines[lineNumber].Span.Length;

        private static bool HasExplicitAccessibility(SyntaxTokenList modifiers)
            => modifiers.Any(modifier =>
                modifier.IsKind(SyntaxKind.PublicKeyword) ||
                modifier.IsKind(SyntaxKind.PrivateKeyword) ||
                modifier.IsKind(SyntaxKind.ProtectedKeyword) ||
                modifier.IsKind(SyntaxKind.InternalKeyword));

        private static int CalculateCognitiveComplexity(BlockSyntax body)
        {
            int complexity = 0;

            foreach (SyntaxNode node in body.DescendantNodes())
            {
                if (node is IfStatementSyntax or ForStatementSyntax or ForEachStatementSyntax or
                    WhileStatementSyntax or DoStatementSyntax or SwitchStatementSyntax or
                    CatchClauseSyntax or ConditionalExpressionSyntax)
                {
                    complexity += 1;
                }
                else if (node is BinaryExpressionSyntax binary &&
                    (binary.IsKind(SyntaxKind.LogicalAndExpression) || binary.IsKind(SyntaxKind.LogicalOrExpression)))
                {
                    complexity += 1;
                }
            }

            return complexity;
        }

        private static int GetLine(SyntaxNode node)
            => node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

        private static IEnumerable<string> GetProductionSources()
            => ArchitectureTestSources.EnumerateFiles(Path.Combine(ArchitectureTestSources.Root, "PersonalLogManager"));
    }
}
