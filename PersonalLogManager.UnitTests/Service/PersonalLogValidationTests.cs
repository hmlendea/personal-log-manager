using System.Collections.Generic;

using NUnit.Framework;

using PersonalLogManager.Service;

namespace PersonalLogManager.UnitTests.Service
{
    [TestFixture]
    public sealed class PersonalLogValidationTests
    {
        private PersonalLogLimits limits;

        [SetUp]
        public void SetUp()
        {
            limits = new PersonalLogLimits();
        }

        [Test]
        public void GivenDefaultLimits_WhenValidatingDataValueTotalAtMaximum_ThenAccepted()
        {
            Dictionary<string, string> data = new()
            {
                ["text"] = new string('a', limits.MaxContentLength)
            };

            Assert.That(() => PersonalLogValidation.ValidateContentTotal(data, limits), Throws.Nothing);
        }

        [Test]
        public void GivenDefaultLimits_WhenValidatingDataValueTotalAboveMaximum_ThenRejected()
        {
            Dictionary<string, string> data = new()
            {
                ["text"] = new string('a', limits.MaxContentLength + 1)
            };

            Assert.That(
                () => PersonalLogValidation.ValidateContentTotal(data, limits),
                Throws.ArgumentException);
        }

        [Test]
        public void GivenDefaultLimits_WhenValidatingTwentyDataKeys_ThenAccepted()
        {
            Dictionary<string, string> data = BuildData(limits.MaxTagsPerMemory);

            Assert.That(() => PersonalLogValidation.ValidateDataKeyCount(data, limits), Throws.Nothing);
        }

        [Test]
        public void GivenDefaultLimits_WhenValidatingTwentyOneDataKeys_ThenRejected()
        {
            Dictionary<string, string> data = BuildData(limits.MaxTagsPerMemory + 1);

            Assert.That(
                () => PersonalLogValidation.ValidateDataKeyCount(data, limits),
                Throws.ArgumentException);
        }

        [Test]
        public void GivenDefaultLimits_WhenValidatingADataKeyOfMaximumLength_ThenAccepted()
        {
            Dictionary<string, string> data = new()
            {
                [new string('a', limits.MaxTagLength)] = "Astora"
            };

            Assert.That(() => PersonalLogValidation.ValidateDataKeyLength(data, limits), Throws.Nothing);
        }

        [Test]
        public void GivenDefaultLimits_WhenValidatingADataKeyAboveTheMaximumLength_ThenRejected()
        {
            Dictionary<string, string> data = new()
            {
                [new string('a', limits.MaxTagLength + 1)] = "Astora"
            };

            Assert.That(
                () => PersonalLogValidation.ValidateDataKeyLength(data, limits),
                Throws.ArgumentException);
        }

        private static Dictionary<string, string> BuildData(int count)
        {
            Dictionary<string, string> data = [];

            for (int index = 0; index < count; index += 1)
            {
                data[$"key{index}"] = "value";
            }

            return data;
        }
    }
}
