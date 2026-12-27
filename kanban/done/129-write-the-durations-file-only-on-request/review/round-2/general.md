# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: e29fbeba323b558573a6e873d45369afb2979c4e..d04f4f73ce011dded5c16f08724e30a0f6b95097
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/endpoints/slow-tests-command.cs:173

Opportunity. The missing-file hint "Run tests, or pass --file." was stale, because a run without JARIBU_DURATIONS_PATH no longer writes a file. Trigger (produced): run one test runfile directly in a checkout with no recorded file, then run `dev slow-tests`. Impact: following the hint returned the same message. Fixed in 7a31272: both branches call MissingDurationsMessage, which names the full dev test suite, JARIBU_DURATIONS_PATH and --file. Recurrence: the single shared message keeps the two branches from drifting.

## Reviewer notes

Reviewed the delta since round 1 (e29fbeb..d04f4f7). The only product change is in tools/dev-cli/endpoints/slow-tests-command.cs.

M1: the absent-directory and empty-directory branches of TryResolveFile now call one MissingDurationsMessage helper. Its three suggestions match the code. CiTestSuite sets JARIBU_DURATIONS_PATH on both legs, JaribuDurations.BeginOuter reads the variable when the outer run starts, and --file is resolved first. The explicit --file missing-path message is unchanged. The Design comment now says that the full dev test suite sets the path, which is accurate.

Leftovers: a search outside kanban found no remaining copy of the old hint and no reference to JARIBU_DURATIONS or OptOutVariable.

Record: work.md covers the fix with a self-install, a build, a smoke run of both branches and the --file case, and an audit. No test covers the message text, which is acceptable for a hint string.

Conclusion: M1 is fixed, there are no new findings, and the restatement matches the task.
