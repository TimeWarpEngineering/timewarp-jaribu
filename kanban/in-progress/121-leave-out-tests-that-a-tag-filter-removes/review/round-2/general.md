# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: a0ff6dc0f83cb5bf8b0cd3ebd7354124a5014f13..2f4f42856aabd01f6ae051842a7877efbafd52a6
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-jaribu/jaribu-telemetry.cs:201

Violation. A class whose tests were all removed by the tag filter exported a class span with outcome `passed` and status Ok, though nothing ran. Fixed: CompleteClass now takes filteredCount and reports Skipped when there are no results and the count is above zero. The telemetry test asserts the skipped outcome and the unset status.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-jaribu/test-runner.summary.cs:228

Violation. RunAllTests blamed the class or method filter when the tag filter had removed every matching test. Fixed: when no node was reported and the filtered count is above zero, it prints the include and exclude tag options and exits 1, before the name-miss branch. Two probe cases in test-runner.tag-filter.cs assert the message and exit code for an include miss and an exclude hit. The Design lines are updated.

### M3 — Severity: suggestion — Status: fixed

- Location: skills/tw-jaribu/SKILL.md:355

Opportunity (documentation drift). Several documents still described Skipped nodes for tag misses. Fixed: the skill (with a why-note), agent.md, glossary.md and test-plan.md now say the methods are omitted. The skill, agent.md and test-plan.md also give the default exit code 8. documentation/telemetry.md lists `jaribu.test.filtered_count` and `jaribu.test.skipped_count`. A search found no remaining text describing the old behaviour.

### M4 — Severity: suggestion — Status: fixed

- Location: source/timewarp-jaribu-testing-platform/jaribu-test-framework.cs:273

Opportunity. No test covered the removal count line under `dotnet test`. Fixed: mtp-tag-filter.cs asserts exactly one line, with 4 removed for a partial selection and 5 for an empty selection that exits 8. The assertion exposed that the ordinary text message was hidden, so the adapter now sends SessionMessageOutputDeviceData, which the platform documents as staying visible in the terminal.

### M5 — Severity: nit — Status: fixed

- Location: tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs:210

Opportunity. Leftovers from the removed skip messages. Fixed: both assertions now check that "Filtered out by tag" is absent, the fixture method is renamed Sibling_Should_BeOmitted, and the test-filter.cs Design comment says a class tag miss does not omit a rejected case.

## Reviewer notes

I reviewed the fix commit fad07b3 against round 1 findings M1 to M5, the task card, the goal restatement and the fix pass 2 record in work.md. The two later file changes on the branch are kanban only. The restatement still matches the task, so there is no misread to record.

Telemetry: the filtered count is now declared outside the try block and set once in CompleteClass, so it is also written when a class run ends early. A failed or passed result still takes priority over the skipped outcome, and an allowed empty class with nothing filtered still reports passed.

Standalone summary: the new branch runs only when no node was reported, something was filtered, and the run was not cancelled. True name misses and runs with no registered classes still reach their old messages. The existing silent-no-ops test for a tag that executes nothing still expects exit 1, which the new branch returns.

One side effect: an exclude-only run with no name filter that removes every test now exits 1 instead of 0. The Design region already says a tag filter that executes no test exits 1, architecture.md says the same under `--filter-tag`, and `dotnet test` exits 8 for an empty selection. I raised no finding. No test covers the case without a name filter.

MTP output: the platform documentation says session messages stay visible, and that under `dotnet test` they need pipe protocol 1.3.0 or later. The local SDK is 11.0.101 and CI installs 11.0.x, so I expect CI to show the line, but only the CI run confirms it.

The recorded validation covers all six runfiles that exercise the fix, plus a build and an audit. It does not include the full suite. I ran no gates and no targeted test command. A trial merge with master was clean.
