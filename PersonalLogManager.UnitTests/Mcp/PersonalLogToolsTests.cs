using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

using Moq;

using NUnit.Framework;

using PersonalLogManager.Api.Models;
using PersonalLogManager.Mcp;
using PersonalLogManager.Mcp.Models;
using PersonalLogManager.Service;
using PersonalLogManager.Service.Models;

namespace PersonalLogManager.UnitTests.Mcp
{
    [TestFixture]
    public sealed class PersonalLogToolsTests
    {
        private static readonly JsonSerializerOptions serializerOptions = new(JsonSerializerDefaults.Web);
        private static readonly string[] expectedCollectionProperties =
        [
            "logs", "count", "page", "pageSize", "totalCount", "totalPages", "hasMore", "nextPage"
        ];
        private static readonly string[] expectedRecordProperties =
        [
            "id", "date", "time", "timeZone", "template", "data", "createdDateTime", "updatedDateTime"
        ];
        private static readonly string[] expectedBatchProperties =
        [
            "logs", "count", "missingIds", "omittedIds"
        ];
        private Mock<IPersonalLogService> serviceMock = new(MockBehavior.Strict);
        private PersonalLogLimits limits = new();
        private PersonalLogTools tools;

        [SetUp]
        public void SetUp()
        {
            serviceMock = new(MockBehavior.Strict);
            limits = new();
            tools = new PersonalLogTools(serviceMock.Object, limits);
        }

        [Test]
        public void GivenNoFilters_WhenCallingQuery_ThenTheFirstBudgetSafePageAndMetadataAreReturned()
        {
            PagedResult<string> page = new(["2012-09-05 Text"], 1, 50, 1, 1);
            serviceMock.Setup(service => service.GetPersonalLogs(
                    It.Is<GetLogRequest>(request => request.Localisation == "en"),
                    1,
                    50))
                .Returns(page);

            LogCollectionToolResult result = tools.Query();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Logs, Is.EqualTo(["2012-09-05 Text"]));
                Assert.That(result.Count, Is.EqualTo(1));
                Assert.That(result.Page, Is.EqualTo(1));
                Assert.That(result.PageSize, Is.EqualTo(50));
                Assert.That(result.TotalCount, Is.EqualTo(1));
                Assert.That(result.TotalPages, Is.EqualTo(1));
                Assert.That(result.HasMore, Is.False);
                Assert.That(result.NextPage, Is.Null);
            }

            serviceMock.VerifyAll();
        }

        [Test]
        public void GivenFilters_WhenCallingQuery_ThenMatchingRenderedLogsAreReturned()
        {
            PagedResult<string> page = new(["matching"], 1, 8, 1, 1);
            serviceMock.Setup(service => service.GetPersonalLogs(
                    It.Is<GetLogRequest>(request =>
                        request.Date == "2012-09-05" &&
                        request.Time == "09:00" &&
                        request.Template == "Text" &&
                        request.Localisation == "ro" &&
                        request.Data["platform"] == "Nucilandia"),
                    1,
                    8))
                .Returns(page);

            LogCollectionToolResult result = tools.Query(
                "2012-09-05",
                "09:00",
                "Text",
                "ro",
                new Dictionary<string, string> { ["platform"] = "Nucilandia" },
                1,
                8);

            Assert.That(result.Logs, Is.EqualTo(["matching"]));
            serviceMock.VerifyAll();
        }

        [Test]
        public void GivenMoreRecordsThanOnePage_WhenCallingQuery_ThenHasMoreIsTrueAndNextPagePointsToTheNextPage()
        {
            serviceMock.Setup(service => service.GetPersonalLogs(It.IsAny<GetLogRequest>(), 1, 50))
                .Returns(new PagedResult<string>(["first"], 1, 50, 2, 2));

            LogCollectionToolResult result = tools.Query();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.HasMore, Is.True);
                Assert.That(result.NextPage, Is.EqualTo(2));
                Assert.That(result.TotalPages, Is.EqualTo(2));
            }

            serviceMock.VerifyAll();
        }

        [Test]
        public void GivenLastPage_WhenCallingQuery_ThenHasMoreIsFalseAndNextPageIsNull()
        {
            serviceMock.Setup(service => service.GetPersonalLogs(It.IsAny<GetLogRequest>(), 2, 50))
                .Returns(new PagedResult<string>(["last"], 2, 50, 2, 2));

            LogCollectionToolResult result = tools.Query(page: 2);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Page, Is.EqualTo(2));
                Assert.That(result.HasMore, Is.False);
                Assert.That(result.NextPage, Is.Null);
            }

            serviceMock.VerifyAll();
        }

        [Test]
        public void GivenPageSizeAboveConfiguredMaximum_WhenCallingQuery_ThenTheToolFails()
        {
            Assert.That(
                () => tools.Query(pageSize: limits.MaxPageSize + 1),
                Throws.InstanceOf<ArgumentOutOfRangeException>());

            serviceMock.VerifyNoOtherCalls();
        }

        [Test]
        public void GivenKnownIdentifier_WhenCallingGet_ThenTheFullRecordIsReturned()
        {
            GetLogByIdResponse response = BuildResponse("L000000613");
            serviceMock.Setup(service => service.GetPersonalLog("L000000613"))
                .Returns(response);

            LogToolResult result = tools.Get(" L000000613 ");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Id, Is.EqualTo(response.Id));
                Assert.That(result.Data, Is.EqualTo(response.Data));
                Assert.That(result.CreatedDateTime, Is.EqualTo(response.CreatedDateTime));
            }

            serviceMock.VerifyAll();
        }

        [Test]
        public void GivenBlankIdentifier_WhenCallingGet_ThenTheToolFailsWithoutAServiceCall()
        {
            Assert.That(() => tools.Get("  "), Throws.InstanceOf<ArgumentException>());

            serviceMock.VerifyNoOtherCalls();
        }

        [Test]
        public void GivenKnownIds_WhenCallingGetMany_ThenRecordsAreReturnedInRequestOrder()
        {
            GetLogByIdResponse first = BuildResponse("L000000613");
            GetLogByIdResponse second = BuildResponse("L000000873");
            serviceMock.Setup(service => service.GetPersonalLogsByIds(new[] { "L000000613", "L000000873" }))
                .Returns(new GetLogBatchResponse { Logs = [first, second] });

            LogBatchToolResult result = tools.GetMany(["L000000613", "L000000873"]);

            Assert.That(result.Logs.Select(log => log.Id), Is.EqualTo(["L000000613", "L000000873"]));
            serviceMock.VerifyAll();
        }

        [Test]
        public void GivenCommaSeparatedIds_WhenCallingGetMany_ThenTheyAreSplitAndTrimmed()
        {
            serviceMock.Setup(service => service.GetPersonalLogsByIds(new[] { "L000000613", "L000000873" }))
                .Returns(new GetLogBatchResponse());

            tools.GetMany([" L000000613, L000000873 "]);

            serviceMock.VerifyAll();
        }

        [Test]
        public void GivenDuplicateIds_WhenCallingGetMany_ThenEachRecordAppearsOnce()
        {
            serviceMock.Setup(service => service.GetPersonalLogsByIds(new[] { "L000000613", "L000000873" }))
                .Returns(new GetLogBatchResponse());

            tools.GetMany(["L000000613", "l000000613", "L000000873"]);

            serviceMock.VerifyAll();
        }

        [Test]
        public void GivenUnknownIds_WhenCallingGetMany_ThenMissingIdsAreReturnedWithFoundRecords()
        {
            GetLogByIdResponse response = BuildResponse("L000000613");
            serviceMock.Setup(service => service.GetPersonalLogsByIds(new[] { "L000000613", "L000000873" }))
                .Returns(new GetLogBatchResponse
                {
                    Logs = [response],
                    MissingIds = ["L000000873"]
                });

            LogBatchToolResult result = tools.GetMany(["L000000613", "L000000873"]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Logs.Select(log => log.Id), Is.EqualTo(["L000000613"]));
                Assert.That(result.MissingIds, Is.EqualTo(["L000000873"]));
            }

            serviceMock.VerifyAll();
        }

        [Test]
        public void GivenEmptyOrOverLimitIds_WhenCallingGetMany_ThenTheToolFails()
        {
            Assert.That(() => tools.GetMany([]), Throws.InstanceOf<ArgumentException>());
            Assert.That(
                () => tools.GetMany(Enumerable.Range(0, limits.MaxBatchIdentifiers + 1)
                    .Select(index => $"L{index:D9}")
                    .ToArray()),
                Throws.InstanceOf<ArgumentException>());

            serviceMock.VerifyNoOtherCalls();
        }

        [Test]
        public void GivenIdsWhoseRecordsExceedTheResponseBudget_WhenCallingGetMany_ThenOmittedIdsAreReturned()
        {
            serviceMock.Setup(service => service.GetPersonalLogsByIds(new[] { "L000000613", "L000000873" }))
                .Returns(new GetLogBatchResponse
                {
                    Logs = [BuildResponse("L000000613")],
                    OmittedIds = ["L000000873"]
                });

            LogBatchToolResult result = tools.GetMany(["L000000613", "L000000873"]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Logs.Select(log => log.Id), Is.EqualTo(["L000000613"]));
                Assert.That(result.OmittedIds, Is.EqualTo(["L000000873"]));
            }

            serviceMock.VerifyAll();
        }

        [Test]
        public void GivenFilterValueAboveTheConfiguredMaximum_WhenCallingQuery_ThenTheToolFails()
        {
            string pattern = new('x', limits.MaxSearchPatternLength + 1);

            Assert.That(
                () => tools.Query(date: pattern),
                Throws.InstanceOf<ArgumentException>());

            serviceMock.VerifyNoOtherCalls();
        }

        [Test]
        public void GivenCatastrophicFilterPattern_WhenCallingQuery_ThenTheToolPassesValidationToTheService()
        {
            serviceMock.Setup(service => service.GetPersonalLogs(
                    It.Is<GetLogRequest>(request => request.Date == "(a+)+$"),
                    1,
                    50))
                .Throws<ArgumentException>();

            Assert.That(
                () => tools.Query(date: "(a+)+$"),
                Throws.InstanceOf<ArgumentException>());

            serviceMock.VerifyAll();
        }

        [Test]
        public void GivenToolResults_WhenSerialising_ThenTheDocumentedPropertySetsAreReturned()
        {
            LogCollectionToolResult collection = new();
            LogToolResult record = new();
            LogBatchToolResult batch = new();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(GetPropertyNames(collection), Is.EqualTo(expectedCollectionProperties));
                Assert.That(GetPropertyNames(record), Is.EqualTo(expectedRecordProperties));
                Assert.That(GetPropertyNames(batch), Is.EqualTo(expectedBatchProperties));
            }
        }

        private static string[] GetPropertyNames<T>(T value)
            => [.. JsonSerializer.SerializeToElement(value, serializerOptions)
                .EnumerateObject()
                .Select(property => property.Name)];

        private static GetLogByIdResponse BuildResponse(string id) => new()
        {
            Id = id,
            Date = "2012-09-05",
            Time = "09:00",
            TimeZone = "UTC",
            Template = "Text",
            Data = new Dictionary<string, string> { ["platform"] = "Nucilandia" },
            CreatedDateTime = "2012-09-05T00:00:00Z",
            UpdatedDateTime = "2020-03-01T10:00:00Z"
        };
    }
}
