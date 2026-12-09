using System.Collections.Generic;

using NUnit.Framework;

using PersonalLogManager.Api.Models;

namespace PersonalLogManager.UnitTests.Api.Models
{
    [TestFixture]
    public class GetLogResponseTests
    {
        [Test]
        public void GivenPagedValues_WhenConstructingResponse_ThenMetadataIncludingHasMoreAndNextPageIsMapped()
        {
            GetLogResponse response = new(
                ["log one", "log two"],
                1,
                2,
                6,
                3);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Logs, Has.Exactly(2).Items);
                Assert.That(response.Count, Is.EqualTo(2));
                Assert.That(response.Page, Is.EqualTo(1));
                Assert.That(response.PageSize, Is.EqualTo(2));
                Assert.That(response.TotalCount, Is.EqualTo(6));
                Assert.That(response.TotalPages, Is.EqualTo(3));
                Assert.That(response.HasMore, Is.True);
                Assert.That(response.NextPage, Is.EqualTo(2));
            }
        }

        [Test]
        public void GivenLastPageValues_WhenConstructingResponse_ThenNextPageIsNullAndHasMoreIsFalse()
        {
            GetLogResponse response = new(
                ["log one"],
                3,
                2,
                6,
                3);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Page, Is.EqualTo(3));
                Assert.That(response.TotalPages, Is.EqualTo(3));
                Assert.That(response.HasMore, Is.False);
                Assert.That(response.NextPage, Is.Null);
            }
        }

        [Test]
        public void GivenEmptyPageValues_WhenConstructingResponse_ThenTotalsAndCountAreZero()
        {
            GetLogResponse response = new(
                [],
                1,
                50,
                0,
                0);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Logs, Is.Empty);
                Assert.That(response.Count, Is.Zero);
                Assert.That(response.TotalCount, Is.Zero);
                Assert.That(response.TotalPages, Is.Zero);
                Assert.That(response.HasMore, Is.False);
                Assert.That(response.NextPage, Is.Null);
            }
        }

        [Test]
        public void GivenLegacyValues_WhenConstructingResponse_ThenNoContinuationIsOffered()
        {
            GetLogResponse response = new(
                ["log one", "log two"],
                1,
                2,
                2,
                0);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Page, Is.EqualTo(1));
                Assert.That(response.PageSize, Is.EqualTo(2));
                Assert.That(response.TotalCount, Is.EqualTo(2));
                Assert.That(response.TotalPages, Is.Zero);
                Assert.That(response.HasMore, Is.False);
                Assert.That(response.NextPage, Is.Null);
            }
        }

        [Test]
        public void GivenAnEmptyDefaultResponse_WhenInspectingMetadata_ThenTheDocumentedDefaultsAreUsed()
        {
            GetLogResponse response = new();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Logs, Is.Empty);
                Assert.That(response.Count, Is.Zero);
                Assert.That(response.Page, Is.EqualTo(1));
                Assert.That(response.PageSize, Is.EqualTo(1));
                Assert.That(response.TotalCount, Is.Zero);
                Assert.That(response.TotalPages, Is.Zero);
                Assert.That(response.HasMore, Is.False);
                Assert.That(response.NextPage, Is.Null);
            }
        }

        [Test]
        public void GivenPagedValues_WhenConstructingResponse_ThenTheLogsSequenceIsPreserved()
        {
            List<string> logs = ["first", "second", "third"];

            GetLogResponse response = new(logs, 2, 3, 7, 3);

            Assert.That(response.Logs, Is.EqualTo(logs));
        }
    }
}
