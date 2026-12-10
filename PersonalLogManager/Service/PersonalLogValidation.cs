using System;
using System.Collections.Generic;

namespace PersonalLogManager.Service
{
    public static class PersonalLogValidation
    {
        public static void ValidateData(Dictionary<string, string> data, PersonalLogLimits limits)
        {
            ValidateContentTotal(data, limits);
            ValidateDataKeyCount(data, limits);
            ValidateDataKeyLength(data, limits);
        }

        public static void ValidateContentTotal(Dictionary<string, string> data, PersonalLogLimits limits)
        {
            if (GetContentLength(data) > limits.MaxContentLength)
            {
                throw new ArgumentException(
                    $"The total length of the data values must not exceed {limits.MaxContentLength}.",
                    nameof(data));
            }
        }

        public static void ValidateDataKeyCount(Dictionary<string, string> data, PersonalLogLimits limits)
        {
            if (GetDataKeyCount(data) > limits.MaxTagsPerMemory)
            {
                throw new ArgumentException(
                    $"The number of data keys must not exceed {limits.MaxTagsPerMemory}.",
                    nameof(data));
            }
        }

        public static void ValidateDataKeyLength(Dictionary<string, string> data, PersonalLogLimits limits)
        {
            if (data is null)
            {
                return;
            }

            foreach (string key in data.Keys)
            {
                if (key.Length > limits.MaxTagLength)
                {
                    throw new ArgumentException(
                        $"A data key must not exceed {limits.MaxTagLength} characters.",
                        nameof(data));
                }
            }
        }

        public static int GetContentLength(Dictionary<string, string> data)
        {
            if (data is null)
            {
                return 0;
            }

            int length = 0;

            foreach (string value in data.Values)
            {
                if (value is not null)
                {
                    length += value.Length;
                }
            }

            return length;
        }

        public static int GetDataKeyCount(Dictionary<string, string> data)
        {
            if (data is null)
            {
                return 0;
            }

            return data.Count;
        }
    }
}
