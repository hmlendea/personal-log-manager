using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

using NUnit.Framework;

using PersonalLogManager.Api.Models;

namespace PersonalLogManager.UnitTests.Api.Models
{
    [TestFixture]
    public sealed class GetLogBatchRequestTests
    {
        [Test]
        public void GivenCommaSeparatedIds_WhenValidating_ThenEachSegmentIsAccepted()
        {
            GetLogBatchRequest request = new()
            {
                Ids = [" L000000613,L000000873 "]
            };

            List<ValidationResult> results = Validate(request);

            Assert.That(results, Is.Empty);
        }

        [Test]
        public void GivenEmptyIds_WhenValidating_ThenValidationFails()
        {
            GetLogBatchRequest request = new() { Ids = [] };

            List<ValidationResult> results = Validate(request);

            Assert.That(results, Has.Count.EqualTo(1));
        }

        [Test]
        public void GivenBlankIdSegment_WhenValidating_ThenValidationFails()
        {
            GetLogBatchRequest request = new() { Ids = ["L000000613, "] };

            List<ValidationResult> results = Validate(request);

            Assert.That(results, Has.Count.EqualTo(1));
        }

        private static List<ValidationResult> Validate(GetLogBatchRequest request)
            => request.Validate(new ValidationContext(request)).ToList();
    }
}
