using System.Collections.Generic;

namespace PersonalLogManager.Mcp.Models
{
    public sealed class LogBatchToolResult
    {
        public IEnumerable<LogToolResult> Logs { get; set; } = [];

        public int Count { get; set; }

        public IEnumerable<string> MissingIds { get; set; } = [];

        public IEnumerable<string> OmittedIds { get; set; } = [];
    }
}
