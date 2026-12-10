using System;
using System.Collections.Generic;
using System.Linq;

using Moq;

using NUnit.Framework;

using NuciDAL.Repositories;
using NuciLog.Core;

using PersonalLogManager.Api.Models;
using PersonalLogManager.DataAccess.DataObjects;
using PersonalLogManager.Logging;
using PersonalLogManager.Service;
using PersonalLogManager.Service.Models;
using PersonalLogManager.Service.TextBuilding;

namespace PersonalLogManager.UnitTests.Service
{
    [TestFixture]
    public class PersonalLogServiceTests
    {
        Mock<IPersonalLogTextBuilderFactory> logTextBuilderFactoryMock;
        Mock<IFileRepository<PersonalLogEntity>> repositoryMock;
        Mock<ILogger> loggerMock;
        PersonalLogLimits limits;
        PersonalLogService service;

        [SetUp]
        public void SetUp()
        {
            logTextBuilderFactoryMock = new Mock<IPersonalLogTextBuilderFactory>();
            logTextBuilderFactoryMock
                .Setup(factory => factory.BuildLogText(It.IsAny<PersonalLog>(), It.IsAny<string>()))
                .Returns("log text");

            repositoryMock = new Mock<IFileRepository<PersonalLogEntity>>();
            repositoryMock
                .Setup(repository => repository.ContainsId(It.IsAny<string>()))
                .Returns(false);

            loggerMock = new Mock<ILogger>();

            limits = new PersonalLogLimits();

            service = new PersonalLogService(
                logTextBuilderFactoryMock.Object,
                repositoryMock.Object,
                loggerMock.Object,
                limits);
        }

        // ── GetPersonalLogs ────────────────────────────────────

        [Test]
        public void GivenNoFilters_WhenGetPersonalLogs_ThenReturnsAllLogsUpToCount()
        {
            IEnumerable<PersonalLogEntity> entities =
            [
                BuildEntity("L000000001", "2012-09-05"),
                BuildEntity("L000000002", "2020-03-01"),
                BuildEntity("L000000003", "2021-06-15")
            ];

            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns(entities);

            GetLogRequest request = new()
            {
                Count = 10
            };

            GetLogResponse response = service.GetPersonalLogs(request);

            Assert.That(response.Logs, Has.Count.EqualTo(3));
        }

        [Test]
        public void GivenDateFilter_WhenGetPersonalLogs_ThenReturnsOnlyMatchingLogs()
        {
            IEnumerable<PersonalLogEntity> entities =
            [
                BuildEntity("L000000001", "2012-09-05"),
                BuildEntity("L000000002", "2020-03-01")
            ];

            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns(entities);

            GetLogRequest request = new()
            {
                Date = "2012-09-05",
                Count = 10
            };

            GetLogResponse response = service.GetPersonalLogs(request);

            Assert.That(response.Logs, Has.Count.EqualTo(1));
            Assert.That(response.Logs.ElementAt(0), Does.StartWith("L000000001 "));
        }

        [Test]
        public void GivenDateFilterWithRegex_WhenGetPersonalLogs_ThenReturnsMatchingLogs()
        {
            IEnumerable<PersonalLogEntity> entities =
            [
                BuildEntity("L000000001", "2012-09-05"),
                BuildEntity("L000000002", "2012-11-03"),
                BuildEntity("L000000003", "2021-06-15")
            ];

            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns(entities);

            GetLogRequest request = new()
            {
                Date = "2012-.*",
                Count = 10
            };

            GetLogResponse response = service.GetPersonalLogs(request);

            Assert.That(response.Logs, Has.Count.EqualTo(2));
        }

        [Test]
        public void GivenTimeFilter_WhenGetPersonalLogs_ThenReturnsOnlyMatchingLogs()
        {
            IEnumerable<PersonalLogEntity> entities =
            [
                BuildEntity("L000000001", "2012-09-05", time: "09:00"),
                BuildEntity("L000000002", "2012-09-05", time: null)
            ];

            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns(entities);

            GetLogRequest request = new()
            {
                Time = "09:00",
                Count = 10
            };

            GetLogResponse response = service.GetPersonalLogs(request);

            Assert.That(response.Logs, Has.Count.EqualTo(1));
            Assert.That(response.Logs.ElementAt(0), Does.StartWith("L000000001 "));
        }

        [Test]
        public void GivenTemplateFilter_WhenGetPersonalLogs_ThenReturnsOnlyMatchingLogs()
        {
            IEnumerable<PersonalLogEntity> entities =
            [
                BuildEntity("L000000001", "2012-09-05", template: "Text"),
                BuildEntity("L000000002", "2012-09-05", template: "AccountActivation")
            ];

            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns(entities);

            GetLogRequest request = new()
            {
                Template = "Text",
                Count = 10
            };

            GetLogResponse response = service.GetPersonalLogs(request);

            Assert.That(response.Logs, Has.Count.EqualTo(1));
            Assert.That(response.Logs.ElementAt(0), Does.StartWith("L000000001 "));
        }

        [Test]
        public void GivenDataFilter_WhenGetPersonalLogs_ThenReturnsOnlyMatchingLogs()
        {
            IEnumerable<PersonalLogEntity> entities =
            [
                BuildEntityWithData("L000000001", "2012-09-05", new Dictionary<string, string>
                {
                    { "platform", "Nucilandia" }
                }),
                BuildEntityWithData("L000000002", "2012-09-05", new Dictionary<string, string>
                {
                    { "platform", "Astora" }
                })
            ];

            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns(entities);

            GetLogRequest request = new()
            {
                Data = new Dictionary<string, string> { { "platform", "Nucilandia" } },
                Count = 10
            };

            GetLogResponse response = service.GetPersonalLogs(request);

            Assert.That(response.Logs, Has.Count.EqualTo(1));
            Assert.That(response.Logs.ElementAt(0), Does.StartWith("L000000001 "));
        }

        [Test]
        public void GivenCountLimit_WhenGetPersonalLogs_ThenReturnsNoMoreThanCount()
        {
            IEnumerable<PersonalLogEntity> entities =
            [
                BuildEntity("L000000001", "2012-09-05"),
                BuildEntity("L000000002", "2020-03-01"),
                BuildEntity("L000000003", "2021-06-15")
            ];

            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns(entities);

            GetLogRequest request = new()
            {
                Count = 2
            };

            GetLogResponse response = service.GetPersonalLogs(request);

            Assert.That(response.Logs, Has.Count.EqualTo(2));
        }

        [Test]
        public void GivenMultipleLogs_WhenGetPersonalLogs_ThenReturnsLogsOrderedByDateDescending()
        {
            IEnumerable<PersonalLogEntity> entities =
            [
                BuildEntity("L000000001", "2012-09-05"),
                BuildEntity("L000000002", "2020-03-01"),
                BuildEntity("L000000003", "2021-06-15")
            ];

            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns(entities);

            GetLogRequest request = new()
            {
                Count = 10
            };

            GetLogResponse response = service.GetPersonalLogs(request);

            Assert.That(response.Logs.ElementAt(0), Does.StartWith("L000000003 "));
            Assert.That(response.Logs.ElementAt(1), Does.StartWith("L000000002 "));
            Assert.That(response.Logs.ElementAt(2), Does.StartWith("L000000001 "));
        }

        [Test]
        public void GivenLogsWithSameDateAndDifferentTimes_WhenGetPersonalLogs_ThenOrdersByTimeDescending()
        {
            IEnumerable<PersonalLogEntity> entities =
            [
                BuildEntity("L000000001", "2012-09-05", time: "09:00"),
                BuildEntity("L000000002", "2012-09-05", time: "14:00")
            ];

            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns(entities);

            GetLogRequest request = new()
            {
                Count = 10
            };

            GetLogResponse response = service.GetPersonalLogs(request);

            Assert.That(response.Logs.ElementAt(0), Does.StartWith("L000000002 "));
            Assert.That(response.Logs.ElementAt(1), Does.StartWith("L000000001 "));
        }

        [Test]
        public void GivenRepositoryException_WhenGetPersonalLogs_ThenRethrowsException()
        {
            InvalidOperationException expectedException = new("Repository failure.");

            repositoryMock
                .Setup(repository => repository.GetAll())
                .Throws(expectedException);

            GetLogRequest request = new() { Count = 10 };

            Assert.That(
                () => service.GetPersonalLogs(request),
                Throws.InstanceOf<InvalidOperationException>()
                      .With.Message.EqualTo("Repository failure."));
        }

        [Test]
        public void GivenNoMatchingLogs_WhenGetPersonalLogs_ThenReturnsEmptyList()
        {
            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns([]);

            GetLogRequest request = new()
            {
                Date = "2099-01-01",
                Count = 10
            };

            GetLogResponse response = service.GetPersonalLogs(request);

            Assert.That(response.Logs, Is.Empty);
        }

        // ── GetPersonalLogs (paged) ────────────────────────────

        [Test]
        public void GivenEmptyRepository_WhenGettingFirstPage_ThenResultIsEmptyAndTotalsAreZero()
        {
            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns([]);

            PagedResult<string> result = service.GetPersonalLogs(new GetLogRequest(), 1, 50);

            Assert.That(result.Items, Is.Empty);
            Assert.That(result.TotalCount, Is.Zero);
            Assert.That(result.TotalPages, Is.Zero);
            Assert.That(result.HasMore, Is.False);
            Assert.That(result.NextPage, Is.Null);
        }

        [Test]
        public void GivenRecordsThatExceedTheCharacterBudgetBeforeTheCountCeiling_WhenGettingPageOne_ThenThePageStopsAtTheBudget()
        {
            limits.RecordMetadataReserveCharacters = 100;
            limits.MaxFullMemoryPageCharacters = 250;

            PersonalLogService budgetService = CreateService(limits);

            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns(BuildEntities(3));

            PagedResult<string> result = budgetService.GetPersonalLogs(new GetLogRequest(), 1, 50);

            Assert.That(result.Items, Has.Count.EqualTo(2));
            Assert.That(result.TotalCount, Is.EqualTo(3));
            Assert.That(result.TotalPages, Is.EqualTo(2));
        }

        [Test]
        public void GivenManyTinyRecords_WhenGettingPageOne_ThenThePageSizeCeilingApplies()
        {
            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns(BuildEntities(60));

            PagedResult<string> result = service.GetPersonalLogs(new GetLogRequest(), 1, 50);

            Assert.That(result.Items, Has.Count.EqualTo(50));
            Assert.That(result.TotalCount, Is.EqualTo(60));
        }

        [Test]
        public void GivenDefaultBudgetAndManyRecords_WhenGettingEveryPage_ThenNoPageExceedsTheCharacterBudget()
        {
            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns(BuildEntities(120));

            int page = 1;
            PagedResult<string> result;

            do
            {
                result = service.GetPersonalLogs(new GetLogRequest(), page, 50);

                int pageCharacters = 0;

                foreach (string renderedLog in result.Items)
                {
                    pageCharacters += PersonalLogPageBudget.EstimateCharacters(renderedLog, limits);
                }

                Assert.That(pageCharacters, Is.LessThanOrEqualTo(limits.MaxFullMemoryPageCharacters));
                Assert.That(pageCharacters, Is.LessThanOrEqualTo(limits.MaxResponseCharacters));

                page++;
            }
            while (result.HasMore);
        }

        [Test]
        public void GivenDefaultBudgetAndManyRecords_WhenConcatenatingAllPages_ThenEveryRecordAppearsExactlyOnceInOrder()
        {
            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns(BuildEntities(120));

            List<string> concatenated = GetEveryPage(50);

            Assert.That(concatenated, Has.Count.EqualTo(120));
            Assert.That(concatenated.Distinct().Count(), Is.EqualTo(120));
        }

        [Test]
        public void GivenRecordsWithTiedTimestamps_WhenPaging_ThenOrderingIsStableAcrossPages()
        {
            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns(BuildEntities(10));

            List<string> firstRun = GetEveryPage(3);
            List<string> secondRun = GetEveryPage(3);

            Assert.That(firstRun, Is.EqualTo(secondRun));
            Assert.That(firstRun.Distinct().Count(), Is.EqualTo(10));
        }

        [Test]
        public void GivenPageBeyondLastPage_WhenGetting_ThenItemsAreEmptyAndTotalsArePreserved()
        {
            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns(BuildEntities(5));

            PagedResult<string> result = service.GetPersonalLogs(new GetLogRequest(), 10, 2);

            Assert.That(result.Items, Is.Empty);
            Assert.That(result.TotalCount, Is.EqualTo(5));
            Assert.That(result.HasMore, Is.False);
            Assert.That(result.NextPage, Is.Null);
        }

        [TestCase(0, 1)]
        [TestCase(1, 0)]
        public void GivenPageZeroOrPageSizeZero_WhenGetting_ThenArgumentOutOfRangeExceptionIsThrown(int page, int pageSize)
        {
            Assert.That(
                () => service.GetPersonalLogs(new GetLogRequest(), page, pageSize),
                Throws.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void GivenPageSizeAboveTheConfiguredMaximum_WhenGetting_ThenArgumentOutOfRangeExceptionIsThrown()
        {
            limits.MaxPageSize = 2;

            PersonalLogService cappedService = CreateService(limits);

            Assert.That(
                () => cappedService.GetPersonalLogs(new GetLogRequest(), 1, 3),
                Throws.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void GivenCustomPageBudget_WhenGetting_ThenFewerRecordsAreReturnedPerPage()
        {
            limits.MaxFullMemoryPageCharacters = 250;
            limits.RecordMetadataReserveCharacters = 100;

            PersonalLogService defaultService = CreateService(new PersonalLogLimits());
            PersonalLogService budgetService = CreateService(limits);

            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns(BuildEntities(6));

            PagedResult<string> defaultPage = defaultService.GetPersonalLogs(new GetLogRequest(), 1, 50);
            PagedResult<string> limitedPage = budgetService.GetPersonalLogs(new GetLogRequest(), 1, 50);

            Assert.That(defaultPage.Items.Count, Is.EqualTo(6));
            Assert.That(limitedPage.Items.Count, Is.LessThan(defaultPage.Items.Count));
            Assert.That(limitedPage.TotalPages, Is.GreaterThan(defaultPage.TotalPages));
        }

        [Test]
        public void GivenFilterValueAboveTheConfiguredMaximumLength_WhenGetting_ThenArgumentExceptionIsThrown()
        {
            limits.MaxSearchPatternLength = 4;

            PersonalLogService cappedService = CreateService(limits);

            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns(BuildEntities(3));

            GetLogRequest request = new() { Date = "2012-09-05" };

            Assert.That(
                () => cappedService.GetPersonalLogs(request, 1, 50),
                Throws.ArgumentException);
        }

        [Test]
        public void GivenCatastrophicFilterPattern_WhenGetting_ThenMatchTimeoutIsEnforced()
        {
            limits.SearchTimeoutMilliseconds = 50;

            PersonalLogService cappedService = CreateService(limits);

            PersonalLogEntity entity = BuildEntity("L000000001", "2012-09-05");
            entity.Date = new string('a', 100) + "!";

            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns([entity]);

            GetLogRequest request = new() { Date = "(a+)+$" };

            Assert.That(
                () => cappedService.GetPersonalLogs(request, 1, 50),
                Throws.ArgumentException);
        }

        [Test]
        public void GivenEveryPage_WhenEstimatingTheSerialisedPayload_ThenItStaysWithinMaxResponseCharacters()
        {
            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns(BuildEntities(120));

            int page = 1;
            PagedResult<string> result;

            do
            {
                result = service.GetPersonalLogs(new GetLogRequest(), page, 50);

                int estimatedCharacters = 0;

                foreach (string renderedLog in result.Items)
                {
                    estimatedCharacters += renderedLog.Length + limits.RecordMetadataReserveCharacters;
                }

                Assert.That(estimatedCharacters, Is.LessThanOrEqualTo(limits.MaxResponseCharacters));

                page++;
            }
            while (result.HasMore);
        }

        [Test]
        public void GivenManyRecords_WhenGettingAPage_ThenTheOperationReportsPagePageSizeAndTotalCount()
        {
            repositoryMock
                .Setup(repository => repository.GetAll())
                .Returns(BuildEntities(10));

            service.GetPersonalLogs(new GetLogRequest(), 2, 3);

            List<LogInfo> loggedInfos = loggerMock
                .Invocations
                .SelectMany(invocation => invocation.Arguments)
                .SelectMany(argument => GetLogInfos(argument))
                .ToList();

            Assert.That(LoggedValue(loggedInfos, MyLogInfoKey.Page), Is.EqualTo("2"));
            Assert.That(LoggedValue(loggedInfos, MyLogInfoKey.PageSize), Is.EqualTo("3"));
            Assert.That(LoggedValue(loggedInfos, MyLogInfoKey.TotalCount), Is.EqualTo("10"));
        }

        // ── GetPersonalLog ─────────────────────────────────────

        [Test]
        public void GivenExistingId_WhenGetPersonalLog_ThenReturnsCorrectLogData()
        {
            PersonalLogEntity entity = BuildEntity("L000000001", "2012-09-05", time: "09:00");
            entity.TimeZone = "EET";
            entity.Template = "AccountActivation";
            entity.CreatedDT = "2012-09-05T08:00:00Z";
            entity.UpdatedDT = "2020-03-01T10:00:00Z";
            entity.Data = new Dictionary<string, string> { { "platform", "Nucilandia" } };

            repositoryMock
                .Setup(repository => repository.Get("L000000001"))
                .Returns(entity);

            GetLogByIdResponse response = service.GetPersonalLog("L000000001");

            Assert.That(response.Id, Is.EqualTo("L000000001"));
            Assert.That(response.Date, Is.EqualTo("2012-09-05"));
            Assert.That(response.Time, Is.EqualTo("09:00"));
            Assert.That(response.TimeZone, Is.EqualTo("EET"));
            Assert.That(response.Template, Is.EqualTo("AccountActivation"));
            Assert.That(response.CreatedDateTime, Is.EqualTo("2012-09-05T08:00:00Z"));
            Assert.That(response.UpdatedDateTime, Is.EqualTo("2020-03-01T10:00:00Z"));
            Assert.That(response.Data, Contains.Key("platform"));
            Assert.That(response.Data["platform"], Is.EqualTo("Nucilandia"));
        }

        [Test]
        public void GivenEntityWithNoTime_WhenGetPersonalLog_ThenReturnsNullTime()
        {
            PersonalLogEntity entity = BuildEntity("L000000002", "2020-03-01", time: null);

            repositoryMock
                .Setup(repository => repository.Get("L000000002"))
                .Returns(entity);

            GetLogByIdResponse response = service.GetPersonalLog("L000000002");

            Assert.That(response.Time, Is.Null);
        }

        [Test]
        public void GivenEntityWithNoUpdatedDateTime_WhenGetPersonalLog_ThenReturnsNullUpdatedDateTime()
        {
            PersonalLogEntity entity = BuildEntity("L000000003", "2021-06-15");
            entity.UpdatedDT = null;

            repositoryMock
                .Setup(repository => repository.Get("L000000003"))
                .Returns(entity);

            GetLogByIdResponse response = service.GetPersonalLog("L000000003");

            Assert.That(response.UpdatedDateTime, Is.Null);
        }

        [Test]
        public void GivenEntityWithNullData_WhenGetPersonalLog_ThenReturnsEmptyDictionary()
        {
            PersonalLogEntity entity = BuildEntity("L000000004", "2012-09-05");
            entity.Data = null;

            repositoryMock
                .Setup(repository => repository.Get("L000000004"))
                .Returns(entity);

            GetLogByIdResponse response = service.GetPersonalLog("L000000004");

            Assert.That(response.Data, Is.Empty);
        }

        [Test]
        public void GivenEntityWithMultipleDataEntries_WhenGetPersonalLog_ThenReturnsAllDataEntries()
        {
            PersonalLogEntity entity = BuildEntityWithData("L000000005", "2012-09-05",
                new Dictionary<string, string>
                {
                    { "platform", "Astora" },
                    { "username", "solaire_of_astora" },
                    { "role", "Admin" }
                });

            repositoryMock
                .Setup(repository => repository.Get("L000000005"))
                .Returns(entity);

            GetLogByIdResponse response = service.GetPersonalLog("L000000005");

            Assert.That(response.Data, Has.Count.EqualTo(3));
            Assert.That(response.Data["platform"], Is.EqualTo("Astora"));
            Assert.That(response.Data["username"], Is.EqualTo("solaire_of_astora"));
            Assert.That(response.Data["role"], Is.EqualTo("Admin"));
        }

        [Test]
        public void GivenRepositoryException_WhenGetPersonalLog_ThenRethrowsException()
        {
            InvalidOperationException expectedException = new("Get failure.");

            repositoryMock
                .Setup(repository => repository.Get(It.IsAny<string>()))
                .Throws(expectedException);

            Assert.That(
                () => service.GetPersonalLog("L000000001"),
                Throws.InstanceOf<InvalidOperationException>()
                      .With.Message.EqualTo("Get failure."));
        }

        [Test]
        public void GivenTextTemplate_WhenGetPersonalLog_ThenReturnsTextTemplate()
        {
            PersonalLogEntity entity = BuildEntity("L000000006", "2012-09-05", template: "Text");

            repositoryMock
                .Setup(repository => repository.Get("L000000006"))
                .Returns(entity);

            GetLogByIdResponse response = service.GetPersonalLog("L000000006");

            Assert.That(response.Template, Is.EqualTo("Text"));
        }

        [Test]
        public void GivenCreatedDateTimeIsSet_WhenGetPersonalLog_ThenReturnsCreatedDateTime()
        {
            PersonalLogEntity entity = BuildEntity("L000000007", "2020-03-01");
            entity.CreatedDT = "2020-03-01T12:30:00Z";

            repositoryMock
                .Setup(repository => repository.Get("L000000007"))
                .Returns(entity);

            GetLogByIdResponse response = service.GetPersonalLog("L000000007");

            Assert.That(response.CreatedDateTime, Is.EqualTo("2020-03-01T12:30:00Z"));
        }

        // ── StorePersonalLog ───────────────────────────────────

        [Test]
        public void GivenValidRequest_WhenStorePersonalLog_ThenAddsEntityToRepository()
        {
            StoreLogRequest request = new()
            {
                Date = "2012-09-05",
                Time = "09:00",
                TimeZone = "UTC",
                Template = "Text",
                Data = new Dictionary<string, string> { { "text", "Hello world" } }
            };

            service.StorePersonalLog(request);

            repositoryMock.Verify(
                repository => repository.Add(It.Is<PersonalLogEntity>(entity =>
                    string.Equals(entity.Date, "2012-09-05") &&
                    string.Equals(entity.Time, "09:00") &&
                    string.Equals(entity.TimeZone, "UTC") &&
                    string.Equals(entity.Template, "Text"))),
                Times.Once());
        }

        [Test]
        public void GivenValidRequest_WhenStorePersonalLog_ThenSavesChangesToRepository()
        {
            StoreLogRequest request = new()
            {
                Date = "2012-09-05",
                Template = "Text"
            };

            service.StorePersonalLog(request);

            repositoryMock.Verify(
                repository => repository.SaveChanges(),
                Times.Once());
        }

        [Test]
        public void GivenValidRequest_WhenStorePersonalLog_ThenGeneratesIdStartingWithL()
        {
            PersonalLogEntity addedEntity = null;

            repositoryMock
                .Setup(repository => repository.Add(It.IsAny<PersonalLogEntity>()))
                .Callback<PersonalLogEntity>(entity => addedEntity = entity);

            StoreLogRequest request = new()
            {
                Date = "2012-09-05",
                Template = "Text"
            };

            service.StorePersonalLog(request);

            Assert.That(addedEntity.Id, Does.StartWith("L"));
            Assert.That(addedEntity.Id, Has.Length.EqualTo(10));
        }

        [Test]
        public void GivenIdCollision_WhenStorePersonalLog_ThenRetriesUntilUniqueId()
        {
            int callCount = 0;

            repositoryMock
                .Setup(repository => repository.ContainsId(It.IsAny<string>()))
                .Returns(() => callCount++ < 2);

            StoreLogRequest request = new()
            {
                Date = "2012-09-05",
                Template = "Text"
            };

            service.StorePersonalLog(request);

            repositoryMock.Verify(
                repository => repository.ContainsId(It.IsAny<string>()),
                Times.Exactly(3));
        }

        [Test]
        public void GivenContentAboveConfiguredLimit_WhenStorePersonalLog_ThenRejectsBeforeRepositoryCall()
        {
            limits.MaxContentLength = 4;
            StoreLogRequest request = new()
            {
                Date = "2012-09-05",
                Data = new Dictionary<string, string> { ["text"] = "Astora" }
            };

            Assert.That(() => service.StorePersonalLog(request), Throws.ArgumentException);
            repositoryMock.Verify(repository => repository.Add(It.IsAny<PersonalLogEntity>()), Times.Never);
        }

        [Test]
        public void GivenTooManyDataKeys_WhenStorePersonalLog_ThenRejectsBeforeRepositoryCall()
        {
            limits.MaxTagsPerMemory = 1;
            StoreLogRequest request = new()
            {
                Date = "2012-09-05",
                Data = new Dictionary<string, string>
                {
                    ["platform"] = "Astora",
                    ["username"] = "solaire_of_astora"
                }
            };

            Assert.That(() => service.StorePersonalLog(request), Throws.ArgumentException);
            repositoryMock.Verify(repository => repository.Add(It.IsAny<PersonalLogEntity>()), Times.Never);
        }

        [Test]
        public void GivenDataKeyAboveConfiguredLimit_WhenStorePersonalLog_ThenRejectsBeforeRepositoryCall()
        {
            limits.MaxTagLength = 4;
            StoreLogRequest request = new()
            {
                Date = "2012-09-05",
                Data = new Dictionary<string, string> { ["textual"] = "Astora" }
            };

            Assert.That(() => service.StorePersonalLog(request), Throws.ArgumentException);
            repositoryMock.Verify(repository => repository.Add(It.IsAny<PersonalLogEntity>()), Times.Never);
        }

        [Test]
        public void GivenRepositoryAddThrows_WhenStorePersonalLog_ThenRethrowsException()
        {
            InvalidOperationException expectedException = new("Add failure.");

            repositoryMock
                .Setup(repository => repository.Add(It.IsAny<PersonalLogEntity>()))
                .Throws(expectedException);

            StoreLogRequest request = new()
            {
                Date = "2012-09-05",
                Template = "Text"
            };

            Assert.That(
                () => service.StorePersonalLog(request),
                Throws.InstanceOf<InvalidOperationException>()
                      .With.Message.EqualTo("Add failure."));
        }

        // ── UpdatePersonalLog ──────────────────────────────────

        [Test]
        public void GivenValidRequest_WhenUpdatePersonalLog_ThenUpdatesEntityAndSaves()
        {
            PersonalLogEntity existingEntity = BuildEntity("L000000001", "2012-09-05");

            repositoryMock
                .Setup(repository => repository.Get("L000000001"))
                .Returns(existingEntity);

            UpdateLogRequest request = new()
            {
                Identifier = "L000000001",
                Date = "2020-03-01",
                Time = "14:00",
                TimeZone = "EET",
                Template = "AccountActivation"
            };

            service.UpdatePersonalLog(request);

            repositoryMock.Verify(
                repository => repository.Update(It.Is<PersonalLogEntity>(entity =>
                    string.Equals(entity.Id, "L000000001") &&
                    string.Equals(entity.Date, "2020-03-01") &&
                    string.Equals(entity.Time, "14:00") &&
                    string.Equals(entity.TimeZone, "EET") &&
                    string.Equals(entity.Template, "AccountActivation"))),
                Times.Once());

            repositoryMock.Verify(
                repository => repository.SaveChanges(),
                Times.Once());
        }

        [Test]
        public void GivenPartialRequest_WhenUpdatePersonalLog_ThenOnlyUpdatesProvidedFields()
        {
            PersonalLogEntity existingEntity = BuildEntity("L000000001", "2012-09-05");
            existingEntity.Time = "09:00";
            existingEntity.TimeZone = "UTC";

            repositoryMock
                .Setup(repository => repository.Get("L000000001"))
                .Returns(existingEntity);

            UpdateLogRequest request = new()
            {
                Identifier = "L000000001",
                Date = "2020-03-01"
            };

            service.UpdatePersonalLog(request);

            repositoryMock.Verify(
                repository => repository.Update(It.Is<PersonalLogEntity>(entity =>
                    string.Equals(entity.Date, "2020-03-01") &&
                    string.Equals(entity.Time, "09:00") &&
                    string.Equals(entity.TimeZone, "UTC"))),
                Times.Once());
        }

        [Test]
        public void GivenContentAboveConfiguredLimit_WhenUpdatePersonalLog_ThenRejectsBeforeRepositoryMutation()
        {
            limits.MaxContentLength = 4;
            UpdateLogRequest request = new()
            {
                Identifier = "L000000001",
                Data = new Dictionary<string, string> { ["text"] = "Astora" }
            };
            PersonalLogEntity entity = BuildEntity("L000000001", "2012-09-05");
            repositoryMock.Setup(repository => repository.Get(request.Identifier)).Returns(entity);

            Assert.That(() => service.UpdatePersonalLog(request), Throws.ArgumentException);
            repositoryMock.Verify(repository => repository.Update(It.IsAny<PersonalLogEntity>()), Times.Never);
        }

        [Test]
        public void GivenMergedDataAboveConfiguredLimit_WhenUpdatePersonalLog_ThenRejectsBeforeRepositoryMutation()
        {
            limits.MaxTagsPerMemory = 1;
            UpdateLogRequest request = new()
            {
                Identifier = "L000000001",
                Data = new Dictionary<string, string> { ["username"] = "solaire_of_astora" }
            };
            PersonalLogEntity entity = BuildEntityWithData(
                "L000000001",
                "2012-09-05",
                new Dictionary<string, string> { ["platform"] = "Astora" });
            repositoryMock.Setup(repository => repository.Get(request.Identifier)).Returns(entity);

            Assert.That(() => service.UpdatePersonalLog(request), Throws.ArgumentException);
            repositoryMock.Verify(repository => repository.Update(It.IsAny<PersonalLogEntity>()), Times.Never);
        }

        [Test]
        public void GivenDataKeyAboveConfiguredLimit_WhenUpdatePersonalLog_ThenRejectsBeforeRepositoryMutation()
        {
            limits.MaxTagLength = 4;
            UpdateLogRequest request = new()
            {
                Identifier = "L000000001",
                Data = new Dictionary<string, string> { ["textual"] = "Astora" }
            };

            Assert.That(() => service.UpdatePersonalLog(request), Throws.ArgumentException);
            repositoryMock.Verify(repository => repository.Get(It.IsAny<string>()), Times.Never);
        }

        [Test]
        public void GivenRepositoryException_WhenUpdatePersonalLog_ThenRethrowsException()
        {
            InvalidOperationException expectedException = new("Get failure.");

            repositoryMock
                .Setup(repository => repository.Get(It.IsAny<string>()))
                .Throws(expectedException);

            UpdateLogRequest request = new()
            {
                Identifier = "L000000001",
                Date = "2020-03-01"
            };

            Assert.That(
                () => service.UpdatePersonalLog(request),
                Throws.InstanceOf<InvalidOperationException>()
                      .With.Message.EqualTo("Get failure."));
        }

        // ── DeletePersonalLog ──────────────────────────────────

        [Test]
        public void GivenValidRequest_WhenDeletePersonalLog_ThenRemovesEntityFromRepository()
        {
            DeleteLogRequest request = new()
            {
                Identifier = "L000000001"
            };

            service.DeletePersonalLog(request);

            repositoryMock.Verify(
                repository => repository.Remove("L000000001"),
                Times.Once());
        }

        [Test]
        public void GivenValidRequest_WhenDeletePersonalLog_ThenSavesChangesToRepository()
        {
            DeleteLogRequest request = new()
            {
                Identifier = "L000000001"
            };

            service.DeletePersonalLog(request);

            repositoryMock.Verify(
                repository => repository.SaveChanges(),
                Times.Once());
        }

        [Test]
        public void GivenRepositoryException_WhenDeletePersonalLog_ThenRethrowsException()
        {
            InvalidOperationException expectedException = new("Remove failure.");

            repositoryMock
                .Setup(repository => repository.Remove(It.IsAny<string>()))
                .Throws(expectedException);

            DeleteLogRequest request = new()
            {
                Identifier = "L000000001"
            };

            Assert.That(
                () => service.DeletePersonalLog(request),
                Throws.InstanceOf<InvalidOperationException>()
                      .With.Message.EqualTo("Remove failure."));
        }

        private static PersonalLogEntity BuildEntity(
            string id,
            string date,
            string time = null,
            string template = "Text")
        {
            return new()
            {
                Id = id,
                Date = date,
                Time = time,
                TimeZone = "UTC",
                Template = template,
                CreatedDT = "2012-09-05T00:00:00Z",
                Data = []
            };
        }

        private static PersonalLogEntity BuildEntityWithData(
            string id,
            string date,
            Dictionary<string, string> data)
        {
            return new()
            {
                Id = id,
                Date = date,
                Time = null,
                TimeZone = "UTC",
                Template = "Text",
                CreatedDT = "2012-09-05T00:00:00Z",
                Data = data
            };
        }

        private PersonalLogService CreateService(PersonalLogLimits serviceLimits)
            => new(
                logTextBuilderFactoryMock.Object,
                repositoryMock.Object,
                loggerMock.Object,
                serviceLimits);

        private static IEnumerable<PersonalLogEntity> BuildEntities(int count)
        {
            List<PersonalLogEntity> entities = [];

            int index = 0;

            while (index < count)
            {
                entities.Add(BuildEntity($"L{index:D9}", "2012-09-05"));
                index++;
            }

            return entities;
        }

        private List<string> GetEveryPage(int pageSize)
        {
            List<string> concatenated = [];
            int page = 1;
            PagedResult<string> result;

            do
            {
                result = service.GetPersonalLogs(new GetLogRequest(), page, pageSize);
                concatenated.AddRange(result.Items);
                page++;
            }
            while (result.HasMore);

            return concatenated;
        }

        private static IEnumerable<LogInfo> GetLogInfos(object argument)
        {
            if (argument is LogInfo single)
            {
                return [single];
            }

            if (argument is IEnumerable<LogInfo> sequence)
            {
                return sequence;
            }

            return [];
        }

        private static string LoggedValue(IEnumerable<LogInfo> infos, LogInfoKey key)
        {
            foreach (LogInfo info in infos)
            {
                if (string.Equals(info.Key.Name, key.Name, StringComparison.Ordinal))
                {
                    return info.Value;
                }
            }

            return null;
        }
    }
}
