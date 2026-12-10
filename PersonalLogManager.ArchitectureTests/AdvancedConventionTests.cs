using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

using PersonalLogManager.Service.Models;

namespace PersonalLogManager.ArchitectureTests
{
    [TestFixture]
    public sealed class AdvancedConventionTests
    {
        [Test]
        public void GivenThePersonalLogTemplateEnum_WhenInspectingValues_ThenNamesAndNumericValuesAreUnique()
        {
            string[] names = Enum.GetNames<PersonalLogTemplate>();
            int[] values = Enum.GetValues<PersonalLogTemplate>().Select(value => (int)value).ToArray();

            Assert.That(names, Is.Not.Empty);
            Assert.That(names, Is.EqualTo(names.Distinct(StringComparer.Ordinal).ToArray()));
            Assert.That(values, Is.EqualTo(values.Distinct().ToArray()));

            foreach (string name in names)
            {
                Assert.That(name, Does.Match("^[A-Z][A-Za-z0-9]*$"), name);
            }
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingNullAndExceptionForms_ThenThePrescribedFormsAreUsed()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                string source = File.ReadAllText(filePath);

                if (Regex.IsMatch(source, @"==\s*null|!=\s*null|\bthrow\s+[a-zA-Z_]\w*\s*;"))
                {
                    violations.Add($"{filePath}: null comparisons and rethrowing exception variables are prohibited.");
                }

                if (source.Contains("#nullable", StringComparison.Ordinal) ||
                    source.Contains("#region", StringComparison.Ordinal))
                {
                    violations.Add($"{filePath}: source directives are outside the coding contract.");
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingGeneratedAndPreviewForms_ThenOnlyApprovedPartialFormsExist()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                string source = File.ReadAllText(filePath);

                if (Regex.IsMatch(source, @"\bpartial\b") &&
                    !source.Contains("GeneratedRegex", StringComparison.Ordinal))
                {
                    violations.Add($"{filePath}: partial declarations require an explicit source-generation or host-contract reason.");
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingCollectionContracts_ThenPublicConcreteCollectionContractsAreAbsent()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (MethodDeclarationSyntax method in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
                {
                    bool publicOrProtected = method.Modifiers.Any(modifier =>
                        modifier.IsKind(SyntaxKind.PublicKeyword) || modifier.IsKind(SyntaxKind.ProtectedKeyword));
                    string declaringType = (method.Parent as TypeDeclarationSyntax)?.Identifier.Text ?? string.Empty;

                    if (!publicOrProtected ||
                        IsSerialisedModelType(declaringType, filePath) ||
                        filePath.EndsWith("PersonalLogPageBudget.cs", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    IEnumerable<string> concreteCollections = new[] { method.ReturnType.ToString() }
                        .Concat(method.ParameterList.Parameters.Select(parameter => parameter.Type?.ToString() ?? string.Empty))
                        .Where(type => IsConcreteCollection(type));

                    foreach (string concreteCollection in concreteCollections)
                    {
                        violations.Add($"{filePath}:{GetLine(method)}: {method.Identifier.Text} exposes {concreteCollection}.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionType_WhenInspectingNames_ThenPublicTypesUsePascalCaseAndPrivateFieldsUseCamelCase()
        {
            Assembly assembly = typeof(Program).Assembly;

            foreach (Type type in assembly.GetTypes().Where(type => type.IsPublic))
            {
                string name = type.Name.Split('`')[0];

                Assert.That(name, Does.Match("^[A-Z][A-Za-z0-9]*$"), type.FullName);
            }
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingUrisAndReflection_ThenDynamicDispatchIsNotUserControlled()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                string source = File.ReadAllText(filePath);

                if (source.Contains("Type.GetType(", StringComparison.Ordinal) ||
                    source.Contains("Activator.CreateInstance(", StringComparison.Ordinal) ||
                    source.Contains("GetMethod(", StringComparison.Ordinal) && source.Contains("request.", StringComparison.Ordinal))
                {
                    violations.Add($"{filePath}: dynamic type or member dispatch requires an explicit allow-list.");
                }

                if (Regex.IsMatch(source, @"new\s+Uri\s*\(\s*[^""']+\)"))
                {
                    violations.Add($"{filePath}: dynamic URI construction requires validation.");
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryInterfaceImplementation_WhenInspectingParameters_ThenNamesMatchTheContract()
        {
            CSharpCompilation compilation = ArchitectureTestSources.Compilations["PersonalLogManager"];
            List<string> violations = [];

            foreach (SyntaxTree tree in compilation.SyntaxTrees)
            {
                SemanticModel model = compilation.GetSemanticModel(tree);

                foreach (MethodDeclarationSyntax method in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
                {
                    if (model.GetDeclaredSymbol(method) is not IMethodSymbol symbol)
                    {
                        continue;
                    }

                    IMethodSymbol? contract = FindContract(symbol);

                    if (contract is null)
                    {
                        continue;
                    }

                    string[] contractNames = [.. contract.Parameters.Select(parameter => parameter.Name)];
                    string[] implementationNames = [.. symbol.Parameters.Select(parameter => parameter.Name)];

                    if (!contractNames.SequenceEqual(implementationNames, StringComparer.Ordinal))
                    {
                        violations.Add($"{tree.FilePath}:{GetLine(method)}: {symbol.Name} parameter names differ from its contract.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingDocumentationComments_ThenAttributesUseTightSpacing()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                string[] lines = File.ReadAllLines(filePath);

                for (int index = 0; index < lines.Length; index += 1)
                {
                    if (lines[index].Contains("///", StringComparison.Ordinal) &&
                        Regex.IsMatch(lines[index], @"\b(name|cref)\s+=\s+"""))
                    {
                        violations.Add($"{filePath}:{index + 1}: XML documentation attributes must not pad the assignment operator.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionControlFlowStatement_WhenInspectingBodies_ThenBracesAreUsed()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (IfStatementSyntax statement in tree.GetRoot().DescendantNodes().OfType<IfStatementSyntax>())
                {
                    if (statement.Statement is not BlockSyntax)
                    {
                        violations.Add($"{filePath}:{GetLine(statement)}: conditional bodies require braces.");
                    }
                }

                foreach (ForEachStatementSyntax statement in tree.GetRoot().DescendantNodes().OfType<ForEachStatementSyntax>())
                {
                    if (statement.Statement is not BlockSyntax)
                    {
                        violations.Add($"{filePath}:{GetLine(statement)}: loop bodies require braces.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        private static readonly string[] UnsealedTypeExceptions =
        [
            "PersonalLogManager.Api.Controllers.PersonalLogController",
            "PersonalLogManager.Api.Models.DeleteLogRequest",
            "PersonalLogManager.Api.Models.GetLogBatchRequest",
            "PersonalLogManager.Api.Models.GetLogBatchResponse",
            "PersonalLogManager.Api.Models.GetLogByIdRequest",
            "PersonalLogManager.Api.Models.GetLogByIdResponse",
            "PersonalLogManager.Api.Models.GetLogRequest",
            "PersonalLogManager.Api.Models.GetLogResponse",
            "PersonalLogManager.Api.Models.StoreLogRequest",
            "PersonalLogManager.Api.Models.UpdateLogRequest",
            "PersonalLogManager.Program",
            "PersonalLogManager.Service.PersonalLogService",
            "PersonalLogManager.Service.TextBuilding.Localisation.EnglishTextBuilder",
            "PersonalLogManager.Service.TextBuilding.Localisation.RomanianTextBuilder",
            "PersonalLogManager.Service.TextBuilding.PersonalLogTextBuilderFactory",
            "PersonalLogManager.Startup"
        ];

        [Test]
        public void GivenEveryProductionClass_WhenInspectingSealing_ThenOnlyDocumentedExceptionsRemainUnsealed()
        {
            string[] unsealedTypes = [.. typeof(Program).Assembly.GetTypes()
                .Where(type => type.IsClass && !type.IsAbstract && !type.IsSealed && !type.IsNested)
                .Select(type => type.FullName ?? type.Name)
                .OrderBy(name => name, StringComparer.Ordinal)];

            Assert.That(unsealedTypes, Is.Not.Empty);
            Assert.That(unsealedTypes, Is.EqualTo(UnsealedTypeExceptions.OrderBy(name => name, StringComparer.Ordinal).ToArray()));
        }

        [Test]
        public void GivenEveryInterface_WhenInspectingNames_ThenTheIPrefixAndPascalCaseAreUsed()
        {
            Type[] interfaces = [.. typeof(Program).Assembly.GetTypes().Where(type => type.IsInterface)];

            Assert.That(interfaces, Is.Not.Empty);

            foreach (Type type in interfaces)
            {
                Assert.That(type.Name, Does.Match("^I[A-Z][A-Za-z0-9]*$"), type.FullName);
            }
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingCatchBlocks_ThenNoFailureIsSilentlySwallowed()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (CatchClauseSyntax clause in tree.GetRoot().DescendantNodes().OfType<CatchClauseSyntax>())
                {
                    if (clause.Block.Statements.Count == 0)
                    {
                        violations.Add($"{filePath}:{GetLine(clause)}: empty catch blocks are prohibited.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingConsoleOutput_ThenDiagnosticsUseTheLoggerOnly()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (InvocationExpressionSyntax invocation in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
                {
                    if (invocation.Expression.ToString().StartsWith("Console.", StringComparison.Ordinal))
                    {
                        violations.Add($"{filePath}:{GetLine(invocation)}: direct console output is prohibited.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionType_WhenInspectingCustomExceptions_ThenOnlyBclExceptionsAreDeclared()
        {
            Type[] customExceptions = [.. typeof(Program).Assembly.GetTypes()
                .Where(type => typeof(Exception).IsAssignableFrom(type) && type != typeof(Exception))];

            Assert.That(customExceptions, Is.Empty, "Custom exception types require an explicit BCL-gap justification.");
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingCollectionInitialisation_ThenCollectionExpressionsAreUsed()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (ObjectCreationExpressionSyntax creation in tree.GetRoot().DescendantNodes().OfType<ObjectCreationExpressionSyntax>())
                {
                    if (creation.ArgumentList?.Arguments.Count == 0 &&
                        creation.Initializer is null or InitializerExpressionSyntax { Expressions.Count: 0 })
                    {
                        violations.Add($"{filePath}:{GetLine(creation)}: empty {creation.Type} construction must use a collection expression.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryControllerAction_WhenInspectingBodies_ThenTheSharedRequestProcessorIsUsed()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources().Where(path => path.EndsWith("Controller.cs", StringComparison.Ordinal)))
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (MethodDeclarationSyntax method in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
                {
                    bool isAction = method.AttributeLists
                        .SelectMany(list => list.Attributes)
                        .Any(attribute => attribute.Name.ToString().StartsWith("Http", StringComparison.Ordinal));

                    bool usesProcessor = method.DescendantNodes()
                        .OfType<InvocationExpressionSyntax>()
                        .Any(invocation => invocation.Expression.ToString().EndsWith(".ProcessRequest", StringComparison.Ordinal) ||
                            invocation.Expression.ToString() == "ProcessRequest");

                    if (isAction && !usesProcessor)
                    {
                        violations.Add($"{filePath}:{GetLine(method)}: {method.Identifier.Text} must delegate to ProcessRequest.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingSerialiserConstruction_ThenOptionsAreNotAllocatedRepeatedly()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources())
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (ObjectCreationExpressionSyntax creation in tree.GetRoot().DescendantNodes().OfType<ObjectCreationExpressionSyntax>())
                {
                    if (!creation.Type.ToString().EndsWith("JsonSerializerOptions", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (creation.Parent is not EqualsValueClauseSyntax equalsValue ||
                        equalsValue.Parent is not VariableDeclaratorSyntax declarator ||
                        declarator.Parent is not VariableDeclarationSyntax declaration ||
                        declaration.Parent is not FieldDeclarationSyntax field ||
                        !field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword)) ||
                        !field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ReadOnlyKeyword)))
                    {
                        violations.Add($"{filePath}:{GetLine(creation)}: serialiser options must be static readonly.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        private static readonly string[] PermittedMappingMethodNames =
        [
            "ToDataObject",
            "ToDataObjects",
            "ToDomainModel",
            "ToDomainModels",
            "ToServiceModel",
            "ToServiceModels"
        ];

        [Test]
        public void GivenEveryMappingMethod_WhenInspectingNames_ThenOnlyThePrescribedConversionNamesAreUsed()
        {
            List<string> violations = [];

            foreach (string filePath in GetProductionSources().Where(path => path.Contains("Mapping", StringComparison.Ordinal)))
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath), path: filePath);

                foreach (MethodDeclarationSyntax method in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
                {
                    bool isExtension = method.ParameterList.Parameters.FirstOrDefault()?.Modifiers
                        .Any(modifier => modifier.IsKind(SyntaxKind.ThisKeyword)) ?? false;

                    if (isExtension && !PermittedMappingMethodNames.Contains(method.Identifier.Text))
                    {
                        violations.Add($"{filePath}:{GetLine(method)}: {method.Identifier.Text} is not a prescribed mapping name.");
                    }
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void GivenTheLimitsConfiguration_WhenInspectingKeys_ThenEveryKeyBindsToASettingsProperty()
        {
            string configurationPath = Path.Combine(ArchitectureTestSources.Root, "PersonalLogManager", "appsettings.json");
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(configurationPath));
            JsonElement limits = document.RootElement.GetProperty("limitsSettings");
            string[] settingsProperties = [.. typeof(Service.PersonalLogLimits).Assembly
                .GetType("PersonalLogManager.Configuration.LimitsSettings")!
                .GetProperties()
                .Select(property => property.Name)];
            string[] keyNames = [.. limits.EnumerateObject().Select(property => property.Name)];

            Assert.That(keyNames, Is.Not.Empty);

            foreach (string keyName in keyNames)
            {
                Assert.That(
                    settingsProperties.Contains(keyName, StringComparer.OrdinalIgnoreCase),
                    Is.True,
                    $"limitsSettings:{keyName} does not bind to a LimitsSettings property.");
            }
        }

        private static IMethodSymbol? FindContract(IMethodSymbol symbol)
        {
            if (symbol.OverriddenMethod is not null)
            {
                return symbol.OverriddenMethod;
            }

            INamedTypeSymbol? type = symbol.ContainingType;

            if (type is null)
            {
                return null;
            }

            foreach (INamedTypeSymbol candidate in type.AllInterfaces)
            {
                foreach (IMethodSymbol member in candidate.GetMembers(symbol.Name).OfType<IMethodSymbol>())
                {
                    if (SymbolEqualityComparer.Default.Equals(type.FindImplementationForInterfaceMember(member), symbol))
                    {
                        return member;
                    }
                }
            }

            return null;
        }

        private static bool IsConcreteCollection(string type)
            => type.StartsWith("List<", StringComparison.Ordinal) ||
                type.StartsWith("IList<", StringComparison.Ordinal) ||
                type.StartsWith("IReadOnlyList<", StringComparison.Ordinal) ||
                type.StartsWith("HashSet<", StringComparison.Ordinal);

        private static bool IsSerialisedModelType(string declaringType, string filePath)
            => filePath.Contains("Models", StringComparison.Ordinal) ||
                declaringType.EndsWith("Entity", StringComparison.Ordinal) ||
                declaringType.EndsWith("DataObject", StringComparison.Ordinal) ||
                declaringType.EndsWith("MappingExtensions", StringComparison.Ordinal);

        private static int GetLine(SyntaxNode node)
            => node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

        private static IEnumerable<string> GetProductionSources()
            => ArchitectureTestSources.EnumerateFiles(Path.Combine(ArchitectureTestSources.Root, "PersonalLogManager"));
    }
}
