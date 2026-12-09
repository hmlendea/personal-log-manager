using System.Collections.Generic;
using System.Linq;

using NuciAPI.Responses;
using NuciSecurity.HMAC;

namespace PersonalLogManager.Api.Models
{
    public class GetLogBatchResponse : NuciApiSuccessResponse
    {
        [HmacOrder(1)]
        public IEnumerable<GetLogByIdResponse> Logs { get; set; } = [];

        [HmacIgnore]
        public int Count => Logs.Count();

        [HmacIgnore]
        public IEnumerable<string> MissingIds { get; set; } = [];

        [HmacIgnore]
        public IEnumerable<string> OmittedIds { get; set; } = [];
    }
}
