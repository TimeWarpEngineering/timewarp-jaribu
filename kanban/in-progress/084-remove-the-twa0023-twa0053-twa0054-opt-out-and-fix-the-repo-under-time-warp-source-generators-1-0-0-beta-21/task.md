# Remove the TWA0023, TWA0053, TWA0054 opt-out and fix the repo under TimeWarp.SourceGenerators 1.0.0-beta.21

## Description

Task 083 takes `TimeWarp.SourceGenerators` 1.0.0-beta.21 and switches TWA0023, TWA0053 and
TWA0054 off in `.editorconfig` so the repo can merge and release. This task removes those three
lines and fixes what the rules then report.

| Rule | What it reports |
|------|-----------------|
| TWA0023 | identifiers that do not end with their type stem |
| TWA0053 | comments outside a Purpose, Design, or Open Questions region |
| TWA0054 | dated text in regions |

One known conflict to settle here, seen in timewarp-mediator: a shipped project that keeps
CS1591 on needs an XML doc comment on every public member, and TWA0053 reports those comments.
timewarp-architecture and timewarp-terminal silence CS1591 on every project, so XML docs are
not required there. Follow that unless this repo has a reason to keep them, and say which way
it went in `## Results`.

The same cleanup in timewarp-nuru is task 610.

## Goal (implementer restatement)

Task 083 left TWA0023, TWA0053, and TWA0054 switched off so the beta.21 generator pin could land. This task turns those three rules back on and clears every finding they report at their default severity.

Remove the three `.editorconfig` lines that set those rules to `none`, and remove the three matching entries under `.editorconfig` in `.timewarp/suppression-baseline.json`. Then make `./bin/dev build` show none of those diagnostics.

TWA0023: a field, property, parameter, or local whose type already names the role must end with that type name. Interfaces drop a leading `I`. One of a type in a scope uses the type name; two keep a qualifier and still end with the type name. Primitives and the analyzer's untyped boxes stay as they are. Names on the public surface of the shipped packages stay, using the rule's reasoned `[TypeStemIdentifier]` opt-out, so callers do not change. Every other flagged name is renamed. Any public rename that still happens is listed in `## Results`.

TWA0053: a comment outside `#region Purpose`, `#region Design`, or `#region Open Questions` is removed. That includes `///` documentation comments. A comment that only restates the code is deleted. A constraint the code does not already state moves into that file's Design region.

TWA0054: a task number or a since, until, before, from, or as-of date inside those three regions is rewritten so the region states the constraint without the date.

CS1591: this repo does not generate an XML documentation file and does not require a doc comment on public members. Follow timewarp-architecture and timewarp-terminal: XML docs are not required. Do not add a new `NoWarn` for CS1591. The root `Directory.Build.props` already leaves `GenerateDocumentationFile` off, and `tools/dev-cli` already lists CS1591 in its existing `NoWarn`. Record that choice in `## Results`.

Done when the build is clean under the three rules, the opt-out and baseline entries are gone, the CS1591 choice and any shipped public renames are recorded, and the product change is committed and pushed. `ganda repo audit` stays on the host audit step.

## Depends on

- 083

## Checklist

- [x] The three `dotnet_diagnostic.TWA00xx.severity = none` lines that name this task are gone from `.editorconfig`
- [x] The build is clean under TWA0023, TWA0053 and TWA0054 at their default severity
- [x] The CS1591 choice for shipped projects is made and recorded in `## Results`
- [x] No public API name changes in a shipped package, or each one is listed in `## Results`
- [ ] `ganda repo audit` passes

## Results

Turned TWA0023, TWA0053, and TWA0054 back on at their default severity and cleared the findings. Shipped public names stay, marked with `TypeStemIdentifier` and the reason "Shipped name", so no shipped public API was renamed. XML documentation stays off: this repo does not generate a documentation file, public members do not need doc comments, and no new CS1591 suppression was added. `tools/dev-cli` already lists CS1591 in its existing `NoWarn`. TWA0054 reported nothing. Three internal names changed because a member cannot use its enclosing type's name: `TagSelection.None` is `NoneTagSelection`, `Scope.Previous` is `PreviousScope`, and `TreeNodeFilterCapability.Instance` is `InstanceTreeNodeFilterCapability`.

Fix pass 1 (review round 1) restored PascalCase on six private or internal positional records: `HookResolveResult(MethodInfo, ValidationErrorException)`, `CleanupOutcome(FailureException, Cancelled)`, `SetupStart(Task, Activity)`, `NearMiss(MethodInfo, Message)`, `PdbSource(MetadataReaderProvider, CacheKey)`, and `LocationCacheEntry(TestFileLocationProperty)`. It also put the tautology fixture roles back as Design regions in `tautology-subject.cs` and `parser.cs`.

### How to validate

Smoke: `./bin/dev build` after `dotnet run --file tools/dev-cli/dev.cs -- self-install`.
Expect: exit 0 and no TWA0023, TWA0053, or TWA0054 diagnostic.

`./bin/dev test` does not take file arguments, so it was not used to run one file. Standalone runfiles (`#if !JARIBU_MULTI`) were `dotnet run --file`, one after another. `./bin/dev deps check` was not run: no package reference changed. `ganda repo audit` is the host audit step.

- `./bin/dev build` exit 0
- `dotnet run --file tools/dev-cli/dev.cs -- self-install` exit 0
- `dotnet run --file tools/dev-cli/dev.cs -- --help` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/api/test-runner.multi-class-registration.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/api/test-runner.structured-results.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/release-gate.decisions.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/slow-tests.report.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.cancellation.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.case-display.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.cleanup-outcome.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.discovery.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.durations.cs` exit 0 (5 passed, after the durations fixture rename)
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.edges.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.exit-and-helpers.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.filter-parity.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.input-identity.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.parameterized.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.runner-guards.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.session-fixture.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.setup-once.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.skip-exceptions.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.tag-filter.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.tag-filtering.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.tautology.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.telemetry.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.timeout-policy.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs` exit 1 CS7022 (top-level statements plus the testing-platform entry point). The MTP project defines `JARIBU_MULTI`, and `./bin/dev build` compiled this file with exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/mtp/mtp-review-cleanups.cs` exit 1 CS0246 `DevCli`. The merge-base copy fails the same way when run alone. The MTP project compiles it with the DevCli sources, and `./bin/dev build` exited 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/mtp/mtp-tag-filter.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/mtp/mtp-validation-harness.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/mtp/testing-platform-props.transitive-consumer.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/output/terminal-sink.tabular-output.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/output/test-runner.diagnostic-terminal.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/output/test-runner.reporting-cleanup.cs` exit 0
- `tests/timewarp-jaribu-mtp-validation/edge-case-tests.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu-mtp-validation/input-identity-tests.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu-mtp-validation/sample-tests.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu-mtp-validation/setup-cleanup-tests.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu-mtp-validation/silent-no-op-tests.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/single-file-tests/core/fixtures/durations-probe.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it. The durations runfile above compiled it and passed
- `tests/timewarp-jaribu/single-file-tests/core/fixtures/tag-filter-probe.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/single-file-tests/core/fixtures/telemetry-export-probe.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.cancellation.fixtures.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.deterministic.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.fake-dotnet.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.launch.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.manifest.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.static.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.session-fixture.concurrency.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.session-fixture.failure.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.session-fixture.fixtures.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.session-fixture.lifecycle.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.setup-once.fixtures.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.setup-once.inheritance.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.filters.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.tag-filter.fixtures.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.tautology.fixtures.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.telemetry.fixtures.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.timeout-policy.fixtures.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/tautology-analyzer-fixture/negative.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/tautology-analyzer-fixture/positive.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/tautology-fixture/parser.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it
- `tests/timewarp-jaribu/tautology-fixture/tautology-subject.cs` not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs it

Fix pass 1 gates:

- `./bin/dev build` exit 0, no TWA0023, TWA0053, or TWA0054 diagnostic
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.tautology.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.cleanup-outcome.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.setup-once.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.telemetry.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/mtp/mtp-tag-filter.cs` exit 0
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/mtp/mtp-validation-harness.cs` exit 0
- `tests/timewarp-jaribu/tautology-fixture/parser.cs` and `tautology-subject.cs` are not standalone runfiles; the tautology runfile above compiled them and passed

Hand-written benchmark projects are outside `timewarp-jaribu.slnx`. After `dotnet run --file benchmarks/generator/generate-workloads.cs -- --repo .` (exit 0), the in-process project rebuilt with 0 warnings and 0 errors. fixie, mtp, tunit, and xunit benchmark projects each exited 0.

### Review

Round 1 (effort 3, roster: general) found 2 open suggestions and 0 bugs. M1: six positional records got camelCase public properties. M2: tautology fixture roles were lost with the deleted comments. Files: `review/review-framework.md` and `review/round-1/merged.md`.

Round 2 (effort 2, roster: general) reviewed fix pass 1 (`be095f4`). It verified M1 and M2 as fixed and found nothing new. Final counts: bugs 0, suggestions 2 fixed, nits 0, wontfix 0, open 0.

**Review disposition: clean.** Two rounds, and no wontfix or escalation. Files: `review/review-framework.md`, `review/round-2/merged.md`, and `review/disposition.md`.

## Session

- Created: 0419ac41-8a5e-4219-b5dc-413ae12783ef (2026-12-07), filed from the jenzi session for Steven
- Implementation: 01a25b59-cb38-7da3-af0d-08d4f956a81b (2026-12-09)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25b59-cb38-7da3-af0d-08d4f956a81b, max-turns 500, Done — 2026-12-09T16:15:33Z
- Review oracle round 1: claude (Opus 5.5), session 921950f7-4f2d-4311-857d-546f10beb526, effort 3, roster general, max-turns 200. Result: 2 open suggestions (M1, M2), fix pass requested (2026-12-09)
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 921950f7-4f2d-4311-857d-546f10beb526, max-turns 200, artifacts general.md, merged.md — 2026-12-09T16:20:54Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 5154b64c-81c6-442e-b8d8-69c1761d37b6, max-turns 500, Done — 2026-12-09T16:25:01Z
- Review oracle round 2: claude (Opus 5.5), effort 2, roster general, max-turns 120. Result: 0 open, disposition clean (2026-12-09)

## Review

- Round 1: Blocked — open M1, M2
- Fix pass 1: M1 and M2 fixed (2026-12-09)
- Round 2: Done
