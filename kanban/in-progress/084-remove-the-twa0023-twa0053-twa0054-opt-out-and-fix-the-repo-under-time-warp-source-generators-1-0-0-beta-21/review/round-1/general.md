# Round 1 — general
**Date:** 2026-12-09
**Scope reviewed:** the whole branch diff against `master` (155 files). Read in full: `.editorconfig`, `.timewarp/suppression-baseline.json`, both `type-stem-identifier-attribute.cs`, and every `[TypeStemIdentifier]` use site. Read in part or checked by script: all 149 modified `.cs` files.

## Summary

The change removes the three `.editorconfig` lines and the three baseline entries. It then renames locals, private members, and internal members to their type stems, and deletes comments outside the context regions, `///` docs included. Shipped public names stay, with an internal `TypeStemIdentifierAttribute("Shipped name")` on each one.

A token-level comparison of all 149 modified `.cs` files against master found no structural change. Comments were stripped, the opt-out attribute was dropped, and every non-keyword identifier was treated as renameable. After that, every file matched master token for token, with keywords and operators unchanged. Only identifier names and string-literal interpolation holes differ.

The public surface is unchanged. Every renamed member with a `public` modifier sits on an internal or private type. The public parameters, properties, and record members of `TestRunner`, `ITestResultSink`, `NullSink`, `TestNodeInfo`, `ReportedTestCase`, `TestCaseIdentity`, `TautologyOptions`, `TautologyReport`, `TestRunStats`, and `TestingPlatformBuilderHook` keep their names. Test method names, assertion counts (1700 at master and at HEAD), and test method counts (826 at both) are unchanged, so no test was weakened. No `#pragma`, `NoWarn`, or `SuppressMessage` was added for the three rules.

The CS1591 choice is recorded in `## Results` and matches the restatement. The restatement matches the original task, so there is no misread.

Two maintainability problems came with the renames and the comment removal.

## Issues

### Issue 1 — Severity: suggestion
- File: source/timewarp-jaribu/test-runner.hooks.cs:260 (also test-runner.hooks.cs:28, test-runner.hooks.cs:30, test-runner.diagnostics.cs:31, source/timewarp-jaribu-testing-platform/method-source-location.cs:47, method-source-location.cs:230)
- Description: Six positional records were given camelCase positional parameters. Positional parameters become public properties, so these properties are now camelCase, for example `setupHookResolveResult.methodInfo` and `cleanUpHookResolveResult.validationErrorException` in test-runner.single-test.cs. Two records mix the cases: `PdbSource(MetadataReaderProvider metadataReaderProvider, string CacheKey)` and `SetupStart(Task? Task, Activity? activity)`. At master all six were PascalCase (`Method`, `ValidationError`, `Provider`, `Location`, `Failure`, `Span`). This breaks the repo's class-scope PascalCase convention (tw-csharp). The type-stem rule does not need camelCase here: `MethodInfo MethodInfo` satisfies it.
- Suggestion: Use PascalCase type-stem names and update the call sites: `HookResolveResult(MethodInfo? MethodInfo, Exception? ValidationErrorException)`, `CleanupOutcome(Exception? FailureException, bool Cancelled)`, `SetupStart(Task? Task, Activity? Activity)`, `NearMiss(MethodInfo MethodInfo, string Message)`, `PdbSource(MetadataReaderProvider MetadataReaderProvider, string CacheKey)`, `LocationCacheEntry(TestFileLocationProperty? TestFileLocationProperty)`.
- Status: open

### Issue 2 — Severity: suggestion
- File: tests/timewarp-jaribu/tautology-fixture/tautology-subject.cs:3 (also tests/timewarp-jaribu/tautology-fixture/parser.cs:3)
- Description: The TWA0053 cleanup deleted the doc comments that said why each tautology fixture member exists. Most of those facts did not move into a Design region, and the code does not state them. The restatement says such a constraint "moves into that file's Design region". tautology-subject.cs now has only a Purpose region ("Add calls Scale"). It lost these facts:
  - `Reset`: a trailing call is not the implied claim.
  - `Note`: brackets a test body, and a call before and after the other work is a reset.
  - `Sum`: its parameter type is a closed generic.
  - `Reading.Value`: the detector claims it with `nameof`.
  - `Slot<T>.Item`: it is claimed through `typeof(Slot<int>)`.

  parser.cs lost one fact: `Dispose` writes the field, so it has no callee. That keeps Parse the larger subtree. A later edit to one of these members can quietly stop it from exercising the detector rule it was written for.
- Suggestion: Add a `#region Design` to tautology-subject.cs that names the role of Reset, Note, Sum, Reading, and Slot. Add a Design line to parser.cs saying Dispose must stay callee-free.
- Status: open

## Notes (not findings)

- `mtp-node-identity.cs` and `mtp-review-cleanups.cs` were compiled by `./bin/dev build` but were not executed locally. `## Results` says why: one has an entry-point conflict when run standalone, and the other needs DevCli sources that only the MTP project supplies. The CI suite runs them through `tests/timewarp-jaribu/multi-file-runners/mtp-runner` (`tools/dev-cli/endpoints/ci-test-suite.cs:86`), and the walk waits for CI before merging. The token-level check above shows the MTP adapter files differ from master only by renames and comments, so this is residual risk that CI covers, not a gap in the record.
- `TypeStemIdentifierAttribute` is `internal` in both packages, so it adds no public type. Applying it to shipped public parameters is the reasoned opt-out the restatement calls for, not a silenced check. Without it, those names would have to be renamed, which breaks callers.
- Some renames lose meaning: `FixtureEntry.CreateGate` became `SemaphoreSlim`, and `WorkloadResult.Cold` became `TimedSample` next to `Warm`. The rule as restated produces these names ("one of a type in a scope uses the type name"). They are not raised as findings.
- No command was run to check a suspected bug. The checks above used read-only git and a Python token comparison over `git show` output.
