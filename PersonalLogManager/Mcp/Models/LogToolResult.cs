using System.Collections.Generic;

namespace PersonalLogManager.Mcp.Models
{
    public sealed class LogToolResult
    {
        public string Id { get; set; }

        public string Date { get; set; }

        public string Time { get; set; }

        public string TimeZone { get; set; }

        public string Template { get; set; }

        public Dictionary<string, string> Data { get; set; } = [];

        public string CreatedDateTime { get; set; }

        public string UpdatedDateTime { get; set; }
    }
}
