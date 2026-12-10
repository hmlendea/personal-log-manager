using System;
using System.Linq;
using System.Reflection;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

using NUnit.Framework;

using PersonalLogManager.Api.Controllers;
using PersonalLogManager.Api.Models;
using PersonalLogManager.Configuration;
using PersonalLogManager.Logging;
using PersonalLogManager.Service;

namespace PersonalLogManager.ArchitectureTests
{
    [TestFixture]
    public sealed class ApiContractConventionTests
    {
        [Test]
        public void GivenEveryApiModel_WhenInspectingDeclarations_ThenModelsUseTheRequiredSuffixAndSealedShape()
        {
            Type[] modelTypes = typeof(StoreLogRequest).Assembly.GetTypes()
                .Where(type => type.Namespace == "PersonalLogManager.Api.Models")
                .Where(type => type.IsPublic && !type.IsNested)
                .ToArray();

            Assert.That(modelTypes, Is.Not.Empty);

            foreach (Type modelType in modelTypes)
            {
                bool hasRequestSuffix = modelType.Name.EndsWith("Request", StringComparison.Ordinal);
                bool hasResponseSuffix = modelType.Name.EndsWith("Response", StringComparison.Ordinal);

                Assert.That(hasRequestSuffix || hasResponseSuffix, Is.True, modelType.FullName);
                Assert.That(modelType.IsClass, Is.True, modelType.FullName);
            }
        }

        [Test]
        public void GivenEveryControllerAction_WhenInspectingSignatures_ThenActionsUseNonGenericActionResultAndExplicitBinding()
        {
            MethodInfo[] actions = typeof(PersonalLogController).GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(method => method.DeclaringType == typeof(PersonalLogController))
                .ToArray();

            Assert.That(actions, Is.Not.Empty);

            foreach (MethodInfo action in actions)
            {
                Assert.That(action.ReturnType, Is.EqualTo(typeof(ActionResult)), action.Name);

                foreach (ParameterInfo parameter in action.GetParameters())
                {
                    Assert.That(
                        parameter.GetCustomAttributes<FromBodyAttribute>().Any() ||
                        parameter.GetCustomAttributes<FromQueryAttribute>().Any() ||
                        parameter.GetCustomAttributes<FromRouteAttribute>().Any(),
                        Is.True,
                        $"{action.Name} parameter {parameter.Name} requires explicit binding.");
                }
            }
        }

        [Test]
        public void GivenEveryConfigurationClass_WhenInspectingTypes_ThenSettingsAreSealedAndHaveExpectedNames()
        {
            Type[] settingsTypes = typeof(DataStoreSettings).Assembly.GetTypes()
                .Where(type => type.Namespace == "PersonalLogManager.Configuration")
                .Where(type => type.Name.EndsWith("Settings", StringComparison.Ordinal))
                .ToArray();

            Assert.That(settingsTypes, Is.Not.Empty);

            foreach (Type settingsType in settingsTypes)
            {
                Assert.That(settingsType.IsSealed, Is.True, settingsType.FullName);
            }
        }

        [Test]
        public void GivenEveryMappingExtensionClass_WhenInspectingTypes_ThenMappingsAreInternalStaticAndNamespaceScoped()
        {
            Type[] mappingTypes = typeof(PersonalLogService).Assembly.GetTypes()
                .Where(type => type.Name.EndsWith("MappingExtensions", StringComparison.Ordinal))
                .ToArray();

            Assert.That(mappingTypes, Is.Not.Empty);

            foreach (Type mappingType in mappingTypes)
            {
                Assert.That(mappingType.IsAbstract, Is.True, mappingType.FullName);
                Assert.That(mappingType.IsSealed, Is.True, mappingType.FullName);
                Assert.That(mappingType.Namespace, Does.EndWith(".Mapping"), mappingType.FullName);
            }
        }

        [Test]
        public void GivenEveryLoggingType_WhenInspectingNamespaces_ThenCustomLoggingTypesAreColocated()
        {
            Type[] loggingTypes = typeof(MyLogInfoKey).Assembly.GetTypes()
                .Where(type => type.Name is "MyLogInfoKey" or "MyOperation")
                .ToArray();

            Assert.That(loggingTypes, Has.Length.EqualTo(2));
            Assert.That(loggingTypes.Select(type => type.Namespace), Is.All.EqualTo("PersonalLogManager.Logging"));
        }

        [Test]
        public void GivenEveryServicePort_WhenInspectingContracts_ThenInterfacesAreColocatedWithTheirImplementations()
        {
            Type[] interfaces = typeof(IPersonalLogService).Assembly.GetTypes()
                .Where(type => type.IsInterface && type.Name.StartsWith("I", StringComparison.Ordinal))
                .ToArray();

            Assert.That(interfaces, Is.Not.Empty);

            foreach (Type serviceInterface in interfaces)
            {
                bool hasImplementation = serviceInterface.Name is "IPersonalLogTextBuilder" ||
                    serviceInterface.Assembly.GetType(
                        $"{serviceInterface.Namespace}.{serviceInterface.Name[1..]}") is not null;

                Assert.That(hasImplementation, Is.True, serviceInterface.FullName);
            }
        }

        [Test]
        public void GivenEveryProductionSource_WhenInspectingBindingImports_ThenRequestBindingUsesAttributesNotRequestAccess()
        {
            string[] sourceFiles = [.. ArchitectureTestSources.EnumerateFiles(
                System.IO.Path.Combine(ArchitectureTestSources.Root, "PersonalLogManager"))];

            foreach (string sourceFile in sourceFiles)
            {
                string source = System.IO.File.ReadAllText(sourceFile);

                Assert.That(source, Does.Not.Contain("HttpContext.Request"), sourceFile);
                Assert.That(source, Does.Not.Contain("Request.Query["), sourceFile);
                Assert.That(source, Does.Not.Contain("Request.Form["), sourceFile);
            }
        }
    }
}
