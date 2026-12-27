## Session

- 2026-12-27, task 131 implementer in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T09:56:21Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 3c718763-b056-4a52-98e4-60f049e20efb, max-turns 80, artifacts verdict.json — 2026-12-27T09:58:13Z

## Goal (implementer restatement)

- Run the child-process tests in one test leg only.
- The tests that start child processes run once in each `dev test`.
- **RR-runner-tests-03:** Child-process tests run in both legs. One pass takes about 200 s in CI.
- Use the timings from task 105 to choose the classes. The review measured six, about 200 seconds in one CI pass.
- Move these six entries out of the shared list and into the ci-runner's own list.
- The second leg still runs every in-process test through the adapter.
- Do not use a tag for this, because that would drop the coverage tests from the macOS and Windows legs.
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2

## Notes

Task 105 recorded 17m22.026s for both Jaribu-filtered legs after launcher and probe fixes, including 8m10.781s in MTP. Its record has no per-class breakdown. Task 094's RR-runner-tests-03 measured runfile coverage (87s), node identity (43s), transitive consumer (20s), tautology detector (18s), validation harness (17s) and durations (15s). All six were still shared and CiTestSuite still ran both targets. Other probes, including MTP tag filtering, stay shared per the six-entry scope. No new timing measurement was made.

## Results

The CI runfile now owns the six child-process suites measured in RR-runner-tests-03. It still runs all 33 original entries with unchanged platform tags. The MTP adapter keeps the 27 shared entries and no longer compiles the five coverage partials included by the runfile. Coverage for the moved suites now comes from the runfile report alone.

### How to validate

- Smoke with `./bin/dev build` (passed).
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.runner-guards.cs` passed 7/7, including the registered-suite list check.
- Compared the XML lists with HEAD before committing and checked `dotnet msbuild tests/timewarp-jaribu/multi-file-runners/mtp-runner/timewarp-jaribu-tests-mtp.csproj -getItem:Compile` (passed). Expect the original 33 entries in the union, 27 shared and six exclusive to ci-runner, with no overlap.
- Expect CI to run the six suites only in the runfile leg when their existing tags match. The full two-leg run is left to CI.
- `ganda repo audit --fix` passed with 49 checks, 0 failures and 2 warnings. The report noted three unmatched written paths and a separate live walk on task 130.

### Review

- Round 1 (effort 1, `general`): M1 bug open (the MTP target selects zero tests under `JARIBU_FILTER_TAG=macos` or `windows` and exits 8, so both CI legs fail) and M2 suggestion open (documentation and Design text still say both runners compile one set). Disposition pending a fix pass. Findings are under `review/round-1/`.
