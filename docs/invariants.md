# Invariants And Rules

## Metadata
- Purpose: Collect rules that future changes must preserve or intentionally revise.
- Scope: Identifiers, transport validation, filtering, ordering, mapping, persistence, rendering, security, and deployment assumptions.
- Primary source areas: service, controller, models, mapping, text factory, startup, tests.
- Related documents: [Change Guide](change-guide.md), [Data Model](data-model.md), [Error Handling](error-handling.md), [State And Persistence](state-and-persistence.md).

## Rules

| Invariant | Established by | Depended upon | Violation consequence |
|-----------|----------------|---------------|-----------------------|
| Create requests contain Date | `StoreLogRequest` validation | Controller/service | Bad request |
| Query Count is `1..100000` | `GetLogRequest` validation | Query service | Bad request |
| Stored generated ids use `L` plus nine digits | `GenerateUniqueLogId` | Clients and logs | Identifier contract changes |
| Route id controls update target | Controller assignment | Update service | Wrong record could mutate |
| Query data filters are conjunctive | `FilterByRequestData` loop | API consumers | Result set changes |
| Field filters match complete strings | `DoesFieldMatch` | Query consumers | Query semantics change |
| Query order is date/time descending, template/created ascending | LINQ ordering | Client expectations | Result ordering changes |
| Enum templates have matching builder methods | Factory reflection | Query rendering | Missing method failure |
| Mutations call `SaveChanges` | Service methods | Persistent state | In-memory changes may not persist |
| Update preserves omitted scalar fields and dictionary keys | Update service | Partial-update clients | Data loss or contract change |
| API operations use configured API key policy | Controller and NuciAPI | All clients | Unauthorised access or incompatibility |
| Store exists before request handling | Startup | Repository | Startup/request failure |
| Pagination is opt-in; omitting `page` and `pageSize` preserves the legacy `count` path | `GetLogRequest` and controller | Query consumers | Existing query behaviour changes |
| Page size does not exceed `limitsSettings.maxPageSize` | Controller and service validation | API consumers | Bad request |
| A page stays within `limitsSettings.maxFullMemoryPageCharacters` and `pageSize` records | `PersonalLogPageBudget` | Clients and response budgets | Truncated or oversized payloads |
| Concatenating every page reproduces the ordered matching set exactly once | `PersonalLogPageBudget` grouping | Pagination consumers | Missing or duplicated records |
| `totalPages` is `0` when nothing matches, otherwise the budgeted page count | `PagedResult` | Pagination consumers | Incorrect continuation |
| `hasMore` is `page < totalPages` and `nextPage` is `page + 1` only when `hasMore` | `PagedResult` | Pagination consumers | Misleading continuation offer |
| Reserved `maxSummaryLength` and `maxSummaryPageCharacters` are validated positive and never enforced | `ServiceCollectionExtensions.ValidateLimits` | Configuration contract | Configuration parity breaks |
| Write data value totals, data-key counts and data-key lengths stay within `maxContentLength`, `maxTagsPerMemory` and `maxTagLength` | `PersonalLogValidation` | Create and update paths | Oversized or pathological records are stored |
| Write limits never reject a stored record on read | `PersonalLogService` | Query and retrieval paths | Lowering a limit could make existing data unreadable |

## Additional Constraints
Date and template strings are not validated at create time. `UpdatedDT` changes on every update, including updates with no effective field change. Null stored data becomes an empty dictionary only in structured retrieval and base helper access varies by method. Identifier probing is not atomic across concurrent writers. These are current constraints, not guarantees of a stronger design.

Pagination pages are computed deterministically from the canonical ordering and the current rendered sizes, so inserting or removing a record can shift page boundaries; clients must follow `nextPage` rather than assume stable boundaries. The **reserved** `maxSummaryLength` and `maxSummaryPageCharacters` limits exist for a future metadata-only projection and bound nothing today, so the full rendered page is the only lean read.
