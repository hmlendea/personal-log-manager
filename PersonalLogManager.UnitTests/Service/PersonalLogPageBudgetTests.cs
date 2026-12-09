using System.Collections.Generic;

using NUnit.Framework;

using PersonalLogManager.Service;
using PersonalLogManager.Service.Models;

namespace PersonalLogManager.UnitTests.Service
{
    [TestFixture]
    public class PersonalLogPageBudgetTests
    {
        private PersonalLogLimits limits;

        [SetUp]
        public void SetUp()
        {
            limits = new PersonalLogLimits();
        }

        [Test]
        public void GivenARenderedRecord_WhenEstimatingCharacters_ThenTheMetadataReserveIsAdded()
        {
            int estimate = PersonalLogPageBudget.EstimateCharacters("log text", limits);

            Assert.That(estimate, Is.EqualTo("log text".Length + limits.RecordMetadataReserveCharacters));
        }

        [Test]
        public void GivenNoRecords_WhenGroupingIntoPages_ThenNoPagesAreReturned()
        {
            List<List<string>> pages = PersonalLogPageBudget.GroupIntoPages([], 50, limits);

            Assert.That(pages, Is.Empty);
        }

        [Test]
        public void GivenRecordsWithinTheCountCeilingAndBudget_WhenGroupingIntoPages_ThenOnePageIsReturned()
        {
            List<string> logs = ["alpha", "beta", "gamma"];

            List<List<string>> pages = PersonalLogPageBudget.GroupIntoPages(logs, 50, limits);

            Assert.That(pages, Has.Count.EqualTo(1));
            Assert.That(pages[0], Has.Count.EqualTo(3));
        }

        [Test]
        public void GivenRecordsBeyondTheCountCeiling_WhenGroupingIntoPages_ThenThePageStopsAtTheCeiling()
        {
            List<string> logs = [];
            int index = 0;

            while (index < 5)
            {
                logs.Add($"log-{index}");
                index++;
            }

            List<List<string>> pages = PersonalLogPageBudget.GroupIntoPages(logs, 2, limits);

            Assert.That(pages, Has.Count.EqualTo(3));
            Assert.That(pages[0], Has.Count.EqualTo(2));
            Assert.That(pages[1], Has.Count.EqualTo(2));
            Assert.That(pages[2], Has.Count.EqualTo(1));
        }

        [Test]
        public void GivenRecordsBeyondTheCharacterBudget_WhenGroupingIntoPages_ThenThePageStopsAtTheBudget()
        {
            limits.MaxFullMemoryPageCharacters = 300;
            limits.RecordMetadataReserveCharacters = 100;

            List<string> logs =
            [
                new string('a', 120),
                new string('b', 120),
                new string('c', 120)
            ];

            List<List<string>> pages = PersonalLogPageBudget.GroupIntoPages(logs, 50, limits);

            Assert.That(pages, Has.Count.EqualTo(3));
            Assert.That(pages[0], Has.Count.EqualTo(1));
        }

        [Test]
        public void GivenARecordLargerThanTheBudget_WhenGroupingIntoPages_ThenItOccupiesItsOwnPage()
        {
            limits.MaxFullMemoryPageCharacters = 300;
            limits.RecordMetadataReserveCharacters = 100;

            List<string> logs =
            [
                new string('a', 500),
                "small"
            ];

            List<List<string>> pages = PersonalLogPageBudget.GroupIntoPages(logs, 50, limits);

            Assert.That(pages, Has.Count.EqualTo(2));
            Assert.That(pages[0], Has.Count.EqualTo(1));
            Assert.That(pages[1], Has.Count.EqualTo(1));
        }

        [Test]
        public void GivenASinglePageOfRecords_WhenGettingPageOne_ThenEveryRecordIsReturned()
        {
            List<string> logs = ["alpha", "beta"];

            PagedResult<string> result = PersonalLogPageBudget.GetPage(logs, 1, 50, limits);

            Assert.That(result.Items, Has.Count.EqualTo(2));
            Assert.That(result.TotalCount, Is.EqualTo(2));
            Assert.That(result.TotalPages, Is.EqualTo(1));
            Assert.That(result.HasMore, Is.False);
            Assert.That(result.NextPage, Is.Null);
        }

        [Test]
        public void GivenMultiplePages_WhenGettingTheFirstPage_ThenHasMoreAndNextPageAreSet()
        {
            limits.MaxFullMemoryPageCharacters = 300;
            limits.RecordMetadataReserveCharacters = 100;

            List<string> logs =
            [
                new string('a', 120),
                new string('b', 120)
            ];

            PagedResult<string> result = PersonalLogPageBudget.GetPage(logs, 1, 50, limits);

            Assert.That(result.Items, Has.Count.EqualTo(1));
            Assert.That(result.TotalPages, Is.EqualTo(2));
            Assert.That(result.HasMore, Is.True);
            Assert.That(result.NextPage, Is.EqualTo(2));
        }

        [Test]
        public void GivenMultiplePages_WhenGettingTheLastPage_ThenHasMoreIsFalseAndNextPageIsNull()
        {
            limits.MaxFullMemoryPageCharacters = 300;
            limits.RecordMetadataReserveCharacters = 100;

            List<string> logs =
            [
                new string('a', 120),
                new string('b', 120)
            ];

            PagedResult<string> result = PersonalLogPageBudget.GetPage(logs, 2, 50, limits);

            Assert.That(result.Items, Has.Count.EqualTo(1));
            Assert.That(result.HasMore, Is.False);
            Assert.That(result.NextPage, Is.Null);
        }

        [Test]
        public void GivenAPageBeyondTheLastPage_WhenGetting_ThenTheItemsAreEmptyAndTotalsArePreserved()
        {
            limits.MaxFullMemoryPageCharacters = 300;
            limits.RecordMetadataReserveCharacters = 100;

            List<string> logs =
            [
                new string('a', 120),
                new string('b', 120)
            ];

            PagedResult<string> result = PersonalLogPageBudget.GetPage(logs, 5, 50, limits);

            Assert.That(result.Items, Is.Empty);
            Assert.That(result.TotalCount, Is.EqualTo(2));
            Assert.That(result.TotalPages, Is.EqualTo(2));
            Assert.That(result.HasMore, Is.False);
            Assert.That(result.NextPage, Is.Null);
        }

        [Test]
        public void GivenNoRecords_WhenGettingTheFirstPage_ThenTotalsAreZero()
        {
            PagedResult<string> result = PersonalLogPageBudget.GetPage([], 1, 50, limits);

            Assert.That(result.Items, Is.Empty);
            Assert.That(result.TotalCount, Is.Zero);
            Assert.That(result.TotalPages, Is.Zero);
            Assert.That(result.HasMore, Is.False);
            Assert.That(result.NextPage, Is.Null);
        }
    }
}
