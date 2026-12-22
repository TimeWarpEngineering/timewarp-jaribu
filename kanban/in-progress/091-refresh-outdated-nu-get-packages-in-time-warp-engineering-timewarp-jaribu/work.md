# Work — task 091

## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-jaribu (filter TimeWarp*).
- TimeWarp.Terminal 2.0.0-beta.8 -> 2.0.0-beta.9 (library pin).
- TimeWarp.Build.Tasks 2.0.1-beta.3 -> 2.0.1-beta.4 (dev-only).
- TimeWarp.SourceGenerators 1.0.0-beta.22 -> 1.0.0-beta.23 (dev-only).
- Bump the dev-only pins in this same task, so one release carries them.
- After the bump, build; commit the bump; for each new diagnostic id run `ganda repo fix <ID> --dry-run`, apply shipped code fixes with `ganda repo fix <ID>` and commit; hand-fix ids with no code fix and leftover sites; hand-fix text-deleting ids (TWA0053).
- Edit Directory.Packages.props in this repo only.
- Set <Version> in source/Directory.Build.props from 1.0.0-beta.24 to 1.0.0-beta.25 (suffix -beta.N).

## Results

This bumps the TimeWarp packages in this repo and sets the version to 1.0.0-beta.25. The three pins the task named are bumped: TimeWarp.Terminal, TimeWarp.Build.Tasks 2.0.1-beta.4, and TimeWarp.SourceGenerators 1.0.0-beta.23. Terminal ends at 2.0.0-beta.10, because `ganda repo audit --fix` moved it past the beta.9 the task named. SourceGenerators 1.0.0-beta.23 extends TWA0023 (type-stem identifiers) to lambda and local function parameters. `ganda repo fix TWA0023 --dry-run` reported no shipped code fix and 186 sites, so every site was hand-fixed: each parameter was renamed to its type stem (for example `r` to `testNodeInfo`, `table` to `tableBuilder`), with a prefix where the plain stem would clash (`candidateMethodDefinition`, `leftSignozGroup`/`rightSignozGroup`, `attemptCancellationToken`, `versionKeyValuePair`). The dev-cli runfile also compiles TimeWarp.Nuru.DevCli package content, and 4.0.0-beta.26 of that content fails the new TWA0023. TimeWarp.Nuru and TimeWarp.Nuru.DevCli therefore move to 4.0.0-beta.27, which ships the fixed content (see Spec corrections). `ganda repo audit --fix` then bumped TimeWarp.Amuru and TimeWarp.Amuru.Tools to 3.0.0-beta.17 and TimeWarp.Terminal to 2.0.0-beta.10. Those bumps are committed as the audit's baseline. No suppression was added.

### How to validate

Smoke: `./bin/dev build`, then `ganda repo fix TWA0023 --dry-run`.
Expect: the build succeeds with 0 warnings and 0 errors, and the dry run reports `0 remain`.

Gates run on the final tree (commit after the audit --fix bump):

- `dotnet run --file tools/dev-cli/dev.cs -- self-install` — success (dev-cli runfile compiles with DevCli 4.0.0-beta.27)
- `./bin/dev build` — Build completed successfully, 0 warnings, 0 errors
- `./bin/dev test <23 files>` — 23 passed, 0 failed:
  - tests/timewarp-jaribu/single-file-tests/api/test-runner.multi-class-registration.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/api/test-runner.structured-results.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/core/test-runner.case-display.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/core/test-runner.discovery.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/core/test-runner.durations.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/core/test-runner.edges.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/core/test-runner.filter-parity.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/core/test-runner.input-identity.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/core/test-runner.parameterized.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/core/test-runner.runner-guards.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/core/test-runner.setup-once.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/core/test-runner.skip-exceptions.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/core/test-runner.tag-filter.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/core/test-runner.tag-filtering.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/core/test-runner.tautology.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/core/test-runner.telemetry.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/core/test-runner.timeout-policy.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/mtp/mtp-validation-harness.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/mtp/testing-platform-props.transitive-consumer.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/output/test-runner.reporting-cleanup.cs — PASS
  - tests/timewarp-jaribu/single-file-tests/core/slow-tests.report.cs — PASS (covers slow-tests-signoz.cs)
  - tests/timewarp-jaribu/single-file-tests/output/terminal-sink.tabular-output.cs — PASS (covers terminal-sink.cs)
- Not standalone runfiles (no `#if !JARIBU_MULTI` guard; CI runs them in the multi-file runners): test-runner.session-fixture.failure.cs, test-runner.silent-no-ops.filters.cs, test-runner.telemetry.fixtures.cs, test-runner.timeout-policy.fixtures.cs.
- tests/timewarp-jaribu/single-file-tests/mtp/mtp-review-cleanups.cs and mtp-node-identity.cs (cover JaribuTestFramework and MtpTreeFilter; neither file was edited) fail to build as standalone runfiles. The first needs `DevCli.Commands`, which only the mtp-runner project compiles in. The second clashes with the MTP-generated entry point. Both compile in timewarp-jaribu-tests-mtp.csproj, which `./bin/dev build` built, and CI runs them there.
- `ganda repo fix TWA0023 --dry-run` — no shipped code fix; 0 remain after the hand-fix (186 before)
- `ganda repo audit --fix` — the first run bumped Amuru/Amuru.Tools/Terminal (committed). The re-run on the final tree: 47 passed, 0 failed, 0 warnings, no changes.

### Review disposition

Round 1, roster general, effort 2. Counts: bug 0, suggestion 0, nit 0 (open 0, fixed 0, wontfix 0). Disposition: clean. The goal restatement matches the task; no misread. The host records `review/review-framework.md`, `review/round-1/`, and the disposition from this round. Review did not re-run build, test, or audit.

## Spec corrections

- Original: "Outdated: TimeWarp.Terminal 2.0.0-beta.8 -> 2.0.0-beta.9 / TimeWarp.Build.Tasks … / TimeWarp.SourceGenerators …" (three packages).
  Change: TimeWarp.Nuru and TimeWarp.Nuru.DevCli also move from 4.0.0-beta.26 to 4.0.0-beta.27. The dev-cli runfile compiles DevCli's package content files, and the 4.0.0-beta.26 content fails TWA0023 under SourceGenerators 1.0.0-beta.23 (about 25 sites in files under ~/.nuget, which cannot be edited). Without this bump `./bin/dev` cannot be rebuilt. The goal is unchanged: it is a refresh of outdated TimeWarp* packages.
- `ganda repo audit --fix` also bumped TimeWarp.Amuru and TimeWarp.Amuru.Tools 3.0.0-beta.15 -> 3.0.0-beta.17 and TimeWarp.Terminal 2.0.0-beta.9 -> 2.0.0-beta.10. These are audit policy, committed as the baseline.

## Review

- Round 1: Done

## Notes

- 186 TWA0023 sites were renamed with a small throwaway script outside the repo. It renamed each flagged lambda parameter and its uses within the lambda body, and skipped any site where the new name was already used in that body. The compiler caught one two-parameter comparer lambda that collapsed to one name; it was fixed by hand to `leftSignozGroup`/`rightSignozGroup`. Local-function parameters (`state`, `token`) were fixed by hand.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 26fbb521-dc01-4e9b-b38c-0aa9830cdd09, max-turns 500, Done — 2026-12-22T00:26:00Z
- Review oracle: round 1, general, effort 2, grok (Grok 4.7), session 01a29b24-6eb8-7880-91e8-78df216d9192, turn cap 120, Done — clean, 0 findings — 2026-12-22
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a29b24-6eb8-7880-91e8-78df216d9192, max-turns 120, artifacts verdict.json — 2026-12-22T00:31:41Z
