# Query And Rendering Behaviour

## Metadata
- Purpose: Preserve the detailed selection, ordering, mapping, localisation, and template dispatch algorithm.
- Scope: `GetPersonalLogs`, filter helpers, mapping, text factory, base helpers, and concrete builders.
- Primary source areas: `PersonalLogService.cs`, `PersonalLogMappingExtensions.cs`, `PersonalLogTextBuilderFactory.cs`, `PersonalLogTextBuilderBase.cs`, localisation builders.
- Related documents: [Text Building Component](../components/text-building.md), [Data Model](../data-model.md), [Log Capability](log-capability.md), [Error Handling](../error-handling.md).

## Execution Sequence
1. The controller binds `GetLogRequest`; `Count` defaults to 1 and `Localisation` to `en`.
2. For the paged path, the controller also supplies `page` and `pageSize`, validated against the injected `PersonalLogLimits`.
3. The service loads every `PersonalLogEntity` using `repository.GetAll()`.
4. Non-empty Date, Time, and Template filters are applied with `DoesFieldMatch`, which anchors the pattern when anchors are absent and compiles with the configured `searchTimeoutMilliseconds`. Data filters are anchored and case-insensitive through `PersonalLogFilterPattern`.
5. A success debug event records the number of matches before ordering and pagination.
6. Results are ordered by Date descending, Time descending, Template ascending, and CreatedDT ascending.
7. For the paged path, each matching record is rendered once, records are greedily grouped into pages while the group stays within `limitsSettings.maxFullMemoryPageCharacters` and holds fewer than `pageSize` records, and the requested page is returned with `totalCount`, `totalPages`, `hasMore` and `nextPage`.
8. For the legacy path, the first `Count` entities are passed to `BuildLogTexts`.
9. Each entity is converted by `ToDomainModel`; parsing includes `DateOnly.Parse` and `Enum.Parse<PersonalLogTemplate>`.
10. The factory selects Romanian for `ro`, `ro-RO`, or `ro-MD`; every other value selects English.
11. The factory prefixes the sentence with date and optional time/time zone, dispatches `Build{Template}LogText`, and normalises the sentence.
12. The service prefixes the generated sentence with the record id and returns `GetLogResponse`.

## Matching Rules
The helper adds `^` at the start and `$` at the end of a pattern if absent. Existing anchors are retained. Date, time, and template matching uses default regex options, which makes it case-sensitive. Data value matching uses `RegexOptions.IgnoreCase`. Null input or pattern returns false. Regex syntax errors are not caught locally. Every filter pattern is checked against `limitsSettings.maxSearchPatternLength` before compilation and compiled with `limitsSettings.searchTimeoutMilliseconds`, so match timeouts surface as `ArgumentException` failures rather than unbounded evaluation.

## Rendering Rules
The factory dispatches by reflection, so enum names and public builder method names are a runtime contract. Builder methods retrieve values through obfuscator-backed helpers. The base class supports fallback discriminator keys, mapped values with normalised key spellings, amount/currency fallbacks, plural detection, and basic English/Romanian conjunction conversion.

## Failure Path
If a record cannot map or render, `BuildLogTexts` wraps the exception in `InvalidOperationException` and includes the last processed id. The service catches that failure in its outer query try/catch, logs failure, and rethrows. NuciAPI exception middleware determines the HTTP representation.

## Performance And Ordering
The repository is fully materialised before filtering, and text is generated only after sorting and count limiting. This avoids rendering excluded records but still makes query memory and CPU proportional to the complete store. Created timestamps are compared as strings, relying on the round-trip format's lexical ordering. Paginated requests render the whole matching set once so that `totalPages` can be computed; the legacy `count` path keeps rendering exactly `count` records, so its cost is unchanged.

## Pagination Invariants
The paged collection path is governed by invariants recorded in [Invariants](../invariants.md):
- Pagination is opt-in. Supplying `page` or `pageSize` selects the budgeted path; omitting both preserves the legacy `count` path byte-for-byte, including its `1..100000` range and its exemption from the response budget.
- Canonical ordering (date descending, time descending, template ascending, creation timestamp ascending) is applied before rendering and before grouping, and it is stable for records with tied timestamps.
- Pages are grouped greedily from the **rendered** record lengths, so a page never exceeds `limitsSettings.maxFullMemoryPageCharacters` and never holds more than `pageSize` records. The estimate for one record is `renderedText.Length + limitsSettings.recordMetadataReserveCharacters`.
- Concatenating every page reproduces the ordered matching set exactly, once per record, with no gaps or duplicates.
- A page beyond the last page returns an empty rendered collection while echoing `page`, `pageSize`, `totalCount` and `totalPages`; `hasMore` is `false` and `nextPage` is `null`.
- `totalPages` is `0` when nothing matches, and `totalCount` counts matching records before pagination.

## Reserved Metadata-Only Projection
`limitsSettings.maxSummaryLength` (default `512`) and `limitsSettings.maxSummaryPageCharacters` (default `9000`) are **reserved**. PLM stores no summary and defines no lean projection today, so both are validated positive at startup and never enforced on any path. They are retained for configuration parity with the shared framework and mark the extension point for a future metadata-only projection: a lean collection response that returns per-record metadata and a bounded summary instead of rendered text, bounded by `maxSummaryLength` per record and `maxSummaryPageCharacters` per page. Until that projection exists, the rendered collection is the only lean read, and `maxFullMemoryPageCharacters` is the only page budget exercised.
