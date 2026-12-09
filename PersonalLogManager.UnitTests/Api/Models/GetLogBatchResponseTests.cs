using System.Collections.Generic;

using NUnit.Framework;

using PersonalLogManager.Api.Models;

namespace PersonalLogManager.UnitTests.Api.Models
{
    [TestFixture]
    public sealed class GetLogBatchResponseTests
    {
        [Test]
        public void GivenBatchValues_WhenConstructingResponse_ThenAllCollectionsAreMapped()
        {
            GetLogByIdResponse record = new() { Id = "L000000613" };
            GetLogBatchResponse response = new()
            {
                Logs = [record],
                MissingIds = ["L000000873"],
                OmittedIds = ["L000001024"]
            };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Logs, Is.EqualTo([record]));
                Assert.That(response.Count, Is.EqualTo(1));
                Assert.That(response.MissingIds, Is.EqualTo(["L000000873"]));
                Assert.That(response.OmittedIds, Is.EqualTo(["L000001024"]));
            }
        }

        [Test]
        public void GivenDefaultResponse_WhenConstructing_ThenCollectionsAreEmpty()
        {
            GetLogBatchResponse response = new();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Logs, Is.Empty);
                Assert.That(response.Count, Is.Zero);
                Assert.That(response.MissingIds, Is.Empty);
                Assert.That(response.OmittedIds, Is.Empty);
            }
        }
    }
}
