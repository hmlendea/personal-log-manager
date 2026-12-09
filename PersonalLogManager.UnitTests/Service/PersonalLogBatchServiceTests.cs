using System;
using System.Collections.Generic;
using System.Linq;

using Moq;

using NUnit.Framework;

using NuciDAL.Repositories;
using NuciLog.Core;

using PersonalLogManager.Api.Models;
using PersonalLogManager.DataAccess.DataObjects;
using PersonalLogManager.Service;
using PersonalLogManager.Service.TextBuilding;

namespace PersonalLogManager.UnitTests.Service
{
    [TestFixture]
    public sealed class PersonalLogBatchServiceTests
    {
        [Test]
        public void GivenKnownIdentifiers_WhenGettingByIds_ThenRecordsAreReturnedInRequestOrder()
        {
            PersonalLogService service = CreateService(
                new Dictionary<string, PersonalLogEntity>
                {
                    ["L000000613"] = BuildEntity("L000000613"),
                    ["L000000873"] = BuildEntity("L000000873")
                });

            GetLogBatchResponse response = service.GetPersonalLogsByIds(["L000000873", "L000000613"]);

            Assert.That(response.Logs.Select(log => log.Id), Is.EqualTo(["L000000873", "L000000613"]));
            Assert.That(response.MissingIds, Is.Empty);
            Assert.That(response.OmittedIds, Is.Empty);
        }

        [Test]
        public void GivenDuplicateIdentifiersWithDifferentCase_WhenGettingByIds_ThenTheyAreTreatedAsOne()
        {
            PersonalLogService service = CreateService(
                new Dictionary<string, PersonalLogEntity>
                {
                    ["L000000613"] = BuildEntity("L000000613")
                });

            GetLogBatchResponse response = service.GetPersonalLogsByIds(["L000000613", " l000000613 "]);

            Assert.That(response.Logs, Has.Count.EqualTo(1));
            Assert.That(response.Logs.Single().Id, Is.EqualTo("L000000613"));
        }

        [Test]
        public void GivenUnknownIdentifiers_WhenGettingByIds_ThenTheyAreReportedInMissingIdsInRequestOrder()
        {
            PersonalLogService service = CreateService(
                new Dictionary<string, PersonalLogEntity>
                {
                    ["L000000613"] = BuildEntity("L000000613")
                });

            GetLogBatchResponse response = service.GetPersonalLogsByIds(
                ["L000000873", "L000000613", "L000001024"]);

            Assert.That(response.MissingIds, Is.EqualTo(["L000000873", "L000001024"]));
            Assert.That(response.Logs.Single().Id, Is.EqualTo("L000000613"));
        }

        [Test]
        public void GivenEmptyIdentifierCollection_WhenGettingByIds_ThenArgumentExceptionIsThrown()
        {
            PersonalLogService service = CreateService([]);

            Assert.That(
                () => service.GetPersonalLogsByIds([]),
                Throws.ArgumentException);
        }

        [Test]
        public void GivenBlankIdentifier_WhenGettingByIds_ThenArgumentExceptionIsThrown()
        {
            PersonalLogService service = CreateService([]);

            Assert.That(
                () => service.GetPersonalLogsByIds([" "]),
                Throws.ArgumentException);
        }

        [Test]
        public void GivenIdentifiersAboveTheConfiguredMaximum_WhenGettingByIds_ThenArgumentExceptionIsThrown()
        {
            PersonalLogLimits limits = new() { MaxBatchIdentifiers = 2 };
            PersonalLogService service = CreateService([], limits);

            Assert.That(
                () => service.GetPersonalLogsByIds(["L000000613", "L000000873", "L000001024"]),
                Throws.ArgumentException);
        }

        [Test]
        public void GivenKnownIdentifiersWhoseRecordsExceedTheResponseBudget_WhenGettingByIds_ThenOnlyTheRecordsThatFitAreReturnedAndTheRestAreOmitted()
        {
            PersonalLogLimits limits = new()
            {
                MaxResponseCharacters = 800,
                RecordMetadataReserveCharacters = 256
            };
            PersonalLogService service = CreateService(
                new Dictionary<string, PersonalLogEntity>
                {
                    ["L000000613"] = BuildEntity("L000000613"),
                    ["L000000873"] = BuildEntity("L000000873")
                },
                limits);

            GetLogBatchResponse response = service.GetPersonalLogsByIds(["L000000613", "L000000873"]);

            Assert.That(response.Logs, Has.Count.EqualTo(1));
            Assert.That(response.OmittedIds, Is.EqualTo(["L000000873"]));
            Assert.That(response.MissingIds, Is.Empty);
        }

        [Test]
        public void GivenRepositoryFailure_WhenGettingByIds_ThenExceptionIsLoggedAndPropagated()
        {
            Mock<IFileRepository<PersonalLogEntity>> repository = new();
            InvalidOperationException expectedException = new("Repository failure.");
            repository.Setup(item => item.Get("L000000613")).Throws(expectedException);
            PersonalLogService service = CreateService(repository);

            Assert.That(
                () => service.GetPersonalLogsByIds(["L000000613"]),
                Throws.TypeOf<InvalidOperationException>()
                    .With.Message.EqualTo(expectedException.Message));
        }

        private static PersonalLogService CreateService(
            Dictionary<string, PersonalLogEntity> entities)
        {
            return CreateService(entities, new PersonalLogLimits());
        }

        private static PersonalLogService CreateService(
            Dictionary<string, PersonalLogEntity> entities,
            PersonalLogLimits limits)
        {
            Mock<IFileRepository<PersonalLogEntity>> repository = new();
            repository
                .Setup(item => item.Get(It.IsAny<string>()))
                .Throws(new EntityNotFoundException("Missing identifier", typeof(PersonalLogEntity)));

            foreach (KeyValuePair<string, PersonalLogEntity> entity in entities)
            {
                repository.Setup(item => item.Get(entity.Key)).Returns(entity.Value);
            }

            return CreateService(repository, limits);
        }

        private static PersonalLogService CreateService(
            Mock<IFileRepository<PersonalLogEntity>> repository)
        {
            return CreateService(repository, new PersonalLogLimits());
        }

        private static PersonalLogService CreateService(
            Mock<IFileRepository<PersonalLogEntity>> repository,
            PersonalLogLimits limits)
        {
            Mock<IPersonalLogTextBuilderFactory> builder = new();
            Mock<ILogger> logger = new();

            return new PersonalLogService(
                builder.Object,
                repository.Object,
                logger.Object,
                limits);
        }

        private static PersonalLogEntity BuildEntity(string id) => new()
        {
            Id = id,
            Date = "2012-09-05",
            Time = "09:00",
            TimeZone = "UTC",
            Template = "Text",
            CreatedDT = "2012-09-05T00:00:00Z",
            Data = new Dictionary<string, string>
            {
                ["platform"] = "Nucilandia"
            }
        };
    }
}
