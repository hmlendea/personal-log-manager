# Interfaces And Contracts

## Metadata
- Purpose: Record externally and internally significant contracts.
- Scope: HTTP resource, DTO semantics, service interface, repository interface, builder factory, configuration keys, and HMAC ordering.
- Primary source areas: `PersonalLogController.cs`, `Api/Models/`, `Service/IPersonalLogService.cs`, `Service/TextBuilding/IPersonalLogTextBuilderFactory.cs`, `appsettings.json`.
- Related documents: [API Component](components/api.md), [Configuration](configuration.md), [Data Model](data-model.md), [Security](security.md).

## HTTP Contract

| Method | Route | Input | Output or effect |
|--------|-------|-------|------------------|
| POST | `/PersonalLog` | `StoreLogRequest` JSON | Success after persistence; generated identifier is observable in operation logs, not a response body defined locally |
| GET | `/PersonalLog` | `GetLogRequest` query | `GetLogResponse` with rendered `logs`, computed `count`, and pagination metadata |
| GET | `/PersonalLog/{id}` | Route identifier | `GetLogByIdResponse` |
| GET | `/PersonalLog/batch` | Repeated or comma-separated `ids` query values | `GetLogBatchResponse` with structured `logs`, `missingIds`, and `omittedIds` |
| PUT | `/PersonalLog/{id}` | `UpdateLogRequest` JSON | Success after partial update and save |
| DELETE | `/PersonalLog/{id}` | Route identifier | Success after remove and save |

The batch route accepts repeated `ids` parameters, comma-separated values, or both. Values are trimmed and de-duplicated case-insensitively while preserving first-request order. Blank segments, no identifiers, and more than `limitsSettings.maxBatchIdentifiers` distinct identifiers return 400. It returns 200 for unknown identifiers, listing them in `missingIds`; known records that exceed the response budget are listed in `omittedIds`. The literal `batch` route segment takes precedence over the `{id}` route.

All operations pass through NuciAPI authorisation and request processing. Exact generic success/error envelope behaviour belongs to NuciAPI.

## Request Semantics
`Date` is required only on create. Query count must be between `1` and `100000`. Supplying `page` or `pageSize` opts into budgeted pagination: `page` is 1-based, `pageSize` defaults to `limitsSettings.defaultPageSize`, and `pageSize` must not exceed `limitsSettings.maxPageSize`. The response reports `page`, `pageSize`, `totalCount`, `totalPages`, `hasMore`, and `nextPage`. A page beyond the last page returns an empty `logs` collection with its totals. Omitting both fields preserves the legacy `count` path, including its `1..100000` range and exemption from the response budget; its metadata reports page 1, `pageSize = count`, the returned count, zero total pages, and no continuation. Date, time, and template filters are regular expressions that the service anchors to the complete field when anchors are absent. Data filters are also anchored and case-insensitive, and every supplied key/value pair must match. Filter patterns are length-limited and timeout-bounded.

Update route identifiers override any body `Identifier`. Non-null scalar values replace stored values. Supplied dictionary keys overwrite matching values and add new keys; omitted keys remain.

## Internal Contracts
`IPersonalLogService` exposes the six use cases consumed by the controller, including ordered batch retrieval by identifiers. `IFileRepository<PersonalLogEntity>` supplies `GetAll`, `Get`, `ContainsId`, `Add`, `Update`, `Remove`, and `SaveChanges` through NuciDAL. `IPersonalLogTextBuilderFactory.BuildLogText` accepts a typed `PersonalLog` and localisation code and returns a sentence.

## HMAC Ordering
`HmacOrder` values define deterministic field order for NuciSecurity.HMAC integration. Store fields are ordered Date, Time, TimeZone, Template, Data. Query fields are Date, Time, Template, Localisation, Data, Count, Page, PageSize. Structured response fields are Id, Date, Time, TimeZone, Template, Data, CreatedDateTime, UpdatedDateTime. Pagination metadata is excluded from HMAC signing. Update request fields omit an HMAC order for `Identifier` because the route assigns it and order starts at Date.

## Configuration Contract
The recognised local keys are `dataStoreSettings:logStorePath`, `securitySettings:apiKey`, the thirteen `limitsSettings:*` keys, `languageSettings:language`, `languageSettings:isLanguageEnforced`, `mcpSettings:isEnabled`, `mcpSettings:authority`, `mcpSettings:resource`, `mcpSettings:requiredScope`, `nuciLoggerSettings:logFilePath`, and `nuciLoggerSettings:isFileOutputEnabled`. See [Configuration](configuration.md).

## Limits And Language Contract
`limitsSettings` and `languageSettings` are bound once at startup and validated before the host runs; an invalid value stops startup with `InvalidOperationException`. The limit-to-domain mapping, defaults, validation rules and reserved keys are recorded in [Configuration](configuration.md#limits-settings) and form the stable contract every read and write path must satisfy.

| Limit | Default | PLM meaning | Enforcement boundary |
|-------|---------|-------------|----------------------|
| `maxContentLength` | `20000` | Total length of a record's `data` values | Write (`POST`/`PUT`) |
| `maxTagsPerMemory` | `20` | Number of `data` keys per record | Write (`POST`/`PUT`) |
| `maxTagLength` | `64` | Length of a single `data` key | Write (`POST`/`PUT`) |
| `maxSearchPatternLength` | `256` | Length of any filter/search regular expression | Read (filters) |
| `searchTimeoutMilliseconds` | `200` | Regex match timeout for filter/search evaluation | Read (filters) |
| `maxResponseCharacters` | `24000` | Hard cap on any single response payload | Read (all responses) |
| `maxFullMemoryPageCharacters` | `21000` | Page budget for full rendered records | Read (pagination) |
| `recordMetadataReserveCharacters` | `256` | Per-record metadata estimation reserve | Read (pagination and batch) |
| `defaultPageSize` | `50` | `pageSize` used when a paginated request omits it | Read (pagination) |
| `maxPageSize` | `200` | Maximum `pageSize` | Read (pagination) |
| `maxBatchIdentifiers` | `100` | Distinct identifiers per batch, after de-duplication | Read (batch) |
| `maxSummaryLength` | `512` | Reserved; no summary is stored | None; validated positive only |
| `maxSummaryPageCharacters` | `9000` | Reserved; no metadata-only projection exists | None; validated positive only |

Limits are **write-time** constraints on the write path and bound only the response payload on the read path. `PersonalLogService` validates `POST` and `PUT` data independently of the controller, so direct service callers cannot bypass the limits. The controller maps those validation failures to HTTP 400 without mutating the repository. Reads never reject a stored record that exceeds a write-time limit, so lowering a limit cannot make existing data unreadable, and no limit changes the stored JSON schema. The reserved summary limits are validated positive at startup and never enforced.

`languageSettings` governs the advisory language expected of log data and filter values on the Model Context Protocol surface. It is distinct from the rendering `localisation` query parameter, never inspects or rewrites stored records, and has no effect on the REST surface.
