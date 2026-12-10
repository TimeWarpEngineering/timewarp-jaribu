# Review framework

## Budget (by-diff)

- Lines changed: 698
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Scope

**Date:** 2026-12-10
**Host task:** kanban/in-progress/063-conform-dev-benchmark-to-the-shared-contract/
**Diff scope:** branch `task/063-conform-dev-benchmark-to-the-shared-contract` (HEAD 1891d75) vs merge-base with `master` (ec7309b): commits 3cac37a (benchmark conformance) and 2e88220 (perf-sweep runner edit), plus kanban moves.
**Plan / brief:** task.md `## Goal (implementer restatement)`; shared contract from nuru 578 (TimeWarp.Nuru.DevCli 4.0.0-beta.22).
**Effort:** 2 (by-diff budget), roster axes: general
**Reviewer roster:** general
**Session IDs:** review oracle (claude, model claude-opus-5-5), ganda task work review node, 2026-12-10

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
