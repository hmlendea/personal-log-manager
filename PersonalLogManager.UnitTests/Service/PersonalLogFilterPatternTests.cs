using System;
using System.Text.RegularExpressions;

using NUnit.Framework;

using PersonalLogManager.Service;

namespace PersonalLogManager.UnitTests.Service
{
    [TestFixture]
    public class PersonalLogFilterPatternTests
    {
        private PersonalLogLimits limits;

        [SetUp]
        public void SetUp()
        {
            limits = new PersonalLogLimits();
        }

        [Test]
        public void GivenAnAnchoredPattern_WhenAnchoring_ThenTheAnchorsAreRetained()
        {
            string anchored = PersonalLogFilterPattern.Anchor("^exact$");

            Assert.That(anchored, Is.EqualTo("^exact$"));
        }

        [Test]
        public void GivenAnUnanchoredPattern_WhenAnchoring_ThenBothAnchorsAreAdded()
        {
            string anchored = PersonalLogFilterPattern.Anchor("partial");

            Assert.That(anchored, Is.EqualTo("^partial$"));
        }

        [Test]
        public void GivenAStartAnchoredPattern_WhenAnchoring_ThenOnlyTheEndAnchorIsAdded()
        {
            string anchored = PersonalLogFilterPattern.Anchor("^partial");

            Assert.That(anchored, Is.EqualTo("^partial$"));
        }

        [Test]
        public void GivenMatchingInput_WhenMatching_ThenTrueIsReturned()
        {
            PersonalLogFilterPattern pattern = PersonalLogFilterPattern.Create(
                "2012-09-05",
                RegexOptions.None,
                limits);

            Assert.That(pattern.IsMatch("2012-09-05"), Is.True);
        }

        [Test]
        public void GivenANonMatchingInput_WhenMatching_ThenFalseIsReturned()
        {
            PersonalLogFilterPattern pattern = PersonalLogFilterPattern.Create(
                "2012-09-05",
                RegexOptions.None,
                limits);

            Assert.That(pattern.IsMatch("2020-03-01"), Is.False);
        }

        [Test]
        public void GivenAPartialMatch_WhenMatching_ThenTheAnchorsRejectIt()
        {
            PersonalLogFilterPattern pattern = PersonalLogFilterPattern.Create(
                "2012",
                RegexOptions.None,
                limits);

            Assert.That(pattern.IsMatch("2012-09-05"), Is.False);
        }

        [Test]
        public void GivenACaseInsensitivePattern_WhenMatching_ThenCaseIsIgnored()
        {
            PersonalLogFilterPattern pattern = PersonalLogFilterPattern.Create(
                "nucilandia",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                limits);

            Assert.That(pattern.IsMatch("Nucilandia"), Is.True);
        }

        [Test]
        public void GivenNullInput_WhenMatching_ThenFalseIsReturned()
        {
            PersonalLogFilterPattern pattern = PersonalLogFilterPattern.Create(
                "pattern",
                RegexOptions.None,
                limits);

            Assert.That(pattern.IsMatch(null), Is.False);
        }

        [Test]
        public void GivenAPatternAboveTheMaximumLength_WhenCreating_ThenArgumentExceptionIsThrown()
        {
            limits.MaxSearchPatternLength = 4;

            Assert.That(
                () => PersonalLogFilterPattern.Create("pattern", RegexOptions.None, limits),
                Throws.ArgumentException);
        }

        [Test]
        public void GivenAPatternAtTheMaximumLength_WhenCreating_ThenItIsAccepted()
        {
            limits.MaxSearchPatternLength = 4;

            PersonalLogFilterPattern pattern = PersonalLogFilterPattern.Create("abcd", RegexOptions.None, limits);

            Assert.That(pattern.IsMatch("abcd"), Is.True);
        }

        [Test]
        public void GivenAnInvalidPattern_WhenCreating_ThenArgumentExceptionIsThrown()
        {
            Assert.That(
                () => PersonalLogFilterPattern.Create("[unclosed", RegexOptions.None, limits),
                Throws.ArgumentException);
        }

        [Test]
        public void GivenACatastrophicPattern_WhenMatching_ThenTheTimeoutIsEnforced()
        {
            limits.SearchTimeoutMilliseconds = 50;

            PersonalLogFilterPattern pattern = PersonalLogFilterPattern.Create(
                "(a+)+$",
                RegexOptions.None,
                limits);

            string input = new string('a', 100) + "!";

            Assert.That(
                () => pattern.IsMatch(input),
                Throws.ArgumentException);
        }
    }
}
