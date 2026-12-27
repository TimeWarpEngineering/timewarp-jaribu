## Session
- 2026-12-27, implement-fix-3 resolved the PR conflicts with master at 380e4d0 in agent.md, readme.md and the CiTestSuite Design comments. The separate macOS schedule and the filtered MTP exception both apply.

- 2026-12-27, implement-fix-2 addressed round 1 findings M1 and M2.

- 2026-12-27, task 131 implementer in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T09:56:21Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 3c718763-b056-4a52-98e4-60f049e20efb, max-turns 80, artifacts verdict.json — 2026-12-27T09:58:13Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T10:07:51Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T10:15:12Z
- Conflict: ci found origin/master (5cbe6da38) conflicting in agent.md, readme.md, tools/dev-cli/endpoints/ci-test-suite.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T10:09:39Z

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
- Round 2: Done
- Round 3: Done
## Notes

Task 105 recorded 17m22.026s for both Jaribu-filtered legs after launcher and probe fixes, including 8m10.781s in MTP. Its record has no per-class breakdown. Task 094's RR-runner-tests-03 measured runfile coverage (87s), node identity (43s), transitive consumer (20s), tautology detector (18s), validation harness (17s) and durations (15s). All six were still shared and CiTestSuite still ran both targets. Other probes, including MTP tag filtering, stay shared per the six-entry scope. No new timing measurement was made.

## Results

The CI runfile now owns the six child-process suites measured in RR-runner-tests-03. It still runs all 33 original entries with unchanged platform tags. The MTP adapter keeps the 27 shared entries and no longer compiles the five coverage partials included by the runfile. Coverage for the moved suites now comes from the runfile report alone. The CI runfile still fails an empty selection. When an include or exclude tag is active, MTP accepts exit 8 because only the six extra suites may match. Unfiltered MTP runs still require tests.

### How to validate

- Smoke with `./bin/dev build` (passed).
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.runner-guards.cs` passed 7/7, including the registered-suite list check.
- Compared the XML lists with HEAD before committing and checked `dotnet msbuild tests/timewarp-jaribu/multi-file-runners/mtp-runner/timewarp-jaribu-tests-mtp.csproj -getItem:Compile` (passed). Expect the original 33 entries in the union, 27 shared and six exclusive to ci-runner, with no overlap.
- Expect CI to run the six suites only in the runfile leg when their existing tags match. The full two-leg run is left to CI.
- `ganda repo audit --fix` passed with 49 checks, 0 failures and 2 warnings. The report noted three unmatched written paths and a separate live walk on task 130.

### Fix pass validation

- Reinstalled the CLI with `dotnet run --file tools/dev-cli/dev.cs -- self-install` and ran `./bin/dev build`. Both passed.
- Ran `./bin/dev test tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs tests/timewarp-jaribu/single-file-tests/mtp/testing-platform-props.transitive-consumer.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.cs` sequentially in one call.
  - `mtp-node-identity.cs` passed 9/9.
  - `testing-platform-props.transitive-consumer.cs` passed 1/1.
  - `test-runner.silent-no-ops.cs` passed 16/16, including the empty tag selection failure.
- Smoke the Release host directly on Linux with `host=tests/timewarp-jaribu/multi-file-runners/mtp-runner/bin/Release/net11.0/timewarp-jaribu-tests-mtp` and no inherited tag filters. Expect both OS filters to select zero and exit 0, and the unfiltered host to execute the shared tests.
  - `JARIBU_FILTER_TAG=macos "$host" --ignore-exit-code 8` filtered out 208 and exited 0.
  - `JARIBU_FILTER_TAG=windows "$host" --ignore-exit-code 8` filtered out 208 and exited 0.
  - `"$host"` without filters or ignored exit codes passed 210/210 and exited 0.
- `ganda repo audit --fix` passed 50 checks with zero failures and one written-paths warning for three unmatched paths.

### Review

- Round 1 (effort 1, `general`): M1 bug open (the MTP target selects zero tests under `JARIBU_FILTER_TAG=macos` or `windows` and exits 8, so both CI legs fail) and M2 suggestion open (documentation and Design text still say both runners compile one set). Fix pass M1 handles nonblank passed or inherited tag filters, with explicit values taking precedence. M2 corrects the runner documentation and source comments. Findings are under `review/round-1/`.
- Round 2 (effort 1, `general`, fix delta at e8c6c14): M1 fixed, M2 fixed, no new findings. One targeted command checked M1 through `dotnet test`, the path `CiTestSuite` uses, because the fix pass ran only the host directly. With `JARIBU_FILTER_TAG=windows`, the coverage arguments and `--ignore-exit-code 8`, it ran zero tests and exited 0 on Linux. Findings are under `review/round-2/`.
- Round 3 (effort 1, `general`, merge of master at 6c0ddcb, tip 4ad9f51): the conflict resolution keeps both sides, M1 and M2 stay fixed, no new findings. No targeted command was run. Findings are under `review/round-3/`.
- Final counts: bug 1 fixed, suggestion 1 fixed, 0 open, 0 wontfix. Disposition: `clean`.

### Conflict resolution validation

- Smoke with `dotnet run --file tools/dev-cli/dev.cs -- self-install` and `./bin/dev build`. Both passed.
- Ran `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.tag-filter.cs tests/timewarp-jaribu/single-file-tests/mtp/mtp-tag-filter.cs` in order.
  - `test-runner.tag-filter.cs` passed 14/14.
  - `mtp-tag-filter.cs` passed 1/1.
- Expect Ubuntu to run unfiltered, Windows to select Windows tests and the independent daily or manual macOS workflow to select macOS tests. The runfile requires a match even when filtered MTP has none.
- `ganda repo audit --fix` passed 50 checks with zero failures and one written-paths warning for three unmatched paths.
