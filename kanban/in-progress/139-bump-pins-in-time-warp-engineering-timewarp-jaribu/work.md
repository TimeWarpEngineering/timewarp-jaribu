## Goal (implementer restatement)

Bump pins in TimeWarpEngineering/timewarp-jaribu.
- TimeWarp.Amuru 3.0.0-beta.19 -> 3.0.0-beta.20 (library: source/timewarp-jaribu/timewarp-jaribu.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Amuru.Tools 3.0.0-beta.19 -> 3.0.0-beta.20 (library: source/timewarp-jaribu/timewarp-jaribu.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
Move each pin to the released version.
Version: set <Version> in source/Directory.Build.props from 1.0.0-beta.28 to 1.0.0-beta.29 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- Implemented task 139 for wave 20261227T201055Z-924303.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T22:55:23Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 51056c6b-245a-45d8-82ef-140c30ccb788, max-turns 80, artifacts verdict.json — 2026-12-27T22:56:47Z

## Results

Jaribu 1.0.0-beta.29 now references TimeWarp.Amuru and TimeWarp.Amuru.Tools 3.0.0-beta.20 so consumers receive both updates in the next release wave.

### How to validate

- Smoke — `./bin/dev build` passed.
- Expect — Confirmed that `source/timewarp-jaribu/obj/project.assets.json` shows Jaribu 1.0.0-beta.29 and both Amuru packages at 3.0.0-beta.20.
- No targeted tests applied because only package metadata changed. CI runs the full suite.
- `ganda repo audit --fix` passed with 50 checks passed, zero failures and one advisory. The existing `.editorconfig` patterns for `_Imports.cs` and `*.g.cs` matched no files.

### Review disposition

- Round 1, effort 1, roster `general`, reviewed commit a83b876b78f659b4b4733165daed33ba3186324a.
- Findings: 0 bug, 0 suggestion, 0 nit. Disposition: `clean`.
- Files: `review/review-framework.md` and `review/round-1/`.

## Review

- Round 1: Done
