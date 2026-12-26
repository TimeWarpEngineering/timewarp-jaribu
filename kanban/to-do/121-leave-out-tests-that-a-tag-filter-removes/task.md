# Leave out tests that a tag filter removes

## Description

The repository review found the problems below. This task fixes them together.

## Decisions

- Yes. A test that a tag filter removes is left out of the results.

## Checklist

- [ ] **RR-x-01:** Tests removed by a tag filter are reported as skipped; leave them out.
- [ ] **RR-testing-platform-04:** Under `dotnet test`, a tag filter that matches nothing still passes.
- [ ] **RR-run-artifacts-02:** A large, fast run loses about half of its test spans.

## What to do

- **If yes:** leave them out of both discovery and the run. Keep Skipped for `[Skip]`, and keep a rejected attribute as an
  Error. Print one line with the number removed. A tag that matches nothing then fails under `dotnet test` without
  further work. Change `test-runner.filter-parity.cs` to expect the same set on both sides.
- **If no:** publish one Error node that names the tags when an include filter is set and no test ran. Stop sending a span
  for each removed test, and put the number skipped on the class span.

## Findings

### RR-x-01

- **Where:** `test-filter.cs:21-29`; `test-runner.class-run.cs:131-184`; `test-runner.method-run.cs:49-53`,
  `:132-163`
- **Fix:** omit tests that a tag filter removes, in discovery and in the run. Keep Skipped for `[Skip]`. Print one
  line with the number removed. A method with a rejected attribute stays an Error, as task 053 decided. The class
  branch in `test-runner.class-run.cs` and the tag messages go away.

### RR-testing-platform-04

- **Where:** `jaribu-test-framework.cs:239-324`
- **Fix:** when an include filter is set and no selected test executed, publish one Error node that
  names the tags. A caller can already get a failing exit with `--zero-tests-policy strict`, but has
  to know to ask for it.

### RR-run-artifacts-02

- **Where:** `jaribu-telemetry.export.cs:123-127`; `test-runner.method-run.cs:154-159`
- **Fix:** stop sending a span for each test the filter removed, and put a skipped count on the class span.
  Raise the queue limit as well, for suites with many fast tests.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T31 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
