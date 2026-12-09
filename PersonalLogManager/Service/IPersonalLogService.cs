using System.Collections.Generic;

using PersonalLogManager.Api.Models;
using PersonalLogManager.Service.Models;

namespace PersonalLogManager.Service
{
    public interface IPersonalLogService
    {
        void StorePersonalLog(StoreLogRequest request);

        GetLogResponse GetPersonalLogs(GetLogRequest request);

        PagedResult<string> GetPersonalLogs(GetLogRequest request, int page, int pageSize);

        GetLogResponse GetPersonalLogsPage(GetLogRequest request, int page, int pageSize);

        GetLogByIdResponse GetPersonalLog(string id);

        GetLogBatchResponse GetPersonalLogsByIds(IEnumerable<string> ids);

        void UpdatePersonalLog(UpdateLogRequest request);

        void DeletePersonalLog(DeleteLogRequest request);
    }
}
