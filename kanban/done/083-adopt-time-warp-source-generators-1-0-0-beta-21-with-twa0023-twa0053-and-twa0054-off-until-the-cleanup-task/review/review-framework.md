# Review framework — task 083

**Date:** 2026-12-07
**Host task:** kanban/in-progress/083-adopt-time-warp-source-generators-1-0-0-beta-21-with-twa0023-twa0053-and-twa0054-off-until-the-cleanup-task/
**Diff scope:** branch `task/083-adopt-time-warp-source-generators-1-0-0-beta-21` vs `master` (commits `c5abc2d`, `deee096`, `f954ddd`)
**Plan / brief:** Pin `TimeWarp.SourceGenerators` at 1.0.0-beta.21 and switch TWA0023, TWA0053, and TWA0054 off until task 084. Do not fix those three rules here.
**Effort:** 2
**Reviewer roster:** general
**Session IDs:** review oracle Grok session 87f515b9-cb6d-4f7f-9bcf-fe7a21999726 (GANDA_SESSION 1197476); implementer session cae58024-d55e-48de-9040-749b85342a5b

## Budget (by-diff)

- Lines changed: 490
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
