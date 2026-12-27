## Session

- Implementation: Codex task-work (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Blocked — 2026-12-27T04:08:06Z

## Goal (implementer restatement)

- Start child `dotnet test` processes from one launcher, and start fewer
- **RR-testing-platform-02:** `dev test --filter-tag Jaribu` breaks the MTP tests it selects.
- **RR-testing-platform-09:** 30 `dotnet test` child processes per leg, many checking the same thing.
- Use one launcher for the three MTP test files. It clears `JARIBU_FILTER_TAG` and `JARIBU_EXCLUDE_TAG` unless the call sets them, and gives each child a deadline.
- Build the validation project once per leg, then pass `--no-build`.
- Keep the harness's exact node tables. Delete the looser duplicates in `mtp-node-identity.cs`.
- **Done when** `dev test --filter-tag Jaribu` passes. Record the time before and after, because task 131 needs it.
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Notes

- Confirmed all 30 child calls before editing. The node identity launcher inherited both tags and lacked a deadline. The harness inherited the exclude tag.
- Removed the duplicate Basic listing and two non-strict PassingPath runs. The exact harness tables remain, along with the checks for unrelated signature warnings and empty tests. The strict run, unknown class, row selection and CLI precedence exercise different cases.
- Discarded an initial timing attempt because coverage recompiled edited sources. Restored the original tests and completed the baseline before reapplying the changes.

## Results

The three MTP test files now share a launcher that builds the validation project once per runner process. Each of the 27 remaining child tests uses `--no-build`, a four-minute deadline and explicit tag variables. All 15 MTP tests pass under the Jaribu filter. Three pre-existing duration failures still stop the filtered suite before its second leg.

### How to validate

- Smoke with `./bin/dev build` (passed), then `./bin/dev test tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs tests/timewarp-jaribu/single-file-tests/mtp/mtp-tag-filter.cs tests/timewarp-jaribu/single-file-tests/mtp/mtp-validation-harness.cs`.
- Expect the children to honor only their own tag selections and the exact node tables to match.
- `mtp-node-identity.cs` passed 9/9.
- `mtp-tag-filter.cs` passed 1/1.
- `mtp-validation-harness.cs` passed 5/5.
- `mtp-validation-launcher.cs` has no standalone guard. All three runfiles include it and CI compiles it in the MTP runner.
- Task 131 timing with `time ./bin/dev test --filter-tag Jaribu` before and after on this machine. Before took 13m05.431s (213 passed, 6 failed, 57 skipped). After took 9m34.989s (216 passed, 3 failed, 57 skipped). Both exited 1 after the runfile leg, so neither measures the full two-leg suite.
- The remaining failures are all in `Durations_Given_`. MultiFile recorded 5 of 6 cases, SingleFile and DirectoryOverride each recorded 3 of 4. The separate `test-runner.durations.cs` launcher passes the outer Jaribu filter to the Suite-tagged Alpha fixture, collapsing its two input rows into one skip. Clearing both tag variables for that probe needs a separate fix or an expansion of this card's scope.
- `ganda repo audit --fix` passed 50 checks with 0 failures and one advisory for three unmatched .editorconfig paths.

## Blocked

2026-12-27: Clear inherited tag filters in the separate test-runner.durations.cs probe launcher through a separate fix or an approved scope expansion, then rerun ./bin/dev test --filter-tag Jaribu.
