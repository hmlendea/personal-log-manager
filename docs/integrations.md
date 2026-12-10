# External Dependencies And Integrations

## Metadata
- Purpose: Describe external libraries and host boundaries that materially affect runtime behaviour.
- Scope: ASP.NET Core, Model Context Protocol, NuciAPI, NuciDAL, NuciLog, NuciSecurity.HMAC, NuciText, filesystem, and release helper.
- Primary source areas: `PersonalLogManager.csproj`, `Startup.cs`, `ServiceCollectionExtensions.cs`, `PersonalLogManager/Mcp/`, `release.sh`, integration fixture.
- Related documents: [Dependencies](dependencies.md), [Configuration](configuration.md), [Error Handling](error-handling.md), [Build And Deployment](build-and-deployment.md).

## ASP.NET Core
The Web SDK supplies hosting, configuration providers, MVC model binding, data-annotation validation, routing, static files, HTTPS redirection, CORS, and endpoint execution. The process is started by `Program` and configured by `Startup`. No internal network client is used by the application.

## NuciAPI
NuciAPI controller and middleware packages provide `NuciApiController`, `ProcessRequest`, API-key authorisation, scanner protection, exception handling, and request logging. The controller supplies `SecuritySettings.ApiKey` to the authorisation policy. Middleware is ordered before routing and endpoint execution as configured in `Startup`; exact status envelopes and scanner rules are package-owned.

## Model Context Protocol
`ModelContextProtocol.AspNetCore` supplies the optional stateless Streamable HTTP transport at `/mcp`, protected-resource metadata, authentication forwarding, and tool-host registration. `Microsoft.AspNetCore.Authentication.JwtBearer` validates the configured OAuth bearer tokens. MCP is enabled only when `mcpSettings:isEnabled` is true; authority and resource must use HTTPS, and the configured scope is enforced by the application policy. The MCP host and the REST API share the ASP.NET Core process but use independent authentication schemes.

The MCP tools call `IPersonalLogService` in-process and read the same JSON store as the REST endpoints. The transport returns structured results for `log_query`, `log_get`, and `log_get_many`; no MCP write operation is registered. When the configured authority requires discovery or signing-key retrieval, those OAuth metadata requests are an external runtime dependency of token validation; log data remains local to the application process unless the operator's deployment or client sends it elsewhere.

## NuciDAL
NuciDAL provides `EntityBase`, `IFileRepository<T>`, and `JsonRepository<T>`. Personal Log Manager supplies the entity type and path, invokes repository methods, and explicitly calls `SaveChanges`. File locking, JSON serialisation details, transaction semantics, and repository exception types are external behaviour.

## NuciLog
NuciLog and NuciLog.Core provide the injected `ILogger`, `LogInfo`, `OperationStatus`, and logger configuration. The service emits operation start, success, debug, and failure events. The repository does not redact log values locally; callers should consider the data passed as log metadata when configuring output and access.

## NuciSecurity.HMAC
`HmacOrder` attributes establish deterministic request and response field ordering for HMAC clients. The repository does not implement signature calculation or verification itself.

## NuciText
`NuciText.Normalisation` normalises generated sentences. `NuciText.Obfuscation` deobfuscates stored dictionary values before builders use them. Both are injected singleton adapters. Their algorithms, supported obfuscation format, and failure behaviour are package-owned.

## Filesystem
The host filesystem stores the JSON record file and optional operational log file. Startup creates the JSON parent directory and empty file. Operators own permissions, backup, retention, disk capacity, and protection from unauthorised access.

## Release Helper
`release.sh` accepts a version argument and downloads and executes an external maintainer script at the URL documented in `README.md`. The script is an operational trust boundary: its contents and availability are external and should be reviewed before execution.

## Retry, Timeout, Authentication, And Rate Limits
The application defines no general-purpose external network client, retry policy, cache, or rate-limit handling. When MCP is enabled, OAuth metadata and signing-key retrieval are external authentication dependencies controlled by the configured authority; the MCP filter timeout applies only to local regular-expression matching. API-key authorisation remains the REST mechanism, while OAuth bearer authorisation protects MCP. Filesystem access is the primary data dependency.
