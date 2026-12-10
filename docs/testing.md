# Testing Architecture

## Metadata
- Purpose: Map tests to production boundaries, validated behaviour, commands, and coverage gaps.
- Scope: Unit tests, HTTP integration tests, architecture and source-convention fitness tests, fixture isolation, test data, and absent coverage.
- Primary source areas: `PersonalLogManager.UnitTests/`, `PersonalLogManager.IntegrationTests/`, `PersonalLogManager.ArchitectureTests/`, project files, repository testing memory.
- Related documents: [Change Guide](change-guide.md), [Build And Deployment](build-and-deployment.md), [Error Handling](error-handling.md), [Documentation Coverage](documentation-coverage.md).

## Test Projects
`PersonalLogManager.UnitTests` is an NUnit project for service orchestration, base text helpers, factory dispatch, and English/Romanian builders. `PersonalLogManager.IntegrationTests` is an NUnit project for the running ASP.NET Core pipeline, controller routes, middleware, validation, JSON persistence, filtering, localisation, update, and deletion. `PersonalLogManager.ArchitectureTests` is an NUnit project that combines ArchUnit.NET dependency rules over the compiled assembly with Roslyn source-convention rules over the handwritten sources.

## Architecture Fixtures
`ProductionArchitecture` loads the production assembly once for the ArchUnit.NET dependency rules in `LayerDependencyTests`, `ServiceBoundaryTests`, `ProductionReferenceTests`, and `TextBuilderContractTests`. `ArchitectureTestSources` locates the repository root, enumerates the handwritten sources of `PersonalLogManager`, `PersonalLogManager.ArchitectureTests`, `PersonalLogManager.IntegrationTests`, and `PersonalLogManager.UnitTests`, and builds one `CSharpCompilation` per project against the runtime and project assemblies so semantic rules can resolve symbols.

`SourceConventionRules` reports `Use overloads instead of optional parameters.` for any parameter that declares a default value, and skips that report only when the declaring method carries `ModelContextProtocol.Server.McpServerToolAttribute`, resolved through the semantic model rather than by attribute name. The MCP exemption exists because the C# MCP SDK omits a tool parameter from the JSON schema `required` list only when the parameter declares a default value. Every other convention remains in force on MCP tool methods.

The architecture suite also verifies project and solution metadata, source-file type/file correspondence, namespace placement, forbidden syntax, parameter limits, member accessibility, naming, complexity thresholds, collection contracts, configuration key casing, controller binding, mapping placement, logging context, regex limits, transport restrictions, secret-assignment absence, serialisation forms, API contracts, test-project boundaries, NUnit test structure, test portability, enum uniqueness, null/error forms, and prohibited dynamic dispatch. Compatibility exceptions are explicit in the corresponding fixtures, including MCP optional parameters, nullable-disabled production code, generated/host contracts, legacy text-builder helpers, mapping parsers, and page-budget concrete implementation returns.

`SourceConventionRulesTests` covers the exemption, the regular-method regression guard, the unrelated-attribute guard, and a baseline check that no production source currently declares an optional parameter. The remaining convention fixtures fail on missing selectors or violations and report the source path and rule reason.

## Integration Fixture
`PersonalLogApiFixture` creates `WebApplicationFactory<Program>` with the `Testing` environment. It overrides the store and logger paths with unique temporary paths, sets a known API key, disables file output, creates an HTTPS client without automatic redirects, and supplies forwarded-for and authorisation headers. A second constructor accepts configuration overrides so a test can supply custom `limitsSettings` values, and the `Services` property exposes the resolved provider. `PersonalLogApiTestBase` shares fixture setup, teardown, log creation, and JSON response helpers across HTTP integration fixtures. Disposal closes the client/factory and recursively deletes the temporary store directory.

## Configuration Limits
`PersonalLogLimitsIntegrationTests` verifies that custom `limitsSettings` values reach the resolved `PersonalLogLimits` singleton, invalid configuration prevents startup with `InvalidOperationException`, and create/update limit violations return HTTP 400 without persistence mutation. The unit-level binding and validation cases live in `PersonalLogManager.UnitTests/Configuration/LimitsSettingsTests.cs`: documented defaults, overrides, each non-positive limit, the page-size and budget relationships, the search-timeout range, the content-fit relationship, and single-snapshot resolution.

`McpAuthenticationTests` verifies the disabled route, OAuth-protected route, scope policy, HTTPS and scope startup validation, protected-resource discovery, REST-key isolation, and REST authorisation regression.

`PersonalLogToolsTests` verifies the three read-only MCP tools: query defaults and filters, pagination metadata and validation, structured single-record mapping, batch normalisation and limits, missing and omitted identifiers, and the documented result property sets. `McpProtocolIntegrationTests` verifies the authenticated Streamable HTTP client handshake, exact tool discovery, read-only/idempotent annotations, optional-input schemas, structured result property sets, the absence of write tools, and request-selected English or Romanian localisation without a language-enforcement description.

## Localisation Coverage
Localisation is verified as a per-request choice, not as configured or enforced state. `GivenRomanianLocalisation_WhenCallingQueryOverTheProtocol_ThenRomanianTextIsReturned` and `GivenNoLocalisation_WhenCallingQueryOverTheProtocol_ThenEnglishTextIsReturned` call the same host with and without `localisation = "ro"` and assert Romanian and English output respectively, proving the selection is made per request. `GivenTheMcpTools_WhenListing_ThenNoLanguageSentenceIsAppendedToAnyDescription` asserts that no discovered tool description carries a language-enforcement sentence. No fixture asserts a configured language or an enforcement flag, because neither exists; the supported codes are asserted indirectly through the rendering builders that own them.

## Validated Behaviour
The integration suite verifies unauthorised requests, accepted API-key forms, required Date, Count range, empty query results, create defaults, default count, regex filtering and anchoring, time/template filters, descending date ordering, Romanian output, partial update and dictionary merge, route identifier precedence, unknown-id outcomes, unsupported-template rendering failure, and a complete create/query/retrieve/delete lifecycle.

The response-budget pagination and bounded filters are covered at unit and HTTP integration level. `GetLogResponseTests` covers pagination metadata mapping, last and empty pages, legacy metadata, defaults, and sequence preservation. `GetLogBatchRequestTests` and `GetLogBatchResponseTests` cover batch request validation and response contracts. `PersonalLogPaginationIntegrationTests` covers budgeted page responses, totals and continuation, later and out-of-range pages, response-size bounds, page and page-size validation, non-numeric values, custom defaults and limits, legacy count compatibility, filter-length and timeout failures, and global ordering across pages. `PersonalLogBatchIntegrationTests` covers repeated and comma-separated identifiers, mixed query forms, duplicates, unknown identifiers, blank and over-limit inputs, route precedence, structured records, and the absence of pagination metadata. `PersonalLogPageBudgetTests` covers the record estimate, greedy page grouping by the page size ceiling and the character budget, a single oversized record occupying its own page, page metadata (`hasMore`, `nextPage`, totals), later pages, a page beyond the last page, and the empty set. `PersonalLogFilterPatternTests` covers anchor handling, case-(in)sensitive matching, null input, the pattern-length cap, invalid syntax, and the match timeout. `PersonalLogServiceTests` covers the paged cases: empty repository, budget stop before the count ceiling, the page size ceiling, every page within budget, concatenated pages reproducing the ordered set, tied-timestamp stability, a page beyond the last page, zero page and page size, page size above `maxPageSize`, a custom budget returning fewer records, over-long filter values, a catastrophic pattern timing out, every-page payload estimates within `maxResponseCharacters`, logging of the page, page size and total count, and create/update rejection before repository mutation when data limits are exceeded. `PersonalLogValidationTests` covers maximum data value totals, data-key counts, and data-key lengths.

The repository memory records a passing full-solution run with `LC_NUMERIC=en_GB.UTF-8`. Decimal rendering can expose two failures under a comma-decimal culture in the VS Code test adapter because `PersonalLogTextBuilderBase` uses current culture and strips only `.00`.

## Coverage Gaps
Static architecture checks do not prove runtime business meaning, complete branch coverage, multi-process writes, concurrent id generation, malformed existing JSON, store initialisation failure, logger failure, CORS policy, HTTPS redirection, static files, scanner protection, HMAC verification, regex resource exhaustion, or exact Nuci exception envelopes. Nuci package internals are not unit tested here. The static suite reports documented compatibility exceptions rather than claiming that those runtime guarantees are proven.

## Commands

```bash
 dotnet restore
 dotnet build PersonalLogManager.slnx
 dotnet test PersonalLogManager.ArchitectureTests/PersonalLogManager.ArchitectureTests.csproj --no-build
 dotnet test PersonalLogManager.UnitTests/PersonalLogManager.UnitTests.csproj --no-build
 dotnet test PersonalLogManager.IntegrationTests/PersonalLogManager.IntegrationTests.csproj --no-build
 LC_NUMERIC=en_GB.UTF-8 dotnet test PersonalLogManager.slnx
```

The architecture suite inspects source files directly, so it fails when the repository checkout is absent even if the compiled assembly is present. The culture setting is relevant to the current decimal-rendering test constraint. Tests should remain deterministic and use temporary stores for persistence scenarios.
