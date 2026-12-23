## Goal (implementer restatement)

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-jaribu.
Filter: (all)
Outdated:
- TimeWarp.Amuru 3.0.0-beta.17 -> 3.0.0-beta.18 (library: source/timewarp-jaribu/timewarp-jaribu.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Nuru 4.0.0-beta.27 -> 4.0.0-beta.28 (dev-only: tools/dev-cli/Directory.Build.props)
- TimeWarp.Nuru.DevCli 4.0.0-beta.27 -> 4.0.0-beta.28 (dev-only: tools/dev-cli/Directory.Build.props)
- Roslynator.Analyzers 5.0.1 -> 5.1.0 (dev-only: PrivateAssets=all on Directory.Build.props)
- Roslynator.CodeAnalysis.Analyzers 5.0.1 -> 5.1.0 (dev-only: PrivateAssets=all on Directory.Build.props)
- Roslynator.Formatting.Analyzers 5.0.1 -> 5.1.0 (dev-only: PrivateAssets=all on Directory.Build.props)
- TimeWarp.Amuru.Tools 3.0.0-beta.17 -> 3.0.0-beta.18 (library: source/timewarp-jaribu/timewarp-jaribu.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TUnit 1.92.1 -> 1.95.10 (dev-only: benchmarks/tunit/tunit-bench.csproj)
- OpenTelemetry 1.21.0 -> 1.22.0 (library: source/timewarp-jaribu/timewarp-jaribu.csproj has no PrivateAssets=all)
- OpenTelemetry.Exporter.OpenTelemetryProtocol 1.21.0 -> 1.22.0 (library: source/timewarp-jaribu/timewarp-jaribu.csproj has no PrivateAssets=all)
Bump the dev-only pins in this same task, so one release carries them.
After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`. When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff. Hand-fix only the ids it reports with no code fix and the sites it leaves. Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
Edit Directory.Packages.props in this repo only.
Microsoft.CodeAnalysis.CSharp.CodeStyle ceiling Microsoft.CodeAnalysis.CSharp.CodeStyle=sdk-roslyn (5.12.0), selected 5.12.0, deferred incompatible 5.13.0
Microsoft.CodeAnalysis.CSharp ceiling Microsoft.CodeAnalysis.CSharp=sdk-roslyn (5.12.0), selected 5.12.0, deferred incompatible 5.13.0

Version: set <Version> in source/Directory.Build.props from 1.0.0-beta.26 to 1.0.0-beta.27 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

Implement task 093 in the claimed worktree for the beta.27 wave.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-23T05:44:52Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session ffacd44a-337d-407d-b0c0-3b051e218c4e, max-turns 80, artifacts verdict.json — 2026-12-23T05:46:17Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-23T05:47:52Z

## Results

Update Amuru and its tools to 3.0.0-beta.18, OpenTelemetry and its OTLP exporter to 1.22.0, Nuru and DevCli to 4.0.0-beta.28, the three Roslynator analyzers to 5.1.0, and TUnit to 1.95.10. Set Jaribu to 1.0.0-beta.27 and keep both SDK-bound Roslyn pins at 5.12.0.

### How to validate

- Smoke — run `./bin/dev build` in the claimed worktree.
- Expect — the build succeeds without new analyzer diagnostics. Verify the ten central pins against task 093 and the package version in `source/Directory.Build.props`.
- Smoke — run `./bin/dev framework-compare --runs 1 --workloads startup --hosts tunit --skip-in-process` to exercise the benchmark project outside the solution.
- Expect — `benchmarks/results/latest.md` lists TUnit 1.95.10 and one startup case with cold and warm measurements.

### Gate results

- `./bin/dev build` passed without new diagnostics. No analyzer fixes were needed.
- No production source or test files changed. CI runs the full suite.
- Python XML checks passed for all ten requested pins, both Roslyn ceilings and the Jaribu version.
- Both generated NuGet manifests use 1.0.0-beta.27. Jaribu declares the updated Amuru and OpenTelemetry dependencies, and TestingPlatform references Jaribu 1.0.0-beta.27.
- `ganda repo audit --fix` passed all 46 checks with zero warnings.

### Round 1 follow-up

M1 addressed. The TUnit startup command above exited 0 at `473e7a2`. The host built and ran one generated case in both cold and warm launches. Both `benchmarks/tunit/obj/project.assets.json` and the benchmark report confirmed TUnit 1.95.10. No product change was needed for this finding.

### Review disposition

- Disposition: clean. Two rounds, effort 1, roster `general`.
- Final counts: bug 0 open, 1 fixed (M1); suggestion 0; nit 0; no `wontfix`.
- Round 2 read the local benchmark report and `project.assets.json`. Both show TUnit 1.95.10, measured at `473e7a2`.
- Artifacts: `review/review-framework.md`, `review/round-1/`, `review/round-2/`.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
