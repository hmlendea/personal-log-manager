# Agent-Oriented Change Guide

## Metadata
- Purpose: Direct future modifications to the correct source, tests, registrations, and documentation.
- Scope: Common changes to this repository and their compatibility risks.
- Primary source areas: all application, test, configuration, and documentation directories.
- Related documents: [Architecture](architecture.md), [Repository Structure](repository-structure.md), [Testing](testing.md), [Documentation Maintenance](documentation-maintenance.md).

## Add Or Change An Endpoint
Start at `PersonalLogController.cs` and the relevant request/response model. Revise `IPersonalLogService` and `PersonalLogService`, then update API integration tests, [Interfaces](interfaces.md), [API Component](components/api.md), and the relevant behaviour/flow document. Preserve `ProcessRequest`, API-key authorisation, route identifier precedence, HMAC order, and Nuci error translation.

## Add A Template Or Change Rendering
Add or revise `PersonalLogTemplate`, public `Build{Template}LogText` methods in every supported localisation builder, and any base helper data-key assumptions. Add focused unit tests for English, Romanian, missing values, obfuscation, culture-sensitive numbers, and branch conditions. Revise [Text Building](components/text-building.md), [Query And Rendering](behaviour/query-and-rendering.md), [Data Model](data-model.md), and [Invariants](invariants.md).

## Add Or Change A Persistence Field
Revise `PersonalLogEntity`, transport models, mapping extensions, service copy/update logic, structured responses, and JSON compatibility tests. Determine whether old records remain readable. Update [Data Model](data-model.md), [State And Persistence](state-and-persistence.md), [Persistence Component](components/persistence.md), and configuration/migration notes if applicable. There is no migration framework to update automatically.

## Add Configuration
Add a settings property or package binding in `ServiceCollectionExtensions`, select its lifetime and default, and add an override in integration tests. Update `appsettings.json`, [Configuration](configuration.md), [Build And Deployment](build-and-deployment.md), security documentation when sensitive, and tests for missing/invalid values. Both settings classes (`LimitsSettings`, `LanguageSettings`) and the service-owned `PersonalLogLimits` snapshot are registered this way.

## Add Or Change A Limit
A limit is declared twice with identical properties and defaults: in `LimitsSettings` (`PersonalLogManager/Configuration/`) and in its service-owned mirror `PersonalLogLimits` (`PersonalLogManager/Service/`), because the two layers must not reference each other. Add the key to `appsettings.json`, bind and validate it in `ServiceCollectionExtensions`, and document it in [Configuration](configuration.md) and [Interfaces](interfaces.md). Preserve the budget relationships: `DefaultPageSize` does not exceed `MaxPageSize`, the page budgets do not exceed `MaxResponseCharacters`, and `MaxContentLength + RecordMetadataReserveCharacters` does not exceed `MaxFullMemoryPageCharacters`. Keep the reserved keys (`MaxSummaryLength`, `MaxSummaryPageCharacters`) validated positive and never enforced. The data-shaping limits are enforced on the write path by `PersonalLogValidation` (total data value length, data-key count, and data-key length) and never reject a stored record on read; add a limit to that helper and call it from both `StorePersonalLog` and `UpdatePersonalLog` when it shapes stored data. Add unit tests for binding, every default, every validation branch, and the write-path rejection.

## Add Or Change Pagination
Start at `PersonalLogController.GetPersonalLogs` (parameter normalisation, the opt-in selection, and the 400 mapping), then the `IPersonalLogService` paged members (`GetPersonalLogsPage` and the `GetPersonalLogs(request, page, pageSize)` overload), then `PersonalLogPageBudget` (ordering, estimation, greedy grouping) and `PagedResult<T>`. Preserve the pagination invariants: pagination stays opt-in so the legacy `count` path is byte-for-byte unchanged, canonical ordering is applied before rendering and grouping, a page stays within `MaxFullMemoryPageCharacters` and `MaxPageSize` records, concatenating every page reproduces the ordered matching set exactly once, and a page beyond the last page returns empty items with its totals. Keep the API layer independent of `Service.Models` by mapping the paged result through the response constructor. Update [Query And Rendering](behaviour/query-and-rendering.md), [API Component](components/api.md), [Interfaces](interfaces.md), [Invariants](invariants.md), and the pagination integration tests. The reserved `MaxSummaryLength` and `MaxSummaryPageCharacters` keys mark a future metadata-only projection; a change that implements that projection must add its limit fields and documentation and must not alter the stored JSON schema.

## Add Or Change The MCP Surface
Keep MCP read-only unless the project contract changes explicitly. Add or revise tools under `PersonalLogManager/Mcp/`, preserve constructor injection of `IPersonalLogService` and `PersonalLogLimits`, keep protocol result models independent of REST DTOs, and update the exact-tool-set protocol assertions. Document transport, OAuth scope, tool annotations, schemas, limits, structured results, privacy/data flow, and client guidance in [MCP Interface](mcp.md), [Integrations](integrations.md), [Security](security.md), [Privacy](../PRIVACY.md), and [Testing](testing.md). Run the MCP protocol integration tests and verify REST parity.

## Add An External Integration
Define the narrowest abstraction at the consuming boundary, register it in the composition root, document authentication/data/failure/timeout behaviour, and add integration tests that do not require the live system. Update [Integrations](integrations.md), [Dependencies](dependencies.md), [Architecture](architecture.md), and [Ambiguities](ambiguities-and-open-questions.md) when package behaviour remains external.

## Modify Validation Or Error Handling
Inspect data annotations, controller processing, service guards, mapping, and Nuci exception middleware. Add regression tests at the nearest observable boundary, including successful and failure branches. Update [Interfaces](interfaces.md), [Error Handling](error-handling.md), [Security](security.md), and affected behaviour flows.

## Modify Deployment Or Release
Inspect project files, `appsettings.json`, `release.sh`, and host startup. Test restore/build/run assumptions. Update [Build And Deployment](build-and-deployment.md), [Configuration](configuration.md), [Integrations](integrations.md), and the root README when user-facing commands change.

## Common Omissions
Do not add an enum value without builder methods. Do not change a DTO without HMAC order and integration review. Do not assume null means clear during update. Do not add a persistence field without mapping. Do not rely on query rendering to validate records written by create. Do not claim atomic id uniqueness or multi-process safety without changing the repository boundary and tests.
