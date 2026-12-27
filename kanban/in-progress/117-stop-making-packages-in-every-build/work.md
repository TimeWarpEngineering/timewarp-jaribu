## Session

- Implementation: task 117, implementer-codex (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T07:36:48Z

## Goal (implementer restatement)

- Stop making packages in every build.
- RR-build-release-07: Evidence gap: every build also makes packages that nobody uses.
- Read the NU5026 note in the workflow-command.cs Design region first.
- Check that each place still looks as described before changing it (snapshot b64f65aa9).
- Remove GeneratePackageOnBuild (source/Directory.Build.props:9), and use dotnet pack with the release property in the pack step.
- Check first that this compiles, because the NU5026 error described in that Design region comes from the setting.
- If the setting must stay, write the reason beside it. The time saved has not been measured.
- Change only what this card names. Stop before a release.

## Notes

- Confirmed the source packaging switch and the root output directory. The root setting still directs explicit packs to the local feed.
- The first workflow smoke with the macos tag reached pack but failed with NETSDK1085. PackJaribuAnalyzer calls Build, so the final pack allows that target to run. Both the forced rebuild and pack set JaribuExposeInternals=false.
- No timing comparison or release was performed.

## Results

Ordinary builds no longer generate NuGet packages. The CI pack step explicitly runs dotnet pack after rebuilding Release assemblies with test access disabled. The workflow verified both packages and ran the consumer smoke test.

### How to validate

- Smoke — Run `./bin/dev build` from a fresh checkout with the CLI installed. Passed with no .nupkg files.
- Ran the following files sequentially in one `./bin/dev test <files>` invocation.
  - `tests/timewarp-jaribu/single-file-tests/core/release-gate.decisions.cs` — 3 passed.
  - `tests/timewarp-jaribu/single-file-tests/mtp/mtp-review-cleanups.cs` — 10 passed.
  - `tests/timewarp-jaribu/single-file-tests/mtp/testing-platform-props.transitive-consumer.cs` — 1 passed.
- Smoke — `GITHUB_EVENT_NAME=push JARIBU_FILTER_TAG=Output ./bin/dev workflow --pack` passed.
- Expect — Only step 3 creates packages in artifacts/packages. Confirmed exactly TimeWarp.Jaribu and TimeWarp.Jaribu.TestingPlatform at 1.0.0-beta.28, correct layouts, no InternalsVisibleTo grants and a passing consumer check.
- `ganda repo audit --fix` — passed with 49 checks, 0 failures and 2 warnings (another live task and unmatched paths).
