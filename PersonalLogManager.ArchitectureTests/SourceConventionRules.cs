using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace PersonalLogManager.ArchitectureTests
{
    internal static class SourceConventionRules
    {
        internal static IEnumerable<string> Check(SyntaxTree tree, SemanticModel model)
        {
            SyntaxNode root = tree.GetRoot();

            foreach (ParameterSyntax parameter in root.DescendantNodes().OfType<ParameterSyntax>())
            {
                if (parameter.Default is null || IsMcpServerToolParameter(parameter, model))
                {
                    continue;
                }

                yield return Describe(parameter, "Use overloads instead of optional parameters.");
            }
        }

        internal static string Describe(SyntaxNode node, string reason)
        {
            int line = node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

            return $"{node.SyntaxTree.FilePath}:{line}: {reason}";
        }

        private static bool IsMcpServerToolParameter(ParameterSyntax parameter, SemanticModel model)
        {
            if (parameter.Parent?.Parent is not MethodDeclarationSyntax method)
            {
                return false;
            }

            return method
                .AttributeLists
                .SelectMany(list => list.Attributes)
                .Any(attribute => IsMcpServerToolAttribute(attribute, model));
        }

        private static bool IsMcpServerToolAttribute(AttributeSyntax attribute, SemanticModel model)
        {
            ISymbol? symbol = model.GetSymbolInfo(attribute).Symbol;

            if (symbol is not IMethodSymbol constructor)
            {
                return false;
            }

            return string.Equals(
                constructor.ContainingType.ToDisplayString(),
                "ModelContextProtocol.Server.McpServerToolAttribute",
                StringComparison.Ordinal);
        }
    }
}