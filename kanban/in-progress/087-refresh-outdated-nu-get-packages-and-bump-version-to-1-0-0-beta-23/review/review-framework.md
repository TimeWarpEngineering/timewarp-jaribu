# Review framework — task 087

**Date:** 2026-12-13
**Host task:** kanban/in-progress/087-refresh-outdated-nu-get-packages-and-bump-version-to-1-0-0-beta-23/
**Diff scope:** branch `task/087-refresh-outdated-nu-get-packages-and-bump-version` vs merge-base `ca67b0e` (commits `829bad4`, `df4268c`, `328f05e`). Product change is `df4268c` (`Directory.Packages.props`, `source/Directory.Build.props`, `task.md`).
**Plan / brief:** task.md description and `## Goal (implementer restatement)`. Pin TimeWarp.Amuru and TimeWarp.Amuru.Tools at 3.0.0-beta.15, TimeWarp.Nuru and TimeWarp.Nuru.DevCli at 4.0.0-beta.23, and TUnit at 1.92.1. Set `<Version>` to 1.0.0-beta.23. Do not cut the release.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** implementer session 63d468ca-fc7c-477f-85c3-6d47f7875f85; review oracle grok (xAI, model grok-4.7), print mode, no separate vendor session id

## Budget (by-diff)

- Lines changed: 128
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/` and the kitchen notes this framework names (`task.md` Results, Session, Learnings)
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
