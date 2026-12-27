## Session

- Implementation: Codex, task 103 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T02:19:35Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session ceb04881-fbb6-4935-ac2f-8a8156d711e4, max-turns 80, artifacts verdict.json — 2026-12-27T02:22:08Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T02:31:24Z

## Goal (implementer restatement)

Make every test file compile on its own, and delete `run-tests.cs`

- **RR-testing-platform-01:** Two MTP test files do not compile when run on their own.
- **RR-runner-tests-04:** Delete `run-tests.cs`, a second CI runner that nothing runs.

- Build `mtp-node-identity.cs` and `mtp-review-cleanups.cs` alone first, to confirm the errors.
- Set the four opt-out properties once, in a `Directory.Build.props` under `single-file-tests/`. Delete the copy in `test-runner.tautology.cs`. Add the missing `#:include` for `ReleaseGate` to `mtp-review-cleanups.cs`.
- Delete `multi-file-runners/run-tests.cs`, its `InternalsVisibleTo` line, and its mentions in `agent.md` and `test-plan.md`. Point `agent.md` at `dev test`.
- Delete the property at `ci-test-suite.cs:77`. Leave `benchmark-measure.cs:194`, which nobody has checked.

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

- M1 requires the combined CI runner to compile shared sources once while preserving both standalone includes.

- Before editing, `dotnet run --file tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs` failed with CS7022 on the generated MicrosoftTestingPlatformEntryPoint.Main.
- Before editing, `dotnet run --file tests/timewarp-jaribu/single-file-tests/mtp/mtp-review-cleanups.cs` failed with CS0246 on DevCli.Commands.
- CI uses the released 11.0.x SDK. Local SDK 11.0.101. The benchmark property stays unchanged.
- `dotnet run --file tools/dev-cli/dev.cs -- self-install` succeeded after the CI endpoint edit.

## Results

Standalone tests now share the four MTP opt-outs so each runfile keeps its own entry point. The cleanup tests include ReleaseGate directly. The combined CI runner now compiles shared sources only once, so both standalone tests can include ReleaseGate without triggering CS2002. Removed the unused run-tests.cs runner and its internal access grant, updated the test instructions, and dropped the experimental transitive directives property from the CI command.

### How to validate

- Smoke with `./bin/dev build` (passed), then `./bin/dev test tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs tests/timewarp-jaribu/single-file-tests/mtp/mtp-review-cleanups.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.tautology.cs`.
- Expect all three files to compile independently and exit successfully. CI runs the combined suite.
- `mtp-node-identity.cs` passed 9 of 9.
- `mtp-review-cleanups.cs` passed 10 of 10.
- `test-runner.tautology.cs` passed 22 of 22.
- `ganda repo audit --fix` passed 49 checks with 0 failures and 2 notices (live task 102 and three unmatched written paths).

#### Fix pass for M1

- Smoke with `./bin/dev build` (passed), then `./bin/dev test tests/timewarp-jaribu/single-file-tests/mtp/mtp-review-cleanups.cs tests/timewarp-jaribu/single-file-tests/core/release-gate.decisions.cs`.
- `mtp-review-cleanups.cs` passed 10 of 10.
- `release-gate.decisions.cs` passed 5 of 5.
- `dotnet publish tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs -p:PublishAot=false -o "$(mktemp -d)/out"` compiled the combined runner without warnings. Expect no CS2002. This runner has no standalone guard. CI runs the suite.
- `ganda repo audit --fix` passed 49 checks with 0 failures and 2 notices (live task 102 and three unmatched written paths).

### Review

- Round 1, effort 1, roster `general`, on commit 0e24930. Framework: `review/review-framework.md`. Round files: `review/round-1/`.
- Round 1 found 1 suggestion (M1, new CS2002 duplicate-source warning in the CI runner). The fix pass addressed M1 with a case-sensitive distinct list of source paths before CoreCompile in the CI runner only.
- Round 2, effort 1, roster `general`, on commit 6e67613, reviewed the fix delta. Round files: `review/round-2/`. The CI runner's source list goes from 55 entries to 54, and `release-gate.cs` appears once. No new findings.
- Final counts: 0 open, 1 fixed (suggestion), 0 wontfix. Disposition: clean.
- The goal restatement matches the task. No misread.
