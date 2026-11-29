# Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-jaribu

## Description

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-jaribu.
Filter: TimeWarp.*
Outdated:
  TimeWarp.Amuru 3.0.0-beta.11 -> 3.0.0-beta.12 (library: source/timewarp-jaribu/timewarp-jaribu.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
  TimeWarp.Terminal 2.0.0-beta.2 -> 2.0.0-beta.3 (library: source/timewarp-jaribu/timewarp-jaribu.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
  TimeWarp.Build.Tasks 2.0.1-beta.1 -> 2.0.1-beta.2 (dev-only: PrivateAssets=all on Directory.Build.props)
  TimeWarp.Amuru.Tools 3.0.0-beta.11 -> 3.0.0-beta.12 (library: source/timewarp-jaribu/timewarp-jaribu.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
Bump the dev-only pins in this same task, so one release carries them.
Edit Directory.Packages.props in this repo only.

Version: set <Version> in source/Directory.Build.props from 1.0.0-beta.19 to 1.0.0-beta.20 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Goal (implementer restatement)

Ship the next Jaribu prerelease on current TimeWarp dependencies. In this repo's `Directory.Packages.props`, move the four pins the wave listed: TimeWarp.Amuru and TimeWarp.Amuru.Tools from 3.0.0-beta.11 to 3.0.0-beta.12, TimeWarp.Terminal from 2.0.0-beta.2 to 2.0.0-beta.3, and the dev-only TimeWarp.Build.Tasks pin from 2.0.1-beta.1 to 2.0.1-beta.2 so the same release carries it. Set `<Version>` in `source/Directory.Build.props` to 1.0.0-beta.20. The prerelease suffix uses a hyphen (`-beta.N`). The wave releases that version after merge.

Acceptance criteria:
- `Directory.Packages.props` pins TimeWarp.Amuru and TimeWarp.Amuru.Tools at 3.0.0-beta.12, TimeWarp.Terminal at 2.0.0-beta.3, and TimeWarp.Build.Tasks at 2.0.1-beta.2.
- `<Version>` in `source/Directory.Build.props` is 1.0.0-beta.20, which is newer than the last GitHub release (`v1.0.0-beta.18`) and the current 1.0.0-beta.19.
- Package pins change only in this repo's `Directory.Packages.props`.
- The library still builds against those pins. Tests that cover the types calling TimeWarp.Amuru and TimeWarp.Terminal pass. `ganda repo audit` passes, including `package-pin-currency`.

## Session

- Minted by ganda task wave run 20261128T223459Z-6b848e
- Boy-scout on the audit: `ganda repo audit --fix` wrote gitignored `.vscode/settings.json` for `vscode-window-icon`. Nothing from that file is committed.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-29T01:18:05Z
- Review oracle: reviewer (claude, model claude-opus-5-5), session not reported, effort 1 (general), turn cap 80, disposition clean — 2026-11-29
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session e1ccd667-c1fc-40e6-b17e-0a8b3df020aa, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-11-29T01:19:07Z

## Results

- Review: 1 round, effort 1, roster general. Final counts: 0 bug, 0 suggestion, 0 nit (0 open, 0 fixed, 0 wontfix). Disposition: clean. Paths: `review/review-framework.md`, `review/round-1/merged.md`, `review/disposition.md`.

- `Directory.Packages.props`: TimeWarp.Amuru and TimeWarp.Amuru.Tools 3.0.0-beta.11 -> 3.0.0-beta.12; TimeWarp.Terminal 2.0.0-beta.2 -> 2.0.0-beta.3; TimeWarp.Build.Tasks 2.0.1-beta.1 -> 2.0.1-beta.2. The Nuru comment is unchanged (beta.18 still depends on TimeWarp.Amuru 3.0.0-beta.10 or newer).
- `<Version>` in `source/Directory.Build.props` is 1.0.0-beta.20. The last GitHub release is `v1.0.0-beta.18`.
- `source/timewarp-jaribu/obj/project.assets.json` resolved TimeWarp.Amuru/3.0.0-beta.12, TimeWarp.Amuru.Tools/3.0.0-beta.12, TimeWarp.Terminal/2.0.0-beta.3, and TimeWarp.Build.Tasks/2.0.1-beta.2.
- `vscode-window-icon`: the first `ganda repo audit` reported that warning because `.vscode/settings.json` was missing. `ganda repo audit --fix` wrote the gitignored file. The closing audit passed with 0 warnings.

### How to validate

Smoke: `./bin/dev build`, then `dotnet run --file tests/timewarp-jaribu/single-file-tests/output/terminal-sink.tabular-output.cs --nologo`, then `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs --nologo`.
Expect: the build exits 0. `source/timewarp-jaribu/obj/project.assets.json` pins TimeWarp.Amuru and TimeWarp.Amuru.Tools at 3.0.0-beta.12, TimeWarp.Terminal at 2.0.0-beta.3, and TimeWarp.Build.Tasks at 2.0.1-beta.2. `<Version>` in `source/Directory.Build.props` is 1.0.0-beta.20. The terminal-sink runfile exits 0 with 7 passed. The runfile-coverage runfile exits 0 with 16 passed.

- Gate `./bin/dev build`: passed (`Build completed successfully!`).
- Gate `dotnet run --file tests/timewarp-jaribu/single-file-tests/output/terminal-sink.tabular-output.cs --nologo`: passed, 7 passed. Covers `TerminalSink`. Standalone runfile (`#if !JARIBU_MULTI`).
- Gate `dotnet run --file tests/timewarp-jaribu/single-file-tests/output/test-runner.diagnostic-terminal.cs --nologo`: passed, 5 passed. Covers `TestHelpers` and the terminal grand total. Standalone runfile (`#if !JARIBU_MULTI`).
- Gate `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.exit-and-helpers.cs --nologo`: passed, 5 passed. Covers `TestHelpers`. Standalone runfile (`#if !JARIBU_MULTI`).
- Gate `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.case-display.cs --nologo`: passed, 6 passed. Covers `TestHelpers.FormatTestName`. Standalone runfile (`#if !JARIBU_MULTI`).
- Gate `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.runner-guards.cs --nologo`: passed, exit 0. Covers `TerminalSink.OnRunCompletedAsync`. Standalone runfile (`#if !JARIBU_MULTI`).
- Gate `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.tautology.cs --nologo`: passed, 22 passed. Covers `TautologyReport`. Standalone runfile (`#if !JARIBU_MULTI`).
- Gate `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.telemetry.cs --nologo`: passed, 7 passed. Covers `JaribuTelemetry`, which calls TimeWarp.Amuru. Standalone runfile (`#if !JARIBU_MULTI`).
- Gate `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs --nologo`: passed, 16 passed. Covers `RunfileCoverage`, which calls TimeWarp.Amuru and TimeWarp.Terminal. Standalone runfile (`#if !JARIBU_MULTI`). The sibling `test-runner.runfile-coverage.*.cs` files are `#:include`s of this runfile, not separate entry points.
- Gate `ganda repo audit`: the first run exited 0 with `vscode-window-icon` as a non-blocking warning (`.vscode/settings.json` missing). After `ganda repo audit --fix`, the closing run passed: 45 passed, 0 failed, 0 warnings. `package-pin-currency` passed. Analyzer suppressions: 140, none above the baseline.

## Review

- Round 1: Done
