# Application Service Component

## Metadata
- Purpose: Describe `IPersonalLogService` and `PersonalLogService`, the use-case orchestration centre.
- Scope: Create, query, retrieve, update, delete, filtering, ordering, identifier generation, mapping invocation, and operation logging.
- Primary source areas: `PersonalLogManager/Service/IPersonalLogService.cs`, `PersonalLogManager/Service/PersonalLogService.cs`, `PersonalLogManager/Logging/`.
- Related documents: [Log Capability](../behaviour/log-capability.md), [Query And Rendering](../behaviour/query-and-rendering.md), [Persistence Component](persistence.md), [Error Handling](../error-handling.md).

## Responsibilities
`PersonalLogService` coordinates all five application operations. It creates persistence entities, generates a unique-looking identifier, calls repository methods, applies anchored regex filters, orders and limits records, invokes mapping and text rendering, merges update data, sets timestamps, and records `Started`, `Success`, and `Failure` operation events through NuciLog.

It intentionally does not own HTTP routing, request authorisation, JSON serialisation, file format mechanics, or language-specific template prose.

## Dependencies And Lifetime
The service receives `IPersonalLogTextBuilderFactory`, `IFileRepository<PersonalLogEntity>`, and Nuci `ILogger` by constructor injection. It is registered as a singleton. Its `Random` instance is consequently shared by all requests in the process. The repository and logger are also singleton registrations.

## Operation Semantics

- `StorePersonalLog`: logs request metadata and aggregate data size, validates the configured data limits, generates an unused `L` plus nine-digit identifier by repeatedly calling `ContainsId`, adds an entity, stores an ISO `DateTime.UtcNow` timestamp, and calls `SaveChanges`.
- `GetPersonalLogs`: loads `GetAll`, applies optional date/time/template anchored case-sensitive regex filters (bounded by `maxSearchPatternLength` and `searchTimeoutMilliseconds`) and all data filters with case-insensitive matching, logs the pre-order result count, sorts date and time descending then template and creation timestamp ascending, takes `Count`, and renders each result.
- `GetPersonalLogs(request, page, pageSize)`: validates the page and page size against the injected `PersonalLogLimits`, renders the canonically ordered matching set once, groups rendered records into pages by the page size ceiling (`maxPageSize`) and the character budget (`maxFullMemoryPageCharacters`, record estimate `renderedText.Length + recordMetadataReserveCharacters`), and returns a `PagedResult<string>` with the page items plus `page`, `pageSize`, `totalCount`, `totalPages`, `hasMore` and `nextPage`.
- `GetPersonalLog`: calls `Get(id)` and maps the entity into `GetLogByIdResponse`, replacing null data with an empty dictionary.
- `GetPersonalLogsByIds`: trims and case-insensitively de-duplicates identifiers while preserving request order, enforces `maxBatchIdentifiers`, classifies missing records, and includes found records until `maxResponseCharacters` is reached; remaining found identifiers are reported as omitted.
- `UpdatePersonalLog`: validates incoming data keys, gets the entity, applies only non-null scalar request values, merges supplied data, validates the resulting data totals and key count, sets `UpdatedDT`, and calls `Update` and `SaveChanges`.
- `DeletePersonalLog`: calls `Remove(id)` and `SaveChanges`.

## Paged Query Semantics

- The legacy `GetPersonalLogs(request)` path keeps the existing `Take(Count)` behaviour; it stays exempt from the response budget.
- The paged overload is the only budgeted path: page numbers must be at least 1 and the page size at least 1 and at most `limitsSettings.maxPageSize`, otherwise `ArgumentOutOfRangeException` is thrown.
- Pagination is opt-in via the explicit `page` and `pageSize` arguments; the caller chooses them. The default `pageSize` for the paged overload comes from `limitsSettings.defaultPageSize` when not supplied by the caller, but the paged overload takes both values explicitly.
- Canonical ordering is applied before rendering, and pages are grouped from the rendered text lengths, so concatenating all pages reproduces the ordered set exactly.
- Filter patterns are validated against `maxSearchPatternLength` before compilation and compiled with the configured `searchTimeoutMilliseconds`; invalid syntax and match timeouts surface as `ArgumentException`-derived failures.
- Batch response size is estimated without JSON serialisation by summing structured field lengths, JSON overhead, and `recordMetadataReserveCharacters`; the estimate is intentionally conservative.

## Important Internal Rules
`DoesFieldMatch` adds `^` and `$` when absent, so a caller's unanchored pattern still has to match the complete field. Data filters are conjunctive because each dictionary pair adds another `Where`. `BuildLogTexts` catches rendering failures and wraps them with the last record identifier.

The service does not validate template names during storage, parse dates or times before persistence, retry repository operations, or establish atomic uniqueness between identifier probing and insertion. These are documented in [Invariants](../invariants.md) and [Ambiguities](../ambiguities-and-open-questions.md).
