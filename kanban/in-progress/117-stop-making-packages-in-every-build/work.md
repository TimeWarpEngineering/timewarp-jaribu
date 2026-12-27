## Session

- Implementation: task 117, implementer-codex (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T07:36:48Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 6d1b7073-4d0a-4c14-a340-21305a190788, max-turns 80, artifacts verdict.json — 2026-12-27T07:39:00Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T07:46:50Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T07:58:12Z

## Goal (implementer restatement)

- Stop making packages in every build.
- RR-build-release-07: Evidence gap: every build also makes packages that nobody uses.
- Read the NU5026 note in the workflow-command.cs Design region first.
- Check that each place still looks as described before changing it (snapshot b64f65aa9).
- Remove GeneratePackageOnBuild (source/Directory.Build.props:9), and use dotnet pack with the release property in the pack step.
- Check first that this compiles, because the NU5026 error described in that Design region comes from the setting.
- If the setting must stay, write the reason beside it. The time saved has not been measured.
- Change only what this card names. Stop before a release.

- M1 Remove the forced rebuild and explain how pack compiles with grants off.
- M2 Remove the preliminary Release build and keep both packs and consumer assertions.
- M3 Describe dotnet pack in the release guide.
- M4 Remove both redundant source opt-outs and keep IsPackable=false.
- Fix NETSDK1004 for timewarp-jaribu-instrument on Ubuntu and macOS when tests run before pack.

## Review

- Fix pass 2 addressed M1 through M4. Pack now handles compilation in the workflow and test. The guide describes the command, and the analyzer and instrument retain only IsPackable=false for packaging.
- Round 2: Done
- Round 3: Done
## Notes

- Confirmed the source packaging switch and the root output directory. The root setting still directs explicit packs to the local feed.
- The first workflow smoke with the macos tag reached pack but failed with NETSDK1085. PackJaribuAnalyzer calls Build, so the final pack allows that target to run. The fix pass removed the forced rebuild because dotnet pack now compiles with JaribuExposeInternals=false.
- No timing comparison or release was performed.

## Results

Ordinary builds no longer generate NuGet packages. The CI pack step runs dotnet pack with test access disabled for each Release package. The transitive consumer test packs both projects directly into its isolated feed. The workflow verified both packages and ran the consumer smoke test. Instrumented fixtures now restore their build tool through a private project reference and use its resolved output path, so tests can run before pack even in isolated coverage builds.

### How to validate

- Smoke — Run `./bin/dev build` from a fresh checkout with the CLI installed. Passed with no .nupkg files.
- Ran the following files sequentially in one `./bin/dev test <files>` invocation.
  - `tests/timewarp-jaribu/single-file-tests/core/release-gate.decisions.cs` — 3 passed.
  - `tests/timewarp-jaribu/single-file-tests/mtp/mtp-review-cleanups.cs` — 10 passed.
  - `tests/timewarp-jaribu/single-file-tests/mtp/testing-platform-props.transitive-consumer.cs` — 1 passed.
- Smoke — `GITHUB_EVENT_NAME=push JARIBU_FILTER_TAG=Output ./bin/dev workflow --pack` passed.
- Expect — Only step 3 creates packages in artifacts/packages. Confirmed exactly TimeWarp.Jaribu and TimeWarp.Jaribu.TestingPlatform at 1.0.0-beta.28, correct layouts, no InternalsVisibleTo grants and a passing consumer check.
- `ganda repo audit --fix` — passed with 49 checks, 0 failures and 2 warnings (another live task and unmatched paths).

#### Fix pass 2

- Smoke — `./bin/dev build` passed. The existing package list and modification times were unchanged.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/mtp/testing-platform-props.transitive-consumer.cs` — 1 passed without a preliminary build.
- Smoke — `GITHUB_EVENT_NAME=push JARIBU_FILTER_TAG=Output ./bin/dev workflow --pack` passed without the forced rebuild.
- Expect — The package gate accepted exactly TimeWarp.Jaribu and TimeWarp.Jaribu.TestingPlatform 1.0.0-beta.28 with no test grants. The consumer check passed.
- `ganda repo audit --fix` — 50 passed, 0 failed, 1 written-paths warning for three unmatched paths.

#### Fix pass 3

- Smoke — `./bin/dev build` passed.
- `ArtifactsPath="$PWD/artifacts/fix117/isolated" ./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.tautology.cs` — 22 passed.
- Expect — The fresh artifacts directory contained both `obj/timewarp-jaribu-instrument/project.assets.json` and `bin/timewarp-jaribu-instrument/debug/timewarp-jaribu-instrument.dll` before pack.
- `tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs` has no `#if !JARIBU_MULTI` guard. CI runs this aggregate runner.
- `ganda repo audit --fix` — 50 passed, 0 failed, 1 written-paths warning for three unmatched paths.

### Review

- Round 1 (effort 1, general): 0 bugs, 2 suggestions and 2 nits open (M1 to M4). See fix pass 2 above. The findings are in `review/round-1/`.
- Round 2 (effort 1, general): reviewed fix commit f5d4430. M1 to M4 are fixed, with no new findings. The findings are in `review/round-2/`.
- Round 3 (effort 1, general): reviewed fix commit d3d6742. M1 to M4 stay fixed, with no new findings. The findings are in `review/round-3/`.
- Targeted check for the red Ubuntu CI step, in a clean temporary copy: `dotnet build tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs -c Release` restored and built the instrumenter, passed, and made no packages.
- Final counts: 0 open, 4 fixed (2 suggestions, 2 nits), 0 wontfix. Disposition: clean.
- Restatement check: it matches the task. No misread.
- Targeted check for M1, in a temporary copy: built the testing platform in Release with grants on, then ran one incremental `dotnet pack` with `JaribuExposeInternals=false`. The packed assembly had no grants.
