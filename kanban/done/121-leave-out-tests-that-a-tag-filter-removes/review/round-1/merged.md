# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9bd14d4d10343dd1305a3fa60a2871687b67de05..a0ff6dc0f83cb5bf8b0cd3ebd7354124a5014f13
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-jaribu/jaribu-telemetry.cs:201

Violation. A class whose tests were all removed by the tag filter exports a class span with outcome `passed` and status Ok, though nothing ran. Trigger (produced): any run with JARIBU_FILTER_TAG=macos or windows, as on the macOS and Windows CI legs. A fully filtered class now has an empty results list, so CompleteClass falls through to TestNodeState.Passed. Before this change the same class carried Skipped nodes and its span said `skipped` with status unset. Impact: traces report classes as passed when no test executed. Fix: when no node was reported and the filtered count is above zero, complete the class span as Skipped (status unset), for example by passing filteredCount to CompleteClass. Recurrence: assert the outcome tag and the status in FilteredMethods_Should_OnlyContributeToClassCount (test-runner.telemetry.cs), which today checks only the two counts.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-jaribu/test-runner.summary.cs:228

Violation. RunAllTests names the wrong filter when a class or method filter matches and the tag filter then removes every test. Trigger (produced): a standalone runfile using TestRunOptions.FromArgs with `--filter-class Foo --filter-tag bar`, or `--filter-class Foo --exclude-tag slow`, where Foo exists and all its methods are removed by tag. Filtered methods no longer count in totalSkipped, so the total is 0 and the first branch prints "No tests matched --filter-class 'Foo'." That is false, and the tag-specific message below it is never reached. With an exclude-only filter the exit code also changes from 0 to 1, and only this wrong message explains it. Fix: when the summed FilteredCount is above zero, report that the tag filters removed every matching test, naming the include and exclude tags, and keep exit 1. Leave the class/method message for a true name miss. Update the Design lines that say skipped nodes count for name filters if the rule changes. Recurrence: add probe cases to test-runner.tag-filter.cs that combine --filter-class with a missing include tag and with an exclude tag, and assert the message and the exit code.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: skills/tw-jaribu/SKILL.md:355

Opportunity (documentation drift). Several documents still describe the behaviour this change removed; readme.md and architecture.md were updated but these were not. (1) skills/tw-jaribu/SKILL.md:355 says MTP reports Skipped and does not apply the empty-tag rule; MTP now gets no nodes and exits 8. (2) skills/tw-jaribu/SKILL.md:379 says a tag miss or exclude emits one Skipped node per method. (3) agent.md:67 says the same and that the exclude message names the tag. (4) tests/timewarp-jaribu/test-plan.md:41 says the same, and line 43 says a healthy sibling on a class tag miss stays Skipped. (5) glossary.md:12 (Carrier) says exclude skips the carrier; it now omits it. (6) The attribute table in documentation/telemetry.md does not list the new public class-span attributes `jaribu.test.filtered_count` and `jaribu.test.skipped_count`. Trigger (produced): agents in org repos load the skill and are told to expect Skipped nodes and a passing MTP run. Fix: edit those lines to say omitted, state the exit code 8 behaviour, and add the two attributes to the table. Add the required why-note to the skill edit.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-jaribu-testing-platform/jaribu-test-framework.cs:269

Opportunity. The card asks for one line with the number removed, and no test covers that line under `dotnet test`. Only the runfile probe in test-runner.tag-filter.cs asserts "Filtered out by tag"; a search of the repository finds no MTP assertion. Trigger (produced): a change to the MTP summing across classes, or to the output device call, would drop or miscount the line with every test still green. Fix: in mtp-tag-filter.cs assert the exact line and count for at least one selection that runs some tests and for one that exits 8. If the validation launcher hides the platform output at its default verbosity, use the detailed output that mtp-validation-harness.cs already passes. Recurrence: that assertion.

### M5 — Severity: nit — Status: open

- Axis: general
- Location: tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs:210

Opportunity. Leftovers from the removed skip messages. (1) mtp-node-identity.cs:210 and :226 assert that the output does not contain "No matching tag"; no code prints that text any more, so both assertions can never fail. (2) The fixture method Sibling_Should_Skip in test-runner.runner-guards.cs is now omitted, not skipped. (3) The Design comment at source/timewarp-jaribu/test-filter.cs:27 says a class tag miss does not turn a rejected case into Skipped, but a tag miss no longer produces Skipped at all. Trigger (produced): the current source. Impact: dead checks and a misleading name and comment. Fix: delete the two assertions or replace them with a check that "Filtered out by tag" is absent, rename the fixture method to Sibling_Should_BeOmitted, and reword the comment to say a class tag miss does not omit it.

## Reviewer summary

Round 1 review of task 121 at a0ff6dc. The core change does what the card asks. Discovery and the run apply the same tag checks, and filtered methods produce no nodes, hooks or test spans. `[Skip]` stays Skipped and rejected attributes stay Error. The restated goal matches the task, so I recorded no misread. The 32,768 span queue limit was already in place from commit d50acd1, as the notes say.

Five findings are open and need a fix pass:
- M1 (bug): a class whose tests were all filtered out now exports a class span with outcome `passed` and status Ok. Before this change it was `skipped`.
- M2 (bug): when a class or method filter matches but the tag filter removes everything, `RunAllTests` blames the class or method filter.
- M3 (suggestion): the shipped tw-jaribu skill, agent.md, the test plan, the glossary and the telemetry doc still describe the old behaviour or omit the new span attributes.
- M4 (suggestion): no test checks the "Filtered out by tag" line under `dotnet test`.
- M5 (nit): some assertions, one fixture name and one comment are left over from the removed skip messages.

I ran no build, tests or audit, and all findings come from reading the code. The recorded results cover the 11 changed runfiles, not the full suite. I read the other tests that use tag filters and found none that should break, but CI has to confirm that. The branch is 4 commits behind master. Those commits touch only kanban files, and a trial merge was clean.

I added a Review section to `work.md` and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5
