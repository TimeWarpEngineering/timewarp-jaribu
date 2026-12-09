# Round 1 — merged findings
**Date:** 2026-12-09
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/timewarp-jaribu/test-runner.hooks.cs:260 (also test-runner.hooks.cs:28, test-runner.hooks.cs:30, test-runner.diagnostics.cs:31, source/timewarp-jaribu-testing-platform/method-source-location.cs:47, method-source-location.cs:230)
- Description: Six positional records now have camelCase positional parameters, so their generated properties are camelCase. Examples are `HookResolveResult.methodInfo` and `.validationErrorException`, and `PdbSource(metadataReaderProvider, CacheKey)` mixes the two cases. This breaks the class-scope PascalCase convention. Master had PascalCase for all six.
- Suggestion: Use PascalCase type-stem names and update the call sites: `HookResolveResult(MethodInfo? MethodInfo, Exception? ValidationErrorException)`, `CleanupOutcome(Exception? FailureException, bool Cancelled)`, `SetupStart(Task? Task, Activity? Activity)`, `NearMiss(MethodInfo MethodInfo, string Message)`, `PdbSource(MetadataReaderProvider MetadataReaderProvider, string CacheKey)`, `LocationCacheEntry(TestFileLocationProperty? TestFileLocationProperty)`.
- Source: general
- Disposition notes: fixed in fix pass 1. The six positional records use the PascalCase names suggested, and every call site and named argument was updated.

### M2 — Severity: suggestion — Status: fixed
- File: tests/timewarp-jaribu/tautology-fixture/tautology-subject.cs:3 (also tests/timewarp-jaribu/tautology-fixture/parser.cs:3)
- Description: Deleted fixture doc comments carried each member's role, and those roles did not move into a Design region. The lost facts:
  - `Reset`: a trailing call is not the implied claim.
  - `Note`: a call before and after the other work is a reset.
  - `Sum`: its parameter is a closed generic.
  - `Reading.Value`: claimed with `nameof`.
  - `Slot<T>.Item`: claimed through `typeof(Slot<int>)`.
  - `Parser.Dispose`: writes the field, so it has no callee.
- Suggestion: Add a `#region Design` to tautology-subject.cs that names those roles. Add a Design line to parser.cs saying Dispose stays callee-free.
- Source: general
- Disposition notes: fixed in fix pass 1. tautology-subject.cs has a Design region naming the Sum, Reset, Note, Reading.Value, and Slot<T>.Item roles. parser.cs has a Design region saying Dispose stays callee-free.

## Duplicates / conflicts

- None. One reviewer.

## Evidence

- The prompt listed no screenshots under `evidence/`, and none were viewed.
- Verification was read-only. It used `git diff` and `git show`, plus a Python token comparison of master and HEAD for all 149 modified `.cs` files. With comments stripped and identifiers masked, the files are structurally identical.
- A scan of public declarations showed that every renamed `public` member is on an internal or private type.
- Test method names match master. Assertion and test-method counts are unchanged (1700 / 826).
- No build, test, audit, or hook was run.
