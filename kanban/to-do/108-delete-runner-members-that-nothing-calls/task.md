# Delete runner members that nothing calls

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-runner-10:** Delete members with no caller, including the beta.15 `RunAllTests`.

## What to do

- Delete the members in the RR-runner-10 table, including the old five-argument `RunAllTests`,
  `TestHelpers.TestPassed`, and `TestHelpers.TestFailed`, with the tests that only cover them.
- Call `IsHookName` in `DiscoverTests` instead of repeating its list.

## Findings

### RR-runner-10

- **Where:** (callers searched in this repository and in the 17 consumers from
  `inventory.md`):

| Member | Where | Callers |
|--------|-------|---------|
| Five-argument `RunAllTests`, the beta.15 signature | `test-runner.summary.cs:69-83` | none. It is a compatibility layer |
| `TestHelpers.TestPassed`, `TestFailed` | `test-helpers.cs:27-37` | this repository's tests only |
| `TestCaseIdentity.DiscoverTestCases`, public | `test-case-identity.cs:147-170` | only its public twin, `TestRunner.DiscoverTestCases` |
| `TestCaseIdentity.EnumerateReportedCases(…, string?)`, `TestFilter.IncludeOnly`, `TagSelection.NoneTagSelection` | `test-case-identity.cs:117-123`; `test-filter.cs:68-77`, `:368` | each other only |
| `TestFilter.TagMissMessage(string)` | `test-filter.cs:120-124` | none |
| Second loop's dispose branch | `session-fixture.end.cs:136-140` | unreachable. An instance and its `CreationOrder` entry are stored under one lock |
| Clearing each exception just before `Registry.Clear()` | `session-fixture.cs:230-233` | no effect on a dropped entry |
| Hook-name list inside `DiscoverTests` | `test-runner.discovery.cs:20` | duplicates `IsHookName`, `test-runner.diagnostics.cs:156-159` |
- **Fix:** delete them. For the last row, call `IsHookName`. The tests that name
  `EnumerateReportedCases` in `[Proves]` should name `DiscoverTestCases` instead.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T15 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
