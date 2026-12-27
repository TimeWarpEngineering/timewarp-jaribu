## Goal (implementer restatement)

Bump pins in TimeWarpEngineering/timewarp-jaribu.
- TimeWarp.Amuru 3.0.0-beta.19 -> 3.0.0-beta.20 (library: source/timewarp-jaribu/timewarp-jaribu.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Amuru.Tools 3.0.0-beta.19 -> 3.0.0-beta.20 (library: source/timewarp-jaribu/timewarp-jaribu.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
Move each pin to the released version.
Version: set <Version> in source/Directory.Build.props from 1.0.0-beta.28 to 1.0.0-beta.29 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- Implemented task 139 for wave 20261227T201055Z-924303.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T22:55:23Z

## Results

Jaribu 1.0.0-beta.29 now references TimeWarp.Amuru and TimeWarp.Amuru.Tools 3.0.0-beta.20 so consumers receive both updates in the next release wave.

### How to validate

- Smoke — `./bin/dev build` passed.
- Expect — Confirmed that `source/timewarp-jaribu/obj/project.assets.json` shows Jaribu 1.0.0-beta.29 and both Amuru packages at 3.0.0-beta.20.
- No targeted tests applied because only package metadata changed. CI runs the full suite.
- `ganda repo audit --fix` passed with 50 checks passed, zero failures and one advisory. The existing `.editorconfig` patterns for `_Imports.cs` and `*.g.cs` matched no files.
