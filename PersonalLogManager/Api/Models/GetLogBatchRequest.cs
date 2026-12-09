using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

using NuciAPI.Requests;
using NuciSecurity.HMAC;

namespace PersonalLogManager.Api.Models
{
    public class GetLogBatchRequest : NuciApiRequest, IValidatableObject
    {
        [HmacOrder(1)]
        public IEnumerable<string> Ids { get; set; } = [];

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            List<string> identifiers = [];
            IEnumerable<string> requestedIds = Ids;

            if (requestedIds is null)
            {
                requestedIds = [];
            }

            foreach (string value in requestedIds)
            {
                IEnumerable<string> segments = value?.Split(',', System.StringSplitOptions.None) ?? [null];

                foreach (string identifier in segments)
                {
                    if (identifier is null || string.IsNullOrWhiteSpace(identifier))
                    {
                        yield return new ValidationResult(
                            "Identifiers must not be blank.",
                            [nameof(Ids)]);
                        continue;
                    }

                    identifiers.Add(identifier.Trim());
                }
            }

            if (identifiers.Count == 0)
            {
                yield return new ValidationResult(
                    "At least one identifier is required.",
                    [nameof(Ids)]);
            }
        }
    }
}
