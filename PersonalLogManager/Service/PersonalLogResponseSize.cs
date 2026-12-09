using System.Collections.Generic;

using PersonalLogManager.Api.Models;

namespace PersonalLogManager.Service
{
    public static class PersonalLogResponseSize
    {
        public static int EstimateRecordCharacters(
            GetLogByIdResponse response,
            PersonalLogLimits limits)
        {
            int characters = limits.RecordMetadataReserveCharacters;

            characters += GetLength(response.Id);
            characters += GetLength(response.Date);
            characters += GetLength(response.Time);
            characters += GetLength(response.TimeZone);
            characters += GetLength(response.Template);
            characters += GetLength(response.CreatedDateTime);
            characters += GetLength(response.UpdatedDateTime);
            characters += EstimatePropertyOverhead();

            if (response.Data is not null)
            {
                foreach (KeyValuePair<string, string> pair in response.Data)
                {
                    characters += GetLength(pair.Key);
                    characters += GetLength(pair.Value);
                    characters += EstimateDataPropertyOverhead();
                }
            }

            return characters;
        }

        private static int GetLength(string value)
        {
            if (value is null)
            {
                return 0;
            }

            return value.Length;
        }

        private static int EstimatePropertyOverhead() => 128;

        private static int EstimateDataPropertyOverhead() => 8;
    }
}
