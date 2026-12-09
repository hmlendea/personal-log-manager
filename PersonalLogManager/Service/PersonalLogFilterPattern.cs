using System;
using System.Text.RegularExpressions;

namespace PersonalLogManager.Service
{
    public sealed class PersonalLogFilterPattern
    {
        private readonly Regex regex;

        private PersonalLogFilterPattern(Regex regex)
        {
            this.regex = regex;
        }

        public static PersonalLogFilterPattern Create(
            string pattern,
            RegexOptions options,
            PersonalLogLimits limits)
        {
            ValidatePattern(pattern, limits);

            Regex compiled = Compile(Anchor(pattern), options, limits);

            return new PersonalLogFilterPattern(compiled);
        }

        public bool IsMatch(string input)
        {
            if (input is null)
            {
                return false;
            }

            try
            {
                return regex.IsMatch(input);
            }
            catch (RegexMatchTimeoutException exception)
            {
                throw new ArgumentException(
                    "The filter pattern is too expensive to evaluate.",
                    exception);
            }
        }

        public static string Anchor(string pattern)
        {
            string anchoredPattern = pattern;

            if (!anchoredPattern.StartsWith("^"))
            {
                anchoredPattern = "^" + pattern;
            }

            if (!anchoredPattern.EndsWith("$"))
            {
                anchoredPattern += "$";
            }

            return anchoredPattern;
        }

        private static Regex Compile(string anchoredPattern, RegexOptions options, PersonalLogLimits limits)
        {
            try
            {
                return new Regex(
                    anchoredPattern,
                    options,
                    TimeSpan.FromMilliseconds(limits.SearchTimeoutMilliseconds));
            }
            catch (ArgumentException exception)
            {
                throw new ArgumentException(
                    "The filter pattern is not a valid regular expression.",
                    exception);
            }
        }

        private static void ValidatePattern(string pattern, PersonalLogLimits limits)
        {
            if (pattern is null)
            {
                throw new ArgumentException("The filter pattern is required.");
            }

            if (pattern.Length > limits.MaxSearchPatternLength)
            {
                throw new ArgumentException(
                    "The filter pattern exceeds the configured maximum length.");
            }
        }
    }
}
