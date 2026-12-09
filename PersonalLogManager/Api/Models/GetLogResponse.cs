using System.Collections.Generic;
using System.Linq;

using NuciAPI.Responses;
using NuciSecurity.HMAC;

namespace PersonalLogManager.Api.Models
{
    public class GetLogResponse : NuciApiSuccessResponse
    {
        [HmacOrder(1)]
        public IEnumerable<string> Logs { get; set; } = [];

        [HmacOrder(2)]
        public int Count => Logs.Count();

        [HmacIgnore]
        public int Page { get; set; } = 1;

        [HmacIgnore]
        public int PageSize { get; set; } = 1;

        [HmacIgnore]
        public int TotalCount { get; set; }

        [HmacIgnore]
        public int TotalPages { get; set; }

        [HmacIgnore]
        public bool HasMore { get; set; }

        [HmacIgnore]
        public int? NextPage { get; set; }

        public GetLogResponse()
        {
        }

        public GetLogResponse(
            IEnumerable<string> logs,
            int page,
            int pageSize,
            int totalCount,
            int totalPages)
        {
            Logs = logs;
            Page = page;
            PageSize = pageSize;
            TotalCount = totalCount;
            TotalPages = totalPages;

            if (page < totalPages)
            {
                HasMore = true;
                NextPage = page + 1;
            }
        }
    }
}
