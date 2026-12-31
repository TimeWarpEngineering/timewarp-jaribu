## Goal (implementer restatement)

Bump pins in TimeWarpEngineering/timewarp-jaribu.
An upstream repo released these packages in this wave, and the central pin is behind that version:
- TimeWarp.Amuru 3.0.0-beta.23 -> 3.0.0-beta.24 (library: source/timewarp-jaribu/timewarp-jaribu.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Amuru.Tools 3.0.0-beta.23 -> 3.0.0-beta.24 (library: source/timewarp-jaribu/timewarp-jaribu.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
Move each pin to the released version.

Version: set <Version> in source/Directory.Build.props from 1.0.0-beta.32 to 1.0.0-beta.33 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- Implementation under ganda task work 144 on 2026-12-31.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-31T14:56:22Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session e177fba5-849e-4a6d-afc9-cbb339c60a0c, max-turns 80, artifacts verdict.json — 2026-12-31T14:57:26Z

## Results

Updated the central TimeWarp.Amuru and TimeWarp.Amuru.Tools pins to 3.0.0-beta.24 so Jaribu consumes both packages from the same release wave. Set Jaribu’s package version to 1.0.0-beta.33 for the wave’s post-merge release.

### How to validate

- Smoke — Run `./bin/dev build` and inspect both central package versions and the source package version.
- Expect — The build succeeds, both Amuru pins are 3.0.0-beta.24, and Jaribu is 1.0.0-beta.33. Python XML assertions confirmed all three values. The build passed both before and after the audit updated TimeWarp.Nuru and TimeWarp.Nuru.DevCli to 4.0.0-beta.36.
- Targeted tests did not apply because only package metadata changed. CI runs the full suite.
- `ganda repo audit --fix` passed with 50 checks passed, zero failures and four warnings (build-settings, gitignore-scope, workflow-settings and written-paths).

### Review disposition

- Round 1, effort 1, roster `general`, reviewed at d84c7379682ad259168e2ae4d30b894d13132c73.
- Findings: 0 bug, 0 suggestion, 0 nit. Disposition: `clean`.
- Records: `review/review-framework.md` and `review/round-1/` (written by the host).

## Review

- Round 1: Done
