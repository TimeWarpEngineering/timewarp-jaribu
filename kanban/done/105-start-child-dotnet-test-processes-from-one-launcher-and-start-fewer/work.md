## Session

- Implementation: Codex task-work (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Blocked — 2026-12-27T04:08:06Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T05:58:00Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T06:06:44Z
- Conflict: verify found origin/master (17c6efb87) conflicting in tests/timewarp-jaribu/multi-file-runners/mtp-runner/timewarp-jaribu-tests-mtp.csproj, tests/timewarp-jaribu/single-file-tests/mtp/mtp-validation-harness.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T05:58:06Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session cc3977f2-bb88-45d1-b0e2-187c03e10eb1, max-turns 120, artifacts verdict.json, disposition.md — 2026-12-27T06:09:29Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T06:26:37Z
- Conflict: ci found origin/master (6d31dc9ff) conflicting in tests/timewarp-jaribu/single-file-tests/mtp/mtp-validation-harness.cs; implement merges that commit and resolves (try 2 of 2) — 2026-12-27T06:20:01Z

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
- Merge origin/master into the task branch, resolve each conflict so both changes stand, and run the tests that cover those files.
- Clear the inherited tag filters in the separate probe launcher `test-runner.durations.cs` as part of this card.
- Rerun `./bin/dev test --filter-tag Jaribu` and the usual gates, remove the `## Blocked` section, commit, and go on.

## Review

- Round 1: Done
- Round 2: Done
## Notes

- Verify requested integration of origin/master. At e8b77e8 the runner needs both test-runner.helpers.cs and mtp-validation-launcher.cs. The session test now sets JARIBU_VALIDATION_SESSION_LOG through the shared launcher. All other validation children clear it to keep discovery stable. Retained the newer task record with the completed duration fix.

- Resumed 2026-12-27 under the approved scope expansion. No Blocked section remained in the kitchen.
- Confirmed all 30 child calls before editing. The node identity launcher inherited both tags and lacked a deadline. The harness inherited the exclude tag.
- Removed the duplicate Basic listing and two non-strict PassingPath runs. The exact harness tables remain, along with the checks for unrelated signature warnings and empty tests. The strict run, unknown class, row selection and CLI precedence exercise different cases.
- Discarded an initial timing attempt because coverage recompiled edited sources. Restored the original tests and completed the baseline before reapplying the changes.

## Results

The three MTP test files now share a launcher that builds the validation project once per runner process. Each of the 28 child tests (including the new session fixture test) uses `--no-build`, a four-minute deadline and explicit tag variables. The duration probe clears both inherited tag filters so its Suite-tagged fixture runs all input rows. Both legs of the Jaribu-filtered suite passed before integration with master.

### How to validate

#### CI conflict fix

Integrated origin/master at 0fa12fb, including 6d31dc9. The shared launcher still clears both inherited tags. The harness now compares every reported node, including any unexpected skipped node.

- Smoke with `./bin/dev build` (passed), then `./bin/dev test tests/timewarp-jaribu/single-file-tests/mtp/mtp-validation-harness.cs tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs`.
- Expect exact node tables and one near-miss warning with zero skipped nodes.
- `mtp-validation-harness.cs` passed 6/6.
- `mtp-node-identity.cs` passed 9/9.
- `ganda repo audit --fix` passed 50 checks with 0 failures and one written-paths warning for three unmatched paths.

#### Verify fix pass

- Smoke with `./bin/dev build` (passed, including the MTP runner), then `./bin/dev test tests/timewarp-jaribu/single-file-tests/mtp/mtp-validation-harness.cs tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs tests/timewarp-jaribu/single-file-tests/mtp/mtp-tag-filter.cs`.
- Expect one fixture creation, both class uses and one disposal in the session log. Other runs must still match the exact discovery tables.
- `mtp-validation-harness.cs` passed 6/6.
- `mtp-node-identity.cs` passed 9/9.
- `mtp-tag-filter.cs` passed 1/1.
- `mtp-validation-launcher.cs` has no standalone guard. All three files exercise it.
- `ganda repo audit --fix` passed 50 checks with 0 failures and one written-paths warning for three unmatched paths.

#### Original implementation

- Smoke with `./bin/dev build` (passed), then `./bin/dev test tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs tests/timewarp-jaribu/single-file-tests/mtp/mtp-tag-filter.cs tests/timewarp-jaribu/single-file-tests/mtp/mtp-validation-harness.cs`.
- Expect the children to honor only their own tag selections and the exact node tables to match.
- `mtp-node-identity.cs` passed 9/9.
- `mtp-tag-filter.cs` passed 1/1.
- `mtp-validation-harness.cs` passed 5/5.
- `mtp-validation-launcher.cs` has no standalone guard. All three runfiles include it and CI compiles it in the MTP runner.
- `JARIBU_FILTER_TAG=Jaribu JARIBU_EXCLUDE_TAG=Suite ./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.durations.cs` passed 5/5. Expect all six multi-file cases and all four single-file cases even when the parent excludes Suite.
- Task 131 timing with `time ./bin/dev test --filter-tag Jaribu` on this machine. Before the launcher change the runfile leg took 13m05.431s (213 passed, 6 failed, 57 skipped). After the launcher change it took 9m34.989s (216 passed, 3 duration failures, 57 skipped). Both attempts stopped before MTP.
- After isolating the duration probe the same command passed in 17m22.026s across both legs. Runfile and MTP each reported 219 passed, 0 failed and 57 skipped. MTP reported 8m10.781s. The earlier attempts provide no two-leg baseline.
- `ganda repo audit --fix` passed 50 checks with 0 failures and one written-paths warning for three unmatched paths.

### Review disposition

- Round 1, effort 2, roster `general`, reviewed at 851882fce. Disposition: `accepted-exceptions`.
- Counts: 0 bugs, 0 suggestions, 1 nit (0 open, 0 fixed, 1 wontfix).
- M1 (nit, wontfix): the first launcher call in a process now runs the shared build before its child, so the harness's five-minute method timeout can end before the build and child deadlines (four minutes each). Accepted because the first harness method took 41 seconds including the build in the recorded run, and only the timeout message is lost.
- The goal restatement matches the task. No misread.
- Not covered by the record: the full `./bin/dev test --filter-tag Jaribu` run predates the origin/master merge. After the merge only the three MTP files and the build were rerun. CI covers the rest.
- Round 2, effort 1, roster `general`, reviewed the CI conflict fix (851882fce to 2a1c47fda). Disposition: `accepted-exceptions`.
- Final counts: 0 bugs, 0 suggestions, 1 nit (0 open, 0 fixed, 1 wontfix). No new findings. M1 is unchanged and stays wontfix.
- The merge resolution keeps both sides: task 113's exact comparison with no ignored node, and this task's shared launcher and cleared tag variables.
- Not covered by the record: `mtp-tag-filter.cs`, `test-runner.durations.cs` and the full filtered suite were not rerun after the second merge. CI on PR #107 covers them. It was still queued at review time.
- Records: `review/review-framework.md`, `review/round-1/merged.md` and `review/round-2/merged.md` (host-written), `review/disposition.md`.
