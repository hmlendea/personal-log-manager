using System.Linq;

using PersonalLogManager.Api.Models;
using PersonalLogManager.Mcp.Models;
using PersonalLogManager.Service.Models;

namespace PersonalLogManager.Mcp.Mapping
{
    internal static class LogToolMappingExtensions
    {
        internal static LogToolResult ToDataObject(this GetLogByIdResponse response) => new()
        {
            Id = response.Id,
            Date = response.Date,
            Time = response.Time,
            TimeZone = response.TimeZone,
            Template = response.Template,
            Data = response.Data,
            CreatedDateTime = response.CreatedDateTime,
            UpdatedDateTime = response.UpdatedDateTime
        };

        internal static LogCollectionToolResult ToDataObject(this PagedResult<string> pagedLogs) => new()
        {
            Logs = pagedLogs.Items,
            Count = pagedLogs.Items.Count,
            Page = pagedLogs.Page,
            PageSize = pagedLogs.PageSize,
            TotalCount = pagedLogs.TotalCount,
            TotalPages = pagedLogs.TotalPages,
            HasMore = pagedLogs.HasMore,
            NextPage = pagedLogs.NextPage
        };

        internal static LogBatchToolResult ToDataObject(this GetLogBatchResponse response)
        {
            LogToolResult[] logs = [.. response.Logs.Select(log => log.ToDataObject())];

            return new()
            {
                Logs = logs,
                Count = logs.Length,
                MissingIds = response.MissingIds,
                OmittedIds = response.OmittedIds
            };
        }
    }
}
