# Round 1 — general
**Date:** 2026-12-13
**Scope reviewed:** branch `task/087-refresh-outdated-nu-get-packages-and-bump-version` vs merge-base `ca67b0e`. Product diff is commit `df4268c`.

## Summary

The change pins the five packages from the 2026-12-13 table at their `To` versions in `Directory.Packages.props` and sets `<Version>` in `source/Directory.Build.props` to `1.0.0-beta.23` (hyphen suffix). Package references at the named use sites stay versionless under central package management, so the central pins are what the library, the dev CLI, and the TUnit benchmark host restore. The implementer restatement matches the task: the table versions are the acceptance bar, a newer pin at the start of the work would have been taken, and this pull request does not cut the release. Results record a clean build, a DevCli 4.0.0-beta.23 self-install, the runfile-coverage suite (the file that includes the other coverage partials) at 16/16, `dev benchmark list`, a TUnit startup host run that reports TUnit 1.92.1, and `ganda nuget outdated` clean. `ganda repo audit` is left to the host audit step, which is what the task and this review contract assign it. No issues.

## Issues

<!-- none -->
