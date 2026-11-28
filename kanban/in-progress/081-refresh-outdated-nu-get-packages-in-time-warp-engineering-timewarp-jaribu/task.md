# Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-jaribu

## Description

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-jaribu.
Filter: (all)
Outdated:
  TimeWarp.Nuru 4.0.0-beta.16 -> 4.0.0-beta.18 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.Nuru.DevCli 4.0.0-beta.16 -> 4.0.0-beta.18 (dev-only: tools/dev-cli/Directory.Build.props)
  TUnit 1.87.0 -> 1.87.12 (dev-only: benchmarks/tunit/tunit-bench.csproj)
Every outdated pin is dev-only. Bump them. Do not change <Version> in source/Directory.Build.props: the wave merges this task and does not release this repo.
Edit Directory.Packages.props in this repo only.

## Session

- Minted by ganda task wave run 20261126T021837Z-0cb631
- Boy-scout on the audit: TimeWarp.Amuru and TimeWarp.Amuru.Tools 3.0.0-beta.10 -> 3.0.0-beta.11 (library pins; beta.11 published 2026-11-28). Recorded `readme.md` at 688 lines in `.timewarp/line-cap-baseline.json` (Markdown is counted, and the file was already that long on origin/master). `ganda repo audit --fix` wrote the gitignored `.vscode/settings.json` for `vscode-window-icon`.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-28T15:18:42Z
- Review oracle: claude (model claude-opus-5-5), effort 1, roster general, max-turns 80, session id not exposed, 1 round, disposition clean — 2026-11-28
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session c2f9d55d-7015-4492-9d7e-e8570c4bba81, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-11-28T15:20:00Z

## Goal (implementer restatement)

Bump the three outdated dev-only NuGet pins in `Directory.Packages.props`: TimeWarp.Nuru and TimeWarp.Nuru.DevCli from 4.0.0-beta.16 to 4.0.0-beta.18, and TUnit from 1.87.0 to 1.87.12. The dev CLI is the only consumer of the Nuru pins. The TUnit bench host is the only consumer of TUnit. Leave the product package version alone.

Acceptance criteria:
- `Directory.Packages.props` pins TimeWarp.Nuru and TimeWarp.Nuru.DevCli at 4.0.0-beta.18, and TUnit at 1.87.12.
- `<Version>` in `source/Directory.Build.props` stays 1.0.0-beta.19, because the wave merges this task and does not release this repo.
- The repo builds, the dev CLI compiles against the new Nuru pins, the TUnit bench host restores 1.87.12 and runs, and `ganda repo audit` passes.
- Audit failures that show up on that run are fixed here. `package-pin-currency` currently also requires TimeWarp.Amuru and TimeWarp.Amuru.Tools at 3.0.0-beta.11, because those pins ship in the library. `readme.md` is already 688 lines, so the Markdown line-cap adoption records that count in `.timewarp/line-cap-baseline.json`.

## Results

- `Directory.Packages.props`: TimeWarp.Nuru and TimeWarp.Nuru.DevCli 4.0.0-beta.16 -> 4.0.0-beta.18; TUnit 1.87.0 -> 1.87.12; TimeWarp.Amuru and TimeWarp.Amuru.Tools 3.0.0-beta.10 -> 3.0.0-beta.11. The Nuru comment now says the package depends on TimeWarp.Amuru 3.0.0-beta.10 or newer (beta.18's nuspec minimum). `<Version>` in `source/Directory.Build.props` is still 1.0.0-beta.19.
- `.timewarp/line-cap-baseline.json`: `readme.md` recorded at 688 lines. origin/master has no baseline file, and that readme is already 688 lines there. Kanban markdown stays uncounted; the 564-line analysis under `kanban/done/` is not in the baseline.
- `vscode-window-icon`: `ganda repo audit --fix` wrote gitignored `.vscode/settings.json`. Nothing from that file is committed.
- Dev CLI `project.assets.json` resolved TimeWarp.Nuru/4.0.0-beta.18, TimeWarp.Nuru.DevCli/4.0.0-beta.18, TimeWarp.Amuru/3.0.0-beta.11, and TimeWarp.Amuru.Tools/3.0.0-beta.11. `benchmarks/tunit/obj/project.assets.json` resolved TUnit/1.87.12. Generated `benchmarks/results/*` from the startup run were discarded.

### How to validate

Smoke: `dotnet build tools/dev-cli/dev.cs -c Release --nologo`, then `./bin/dev benchmark --runs 1 --workloads startup --hosts tunit --skip-in-process`.
Expect: the dev CLI build exits 0 and its assets pin Nuru and Nuru.DevCli at 4.0.0-beta.18 and Amuru at 3.0.0-beta.11. The TUnit host exits 0, reports cold and warm startup, and the results header lists TUnit 1.87.12. Discard the generated `benchmarks/results/*` files afterward.

- Gate `./bin/dev build`: passed after the Amuru pin (the earlier build, before that pin, also passed).
- Gate `dotnet build tools/dev-cli/dev.cs -c Release --nologo`: passed. No test file covers the dev CLI. This compile is the check for the Nuru pins.
- Gate `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs --nologo`: passed, 16 passed. Covers `RunfileCoverage`, which references TimeWarp.Amuru. The file is a standalone runfile (`#if !JARIBU_MULTI`). The sibling `test-runner.runfile-coverage.*.cs` files are `#:include`s of this runfile, not separate entry points.
- Gate `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.telemetry.cs --nologo`: passed, 7 passed. Covers `JaribuTelemetry`, which references TimeWarp.Amuru. Standalone runfile (`#if !JARIBU_MULTI`).
- TUnit: no Jaribu test covers it. `./bin/dev benchmark --runs 1 --workloads startup --hosts tunit --skip-in-process` passed (cold and warm, exit 0). The results header listed TUnit 1.87.12, and `benchmarks/tunit/obj/project.assets.json` resolved TUnit/1.87.12.
- Gate `ganda repo audit`: the first run failed (`package-pin-currency` on Amuru beta.10, `source-file-line-cap` on readme.md at 688, `vscode-window-icon` warning). After the pins, the baseline, and `ganda repo audit --fix`, the closing `ganda repo audit` passed: 45 passed, 0 failed, 0 warnings.

### Review disposition

- Rounds: 1, effort 1, roster `general` (Claude Opus 5.5 review oracle).
- Final counts: bug 0, suggestion 0, nit 0 (0 open, 0 fixed, 0 wontfix).
- Disposition: `clean`. No wontfix and no escalations.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done
