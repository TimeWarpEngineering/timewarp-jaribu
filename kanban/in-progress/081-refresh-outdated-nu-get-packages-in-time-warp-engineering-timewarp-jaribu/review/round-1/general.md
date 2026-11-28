# Round 1 — general
**Date:** 2026-11-28
**Scope reviewed:** branch vs `master`: `Directory.Packages.props`, `.timewarp/line-cap-baseline.json`, and the task `## Results` record.

## Summary

The change bumps the three dev-only pins the task names (TimeWarp.Nuru and TimeWarp.Nuru.DevCli to 4.0.0-beta.18, TUnit to 1.87.12) to the exact target versions. It also bumps TimeWarp.Amuru and TimeWarp.Amuru.Tools to 3.0.0-beta.11 and adds a line-cap baseline for `readme.md`. Both extras were needed for `ganda repo audit` to pass (`package-pin-currency`, `source-file-line-cap`). Audit fixes are policy, and the restatement records them. `<Version>` in `source/Directory.Build.props` is unchanged. Risk is low.

Checks made by reading files (no gates run):
- `git show master:readme.md | wc -l` = 688, which matches the baseline value. The file was already that long on master, so the baseline is not hiding growth from this change.
- The TimeWarp.Nuru 4.0.0-beta.18 nuspec in the local NuGet cache declares `TimeWarp.Amuru` `3.0.0-beta.10`. That confirms the new comment ("depends on TimeWarp.Amuru 3.0.0-beta.10 or newer"), and the beta.11 pin satisfies it.
- The Amuru pins feed `source/timewarp-jaribu/timewarp-jaribu.csproj`, so the shipped library's dependency moves. The package is not released by this wave, and the recorded Results ran the two Amuru-touching runfile suites (runfile-coverage 16 passed, telemetry 7 passed) plus `./bin/dev build` and a clean closing audit (45/0/0).
- The recorded validation covers each bump: a dev CLI compile for Nuru, a TUnit startup benchmark resolving 1.87.12, and a build plus the targeted runfiles for Amuru.

## Issues

None.
