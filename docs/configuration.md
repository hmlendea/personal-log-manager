# Configuration

## Metadata
- Purpose: Inventory configuration sources, keys, defaults, binding, and consumers.
- Scope: ASP.NET Core configuration, application settings, Nuci logger settings, limit settings, language settings, test overrides, and secret handling.
- Primary source areas: `appsettings.json`, `ServiceCollectionExtensions.cs`, `Startup.cs`, `DataStoreSettings.cs`, `SecuritySettings.cs`, `LimitsSettings.cs`, `PersonalLogLimits.cs`, `LanguageSettings.cs`, `McpSettings.cs`, `McpAuthenticationExtensions.cs`, integration fixture.
- Related documents: [Security](security.md), [Build And Deployment](build-and-deployment.md), [Architecture](architecture.md).

## Sources And Precedence
`Program.CreateHostBuilder` uses `Host.CreateDefaultBuilder`, so standard ASP.NET Core providers supply configuration. `ServiceCollectionExtensions.AddConfigurations` binds the `dataStoreSettings`, `securitySettings`, `limitsSettings` and `languageSettings` sections, and `McpAuthenticationExtensions.AddMcpAuthentication` binds the `mcpSettings` section. Nuci logger settings are registered through `AddNuciLoggerSettings(Configuration)`. Integration tests add an in-memory provider through `WebApplicationFactory` configuration and thereby override the default file values.

The source does not define a custom precedence mechanism, command-line parser, feature-flag system, or environment-variable names. Standard host provider precedence applies.

## Keys

| Section/key | Default in `appsettings.json` | Consumer | Behaviour |
|-------------|-------------------------------|----------|-----------|
| `dataStoreSettings:logStorePath` | `Data/logs.json` | `Startup`, `JsonRepository` registration | Store file path; startup creates directory/file |
| `mcpSettings:isEnabled` | `false` | MCP endpoint mapping | Enables the OAuth-protected `/mcp` endpoint |
| `mcpSettings:authority` | Empty | MCP bearer authentication | HTTPS OAuth authority; required when MCP is enabled |
| `mcpSettings:resource` | Empty | MCP bearer authentication | HTTPS protected resource identifier; required when MCP is enabled |
| `mcpSettings:requiredScope` | `logs` | MCP authorisation policy | Scope required by MCP requests |
| `mcpSettings` | `McpSettings` singleton | `McpAuthenticationExtensions` and `Startup` | MCP transport and endpoint configuration |
| `securitySettings:apiKey` | Placeholder `[[PERSONAL_LOG_MANAGER_API_KEY]]` | `PersonalLogController` | Expected NuciAPI API key |
| `limitsSettings:maxContentLength` | `20000` | `PersonalLogLimits` snapshot | Maximum total length of a record's `data` values |
| `limitsSettings:maxSummaryLength` | `512` | `PersonalLogLimits` snapshot | Reserved; validated positive only |
| `limitsSettings:maxResponseCharacters` | `24000` | `PersonalLogLimits` snapshot | Hard cap on any single response payload |
| `limitsSettings:maxFullMemoryPageCharacters` | `21000` | `PersonalLogLimits` snapshot | Page budget for full records |
| `limitsSettings:maxSummaryPageCharacters` | `9000` | `PersonalLogLimits` snapshot | Reserved; validated positive only |
| `limitsSettings:recordMetadataReserveCharacters` | `256` | `PersonalLogLimits` snapshot | Per-record metadata estimation reserve |
| `limitsSettings:maxTagsPerMemory` | `20` | `PersonalLogLimits` snapshot | Maximum number of `data` keys per record |
| `limitsSettings:maxTagLength` | `64` | `PersonalLogLimits` snapshot | Maximum `data` key length |
| `limitsSettings:defaultPageSize` | `50` | `PersonalLogLimits` snapshot | Default `pageSize` |
| `limitsSettings:maxPageSize` | `200` | `PersonalLogLimits` snapshot | Maximum `pageSize` |
| `limitsSettings:maxBatchIdentifiers` | `100` | `PersonalLogLimits` snapshot | Maximum distinct batch identifiers |
| `limitsSettings:maxSearchPatternLength` | `256` | `PersonalLogLimits` snapshot | Maximum filter/search pattern length |
| `limitsSettings:searchTimeoutMilliseconds` | `200` | `PersonalLogLimits` snapshot | Filter/search regex match timeout |
| `languageSettings:language` | `British English` | `LanguageSettings` singleton | Language enforced for MCP log data and filter values |
| `languageSettings:isLanguageEnforced` | `true` | `LanguageSettings` singleton | Enables or disables the advisory MCP language enforcement |
| `nuciLoggerSettings:logFilePath` | `logfile.log` | NuciLogger | File destination when file output is active |
| `nuciLoggerSettings:isFileOutputEnabled` | `true` | NuciLogger | Enables or disables configured file output |

No genuine secret is present in the repository. Deployment must supply the API key through protected configuration rather than commit it.

## Limits Settings

`limitsSettings` bounds the size, count and timing ceilings applied to record payloads, rendered pages, batch retrieval, and filter inputs. The thirteen keys and their defaults mirror the framework shared with `nuxai-memory-store`, preserving configuration parity.

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `MaxContentLength` | integer | `20000` | Maximum total character length of a record's `data` values |
| `MaxSummaryLength` | integer | `512` | Reserved; PLM stores no summary, validated positive only |
| `MaxResponseCharacters` | integer | `24000` | Hard cap on any single response payload |
| `MaxFullMemoryPageCharacters` | integer | `21000` | Page budget for full records |
| `MaxSummaryPageCharacters` | integer | `9000` | Reserved; no separate lean projection exists yet |
| `RecordMetadataReserveCharacters` | integer | `256` | Per-record metadata estimation reserve when grouping pages |
| `MaxTagsPerMemory` | integer | `20` | Maximum number of `data` keys per record |
| `MaxTagLength` | integer | `64` | Maximum `data` key length |
| `DefaultPageSize` | integer | `50` | Default `pageSize` when a paginated request omits it |
| `MaxPageSize` | integer | `200` | Maximum `pageSize` |
| `MaxBatchIdentifiers` | integer | `100` | Maximum distinct identifiers per batch after de-duplication |
| `MaxSearchPatternLength` | integer | `256` | Maximum length of any filter or search regular expression |
| `SearchTimeoutMilliseconds` | integer | `200` | Regex match timeout for every filter/search evaluation |

### Limit-to-domain mapping

`maxContentLength` maps to the total length of a record's `data` values; `maxTagsPerMemory` and `maxTagLength` map to the number of `data` keys and their length. Two keys are **reserved** because PLM has no equivalent concept: `maxSummaryLength` (no summary) and `maxSummaryPageCharacters` (no separate lean projection). Reserved keys are validated positive at startup and never enforced; they preserve schema parity and mark the extension point for a future metadata-only projection.

The stable limit-to-domain contract, including the boundary each limit governs, is:

| Limit | Default | PLM meaning | Enforcement boundary |
|-------|---------|-------------|----------------------|
| `maxContentLength` | `20000` | Total length of a record's `data` values | Write (`POST`/`PUT`) |
| `maxSummaryLength` | `512` | Reserved; no summary is stored | None; validated positive only |
| `maxResponseCharacters` | `24000` | Hard cap on any single response payload | Read (all responses) |
| `maxFullMemoryPageCharacters` | `21000` | Page budget for full rendered records | Read (pagination) |
| `maxSummaryPageCharacters` | `9000` | Reserved; no metadata-only projection exists | None; validated positive only |
| `recordMetadataReserveCharacters` | `256` | Per-record metadata estimation reserve | Read (pagination and batch) |
| `maxTagsPerMemory` | `20` | Number of `data` keys per record | Write (`POST`/`PUT`) |
| `maxTagLength` | `64` | Length of a single `data` key | Write (`POST`/`PUT`) |
| `defaultPageSize` | `50` | `pageSize` used when a paginated request omits it | Read (pagination) |
| `maxPageSize` | `200` | Maximum `pageSize` | Read (pagination) |
| `maxBatchIdentifiers` | `100` | Distinct identifiers per batch, after de-duplication | Read (batch) |
| `maxSearchPatternLength` | `256` | Length of any filter/search regular expression | Read (filters) |
| `searchTimeoutMilliseconds` | `200` | Regex match timeout for filter/search evaluation | Read (filters) |

The service enforces the three data-shaping limits on `POST` and `PUT`. Binding and startup validation remain active for every limit, while the two reserved summary limits are never enforced.

### Environment variables

Every property maps through the `LimitsSettings__` prefix, for example `LimitsSettings__DefaultPageSize=50` and `LimitsSettings__MaxPageSize=200`.

### Validation

`ServiceCollectionExtensions.ValidateLimits` rejects invalid configuration at startup with `InvalidOperationException`, mirroring the reference framework:

- every length/count limit is greater than zero;
- `DefaultPageSize` does not exceed `MaxPageSize`;
- `MaxFullMemoryPageCharacters` and `MaxSummaryPageCharacters` do not exceed `MaxResponseCharacters`;
- `MaxContentLength + RecordMetadataReserveCharacters` does not exceed `MaxFullMemoryPageCharacters` (defaults: 20,000 + 256 ≤ 21,000), so a single record always fits inside one page;
- `SearchTimeoutMilliseconds` is between 1 and 5,000 inclusive.

Raising `MaxContentLength` therefore requires raising the page and response budgets in step.

### Enforcement and reload

Limits are bound once at startup into a `PersonalLogLimits` singleton; changing them requires an application restart. They are **write-time** constraints: reads never reject a record that exceeds a limit, so limits can be lowered safely without making existing data unreadable, and no limit changes the stored JSON schema. The service validates independently of the controller, so direct service callers cannot bypass the limits.

## Language Settings

`languageSettings` configures the advisory language enforced for the Model Context Protocol (MCP) surface. It is distinct from the rendering `localisation` query parameter: `localisation` selects the English or Romanian natural-language text builder, whereas `languageSettings` governs the language expected of log data and filter values. The section is named `languageSettings` rather than the reference framework's `memorySettings` because PLM has no memory concept.

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `Language` | string | `British English` | Language that log data and filter values must use |
| `IsLanguageEnforced` | boolean | `true` | Enables or disables the advisory language enforcement |

### Environment variables

Every property maps through the `LanguageSettings__` prefix, for example `LanguageSettings__Language=British English` and `LanguageSettings__IsLanguageEnforced=false`.

### Validation

`ServiceCollectionExtensions.ValidateLanguageSettings` rejects invalid configuration at startup with `InvalidOperationException` when `IsLanguageEnforced` is `true` and `Language` is blank. Enforcement may be disabled with a blank `Language` value without preventing startup.

### Enforcement and reload

Language settings are bound once at startup into a `LanguageSettings` singleton; changing them requires an application restart. Enforcement is advisory only: it appends a language sentence to the descriptions of language-sensitive MCP tools at tool-listing time and never inspects or rewrites stored records. It has no effect on the REST surface or on the rendering `localisation` parameter.

## MCP Settings

`mcpSettings` configures the optional Model Context Protocol (MCP) surface. MCP is disabled by default; when enabled it is exposed over stateless Streamable HTTP at `/mcp` and protected by OAuth 2.1 bearer tokens through the `McpAccess` authorisation policy. MCP never accepts the REST API key.

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `IsEnabled` | boolean | `false` | Enables the OAuth-protected `/mcp` endpoint |
| `Authority` | string | Empty | HTTPS OAuth authority that issues the bearer tokens |
| `Resource` | string | Empty | HTTPS protected-resource identifier required as the token audience |
| `RequiredScope` | string | `logs` | Scope that a token must grant to reach the MCP endpoint |

### Environment variables

Every property maps through the `McpSettings__` prefix, for example `McpSettings__IsEnabled=true` and `McpSettings__RequiredScope=logs`.

### Validation

`McpAuthenticationExtensions.AddMcpAuthentication` binds, registers and, when `IsEnabled` is `true`, validates the settings at startup. Configuration is rejected with `InvalidOperationException` when the authority or resource is not an absolute HTTPS URI, and with `ArgumentException` when `RequiredScope` is blank. When MCP is disabled the settings are registered but not validated, so an empty authority and resource remain acceptable.

### Enforcement and reload

The `McpBearer` JWT bearer scheme validates issuer, audience, lifetime and signature with no clock skew and maps claims without the inbound-claim transformation, so the scope claim is read verbatim. MCP settings are bound once at startup; changing them requires an application restart. When `IsEnabled` is `false`, the `/mcp` endpoint is not mapped at all and requests receive 404.

## Validation And Failure
`Startup.CreateStoreIfMissing` rejects a null or whitespace path with `ArgumentException`. Directory creation and file creation can fail due to permissions, invalid paths, or filesystem state. `DataStoreSettings` and `SecuritySettings` properties have no local validation attributes. Missing or unsuitable security configuration is therefore partly delegated to NuciAPI authorisation behaviour. `LimitsSettings` is validated at startup and rejected with `InvalidOperationException` on any invalid value or unsatisfied budget relationship. `LanguageSettings` is validated at startup and rejected with `InvalidOperationException` when enforcement is enabled without a language.

## Test Configuration
`PersonalLogApiFixture` uses unique temporary paths for JSON and logs, injects the integration API key, disables file logging, and selects the `Testing` environment. It also supplies a forwarded-for header and bearer authorisation header. A second constructor accepts configuration overrides so tests can supply custom `limitsSettings` and `languageSettings` values, and the `Services` property exposes the resolved provider. Fixture disposal removes the temporary store directory.

## Configuration Change Guidance
Adding a setting requires a bound model or package configuration registration, a consumer registration/lifetime decision, default documentation, deployment guidance, and tests with explicit override values. Review [Change Guide](change-guide.md) and [Documentation Maintenance](documentation-maintenance.md).
