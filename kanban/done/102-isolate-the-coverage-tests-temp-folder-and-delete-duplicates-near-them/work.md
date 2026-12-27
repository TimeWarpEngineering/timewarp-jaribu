## Goal (implementer restatement)

Isolate the coverage tests' temp folder, and delete duplicates near them.

- RR-run-artifacts-03: Coverage tests share one fixed temp folder across runs.
- Give each process its own folder in `test-runner.runfile-coverage.fake-dotnet.cs:22-39`, and delete it afterwards.
- RR-run-artifacts-09: Small duplicates and leftovers to delete.
- Read the durations file in tests with `SlowTestReport.Read`, and delete the second reader in `test-runner.durations.cs`.
- Delete the temp files that those tests leave behind.
- Delete the two pass-through methods at `jaribu-telemetry.cs:275-283`.
- The on/off parsing in RR-run-artifacts-09 belongs to task 129.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Session

- Round 2 fix for M3. Use the CI runner target from origin/master (d22a9ef) unchanged and remove the redundant parent target. The host owns branch integration.
- Fix pass for M1 and M2. Keep both standalone includes, compile shared helpers once and validate both multi-file runners.
- Implementation: task 102, 2026-12-27. Confirmed the shared directory, duplicate JSON reader, uncollected files and both forwarding methods in the claimed tree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T02:09:21Z
- Verify fix pass on 2026-12-27 resolved the durations test conflict with origin/master (b1f0c6d39). Kept task 099’s runtime skip assertions using DurationRow and retained the disposable workspace.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T02:11:51Z
- Conflict: verify found origin/master (b1f0c6d39) conflicting in tests/timewarp-jaribu/single-file-tests/core/test-runner.durations.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T02:09:28Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 508617ce-5e60-4acc-a0aa-3a837413f735, max-turns 80, artifacts verdict.json — 2026-12-27T02:16:32Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T03:01:08Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T03:41:55Z

## Results

Each coverage manifest probe now puts its fake dotnet in its own disposable workspace so concurrent worktrees cannot replace each other's executable. The durations tests clean up their files on disposal and read them with the CLI's `SlowTestReport.Read`. Telemetry and durations now call the same formatting and outcome methods directly. The CI runner uses the existing target from task 103 to compile the shared reader once. The MTP project needs no extra target.

### How to validate

- Smoke with `./bin/dev build`. Expect a successful build. Passed.
- Run `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.durations.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs` sequentially.
- `test-runner.durations.cs` passed 5/5. Expect correct rows, tags, skipped timings, directory selection and opt-out behavior. No new durations workspaces remained in the temp directory.
- `test-runner.runfile-coverage.cs` passed 16/16. Expect all four manifest probes to resolve or reject the local tool as configured. No new manifest workspaces remained.
- `test-runner.runfile-coverage.fake-dotnet.cs` ran through the coverage entry point. No standalone guard.
- `test-runner.runfile-coverage.launch.cs` ran through the coverage entry point. No standalone guard.
- `test-runner.runfile-coverage.manifest.cs` ran through the coverage entry point. No standalone guard.
- `ganda repo audit --fix` passed on both the initial and resolved trees with 50 checks, zero blocking failures and one advisory for three unmatched paths in the existing configuration.
- After conflict resolution, `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.durations.cs` passed 5/5. Expect six multi-file records, including a runtime skip with a null duration.

#### Round 1 fixes (M1 and M2)

- Smoke with `./bin/dev build`. Passed. Expect the repository to build successfully.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/{test-runner.durations,slow-tests.report,test-runner.runfile-coverage}.cs` passed sequentially.
- `test-runner.durations.cs` passed 5/5 with the shared reader.
- `slow-tests.report.cs` passed 4/4 with its own include.
- `test-runner.runfile-coverage.cs` passed 16/16, including `test-runner.runfile-coverage.deterministic.cs` (no standalone guard).
- For both runner commands, set `export JARIBU_DURATIONS_PATH="$PWD/artifacts/jaribu/"`. Expect no CS2002 or TW0007, all tests passing and separate Cobertura reports.
- `dotnet run --file tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs -p:ExperimentalFileBasedProgramEnableTransitiveDirectives=true` passed 276/276 and wrote `artifacts/coverage/runfile/coverage.cobertura.xml`.
- `dotnet run --project tests/timewarp-jaribu/multi-file-runners/mtp-runner/timewarp-jaribu-tests-mtp.csproj -c Release -- --results-directory "$PWD/artifacts/coverage" --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml` passed 276/276 and wrote `artifacts/coverage/coverage.cobertura.xml`. Neither runner logged CS2002 or TW0007.
- `ganda repo audit --fix` passed 50 checks with zero failures and the existing written-paths warning for three unmatched paths.

#### Round 2 fix (M3)

- Smoke with `./bin/dev build`. Passed. Expect a successful build.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.durations.cs` passed 5/5. Expect standalone compilation with the shared reader.
- For both runner commands, set `export JARIBU_DURATIONS_PATH="$PWD/artifacts/jaribu/"`. Expect no CS2002 or TW0007, all tests passing and separate Cobertura reports.
- `dotnet run --file tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs -p:ExperimentalFileBasedProgramEnableTransitiveDirectives=true` passed 276/276 and wrote `artifacts/coverage/runfile/coverage.cobertura.xml`.
- `dotnet run --project tests/timewarp-jaribu/multi-file-runners/mtp-runner/timewarp-jaribu-tests-mtp.csproj -c Release -- --results-directory "$PWD/artifacts/coverage" --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml` passed 276/276 and wrote `artifacts/coverage/coverage.cobertura.xml`. Neither runner logged CS2002 or TW0007.
- `ganda repo audit --fix` passed 50 checks with zero failures and the existing written-paths warning for three unmatched paths.

### Review disposition

- Disposition: `clean`. Three rounds, effort 1, `general` reviewer. Files are under `review/` (`review-framework.md`, `round-3/merged.md`).
- Final counts: 1 bug fixed (M1), 2 suggestions fixed (M2, M3), 0 open, 0 wontfix.
- M3: removed the parent target. The CI target matches the blob in origin/master at d22a9ef. Both runners passed on the task branch without merging master.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Blocked — open M3
- Round 3: Done
