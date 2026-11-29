# Round 1 — general
**Date:** 2026-11-29
**Scope reviewed:** branch vs master (e6a2f4d plus kitchen)

## Summary

The change moves TimeWarp.Amuru and TimeWarp.Amuru.Tools 3.0.0-beta.11 -> 3.0.0-beta.12,
TimeWarp.Terminal 2.0.0-beta.2 -> 2.0.0-beta.3, and TimeWarp.Build.Tasks 2.0.1-beta.1 -> 2.0.1-beta.2
in `Directory.Packages.props`, and sets `<Version>` in `source/Directory.Build.props` to
1.0.0-beta.20 (hyphen suffix). That is every item the task listed, and nothing else in the
product tree changed. `git grep` finds no other hardcoded pin of these packages (no `#:package`
runfile pins) that would drift. The Nuru comment still holds (beta.12 satisfies "beta.10 or newer").
The recorded `## Results` covers the build, the runfiles that exercise the Amuru and Terminal call
sites (telemetry, runfile-coverage, terminal-sink), and a closing `ganda repo audit` with
`package-pin-currency` passing. Risk is low.

The `## Goal (implementer restatement)` matches the task; no misread.

## Issues

None.
