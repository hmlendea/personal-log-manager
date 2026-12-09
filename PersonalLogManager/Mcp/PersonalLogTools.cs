using ModelContextProtocol.Server;

using PersonalLogManager.Service;

namespace PersonalLogManager.Mcp
{
    [McpServerToolType]
    public sealed class PersonalLogTools
    {
        public PersonalLogTools(IPersonalLogService service, PersonalLogLimits limits)
        {
            Service = service;
            Limits = limits;
        }

        private IPersonalLogService Service { get; }

        private PersonalLogLimits Limits { get; }
    }
}
