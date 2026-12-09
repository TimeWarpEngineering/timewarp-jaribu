# Review framework

## Budget (by-diff)

- Lines changed: 11910
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Scope — task 084

**Date:** 2026-12-09
**Host task:** kanban/in-progress/084-remove-the-twa0023-twa0053-twa0054-opt-out-and-fix-the-repo-under-time-warp-source-generators-1-0-0-beta-21/
**Diff scope:** branch `task/084-remove-the-twa0023-twa0053-twa0054-opt-out-and-fix` vs `master` (merge base), commit 7ff6e98 plus kanban commits
**Plan / brief:** turn TWA0023, TWA0053, and TWA0054 back on by removing the `.editorconfig` opt-out and the baseline entries, then clear the findings. Shipped public names keep their names through the reasoned `[TypeStemIdentifier]` opt-out. XML docs are not required (CS1591 choice).
**Effort:** 3
**Reviewer roster:** general (one reviewer, run by the review oracle)
**Session IDs:** review oracle claude 921950f7-4f2d-4311-857d-546f10beb526

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
