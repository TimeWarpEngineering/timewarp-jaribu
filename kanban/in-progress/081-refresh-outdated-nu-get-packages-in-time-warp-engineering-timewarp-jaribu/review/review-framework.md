# Review framework

## Budget (by-diff)

- Lines changed: 64
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Scope

**Date:** 2026-11-28
**Host task:** kanban/in-progress/081-refresh-outdated-nu-get-packages-in-time-warp-engineering-timewarp-jaribu/
**Diff scope:** branch `task/081-refresh-outdated-nu-get-packages-in-time-warp` vs `master` (product files: `Directory.Packages.props`, `.timewarp/line-cap-baseline.json`)
**Plan / brief:** bump dev-only pins TimeWarp.Nuru / TimeWarp.Nuru.DevCli 4.0.0-beta.16 -> 4.0.0-beta.18 and TUnit 1.87.0 -> 1.87.12; audit-driven Amuru / Amuru.Tools 3.0.0-beta.10 -> 3.0.0-beta.11 and a readme line-cap baseline.
**Effort:** 1 (general only)
**Reviewer roster:** general (review oracle, Claude Opus 5.5)
**Session IDs:** review oracle session not exposed to the oracle

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Re-verify falsifiable claims by reading the diff and the kitchen `## Results` / `### How to validate` record
- No full build, test run, audit, or hooks; one targeted command may check one suspected bug
- Prior rounds are immutable; new work goes in `round-(N+1)/`
