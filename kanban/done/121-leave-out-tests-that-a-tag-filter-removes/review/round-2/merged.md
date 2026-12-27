# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: a0ff6dc0f83cb5bf8b0cd3ebd7354124a5014f13..2f4f42856aabd01f6ae051842a7877efbafd52a6
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-jaribu/jaribu-telemetry.cs:201

Violation. A class whose tests were all removed by the tag filter exported a class span with outcome `passed` and status Ok, though nothing ran. Fixed: CompleteClass now takes filteredCount and reports Skipped when there are no results and the count is above zero. The telemetry test asserts the skipped outcome and the unset status.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-jaribu/test-runner.summary.cs:228

Violation. RunAllTests blamed the class or method filter when the tag filter had removed every matching test. Fixed: when no node was reported and the filtered count is above zero, it prints the include and exclude tag options and exits 1, before the name-miss branch. Two probe cases in test-runner.tag-filter.cs assert the message and exit code for an include miss and an exclude hit. The Design lines are updated.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-jaribu/SKILL.md:355

Opportunity (documentation drift). Several documents still described Skipped nodes for tag misses. Fixed: the skill (with a why-note), agent.md, glossary.md and test-plan.md now say the methods are omitted. The skill, agent.md and test-plan.md also give the default exit code 8. documentation/telemetry.md lists `jaribu.test.filtered_count` and `jaribu.test.skipped_count`. A search found no remaining text describing the old behaviour.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-jaribu-testing-platform/jaribu-test-framework.cs:273

Opportunity. No test covered the removal count line under `dotnet test`. Fixed: mtp-tag-filter.cs asserts exactly one line, with 4 removed for a partial selection and 5 for an empty selection that exits 8. The assertion exposed that the ordinary text message was hidden, so the adapter now sends SessionMessageOutputDeviceData, which the platform documents as staying visible in the terminal.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs:210

Opportunity. Leftovers from the removed skip messages. Fixed: both assertions now check that "Filtered out by tag" is absent, the fixture method is renamed Sibling_Should_BeOmitted, and the test-filter.cs Design comment says a class tag miss does not omit a rejected case.

## Reviewer summary

Round 2 of the task 121 review covered the fix commit fad07b3, at branch tip 2f4f428. All five round 1 findings are fixed and I found no new ones, so the disposition is clean.

- M1: a class whose tests were all removed by tags now exports a `skipped` class span with unset status, and a test checks both.
- M2: when tags remove every test that matched by name, `RunAllTests` now names the tag options instead of blaming the class or method filter. A true name miss keeps its old message.
- M3: the skill, agent.md, glossary, telemetry doc and test plan now describe omitted tests, exit code 8 and the two span attributes.
- M4: MTP tests now check the exact "Filtered out by tag" line. The new check showed that `dotnet test` was hiding the line, and the adapter now sends it as a session message, which is displayed.
- M5: the dead assertions, the misleading fixture name and the stale comment are gone.

One behaviour to know about: a standalone `RunAllTests` whose exclude tags remove every test now exits 1, even with no include tag or name filter. It exited 0 before. This follows the stated rule that a tag filter that executes no test fails, and `dotnet test` also fails that case, so I raised no finding. No test covers the case without a name filter.

I ran no build, tests or audit. The implementer recorded a passing build and audit, plus passes for the six runfiles covering the fix pass. The full suite was not recorded, so CI has to confirm it. The branch is behind master, but a trial merge was clean.

I added the disposition to the Results in work.md and left it unstaged for the host.
