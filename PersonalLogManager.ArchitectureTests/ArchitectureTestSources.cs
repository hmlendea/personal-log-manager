using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using NUnit.Framework;

namespace PersonalLogManager.ArchitectureTests
{
    internal static class ArchitectureTestSources
    {
        internal static readonly string[] ProjectNames =
        [
            "PersonalLogManager",
            "PersonalLogManager.ArchitectureTests",
            "PersonalLogManager.IntegrationTests",
            "PersonalLogManager.UnitTests"
        ];

        internal static readonly string Root = FindRepositoryRoot();

        internal static readonly IReadOnlyDictionary<string, CSharpCompilation> Compilations =
            BuildCompilations().ToDictionary(pair => pair.Key, pair => pair.Value);

        internal static IEnumerable<string> EnumerateFiles(string directory)
        {
            foreach (string filePath in Directory.EnumerateFiles(directory, "*.cs"))
            {
                if (!IsGenerated(filePath))
                {
                    yield return filePath;
                }
            }

            foreach (string childDirectory in Directory.EnumerateDirectories(directory))
            {
                string name = Path.GetFileName(childDirectory);

                if (IsBuildOutput(name))
                {
                    continue;
                }

                foreach (string filePath in EnumerateFiles(childDirectory))
                {
                    yield return filePath;
                }
            }
        }

        private static string FindRepositoryRoot()
        {
            DirectoryInfo? directory = new(TestContext.CurrentContext.TestDirectory);

            while (directory is not null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "PersonalLogManager.slnx")))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            throw new DirectoryNotFoundException(
                "Architecture tests require a checkout containing PersonalLogManager.slnx.");
        }

        private static IEnumerable<KeyValuePair<string, CSharpCompilation>> BuildCompilations()
        {
            Dictionary<string, CSharpCompilation> compilations = [];
            MetadataReference[] references = GetMetadataReferences().ToArray();

            foreach (string projectName in ProjectNames)
            {
                string projectDirectory = Path.Combine(Root, projectName);

                Assert.That(
                    File.Exists(Path.Combine(projectDirectory, $"{projectName}.csproj")),
                    Is.True,
                    $"Required source project {projectName} is unavailable.");

                SyntaxTree[] trees = [.. EnumerateFiles(projectDirectory)
                    .OrderBy(filePath => filePath, StringComparer.Ordinal)
                    .Select(filePath => CSharpSyntaxTree.ParseText(
                        File.ReadAllText(filePath),
                        new CSharpParseOptions(LanguageVersion.Preview),
                        filePath))];

                Assert.That(trees, Is.Not.Empty, $"{projectName} has no eligible handwritten sources.");

                compilations.Add(
                    projectName,
                    CSharpCompilation.Create(
                        projectName,
                        trees,
                        references,
                        new CSharpCompilationOptions(
                            OutputKind.DynamicallyLinkedLibrary,
                            nullableContextOptions: NullableContextOptions.Enable)));
            }

            return compilations;
        }

        private static IEnumerable<MetadataReference> GetMetadataReferences()
        {
            IEnumerable<string> assemblyPaths = GetRuntimeAssemblyPaths()
                .Concat(ProjectNames.SelectMany(GetProjectAssemblyPaths))
                .Where(File.Exists)
                .GroupBy(assemblyPath => Path.GetFileName(assemblyPath), StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First());

            return assemblyPaths.Select(assemblyPath => MetadataReference.CreateFromFile(assemblyPath));
        }

        private static IEnumerable<string> GetRuntimeAssemblyPaths()
        {
            if (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") is string paths)
            {
                return paths.Split(Path.PathSeparator);
            }

            return [];
        }

        private static IEnumerable<string> GetProjectAssemblyPaths(string projectName)
            => Directory.EnumerateFiles(
                Path.Combine(Root, projectName, "bin"),
                "*.dll",
                SearchOption.AllDirectories);

        private static bool IsBuildOutput(string directoryName)
            => string.Equals(directoryName, "bin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(directoryName, "obj", StringComparison.OrdinalIgnoreCase);

        private static bool IsGenerated(string filePath)
        {
            string[] generatedSuffixes = [".designer.cs", ".g.cs", ".g.i.cs", ".generated.cs"];

            return generatedSuffixes.Any(suffix =>
                filePath.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
        }
    }
}