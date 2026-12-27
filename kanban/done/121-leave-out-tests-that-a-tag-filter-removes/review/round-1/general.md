# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9bd14d4d10343dd1305a3fa60a2871687b67de05..a0ff6dc0f83cb5bf8b0cd3ebd7354124a5014f13
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-jaribu/jaribu-telemetry.cs:201

Violation. A class whose tests were all removed by the tag filter exports a class span with outcome `passed` and status Ok, though nothing ran. Trigger (produced): any run with JARIBU_FILTER_TAG=macos or windows, as on the macOS and Windows CI legs. A fully filtered class now has an empty results list, so CompleteClass falls through to TestNodeState.Passed. Before this change the same class carried Skipped nodes and its span said `skipped` with status unset. Impact: traces report classes as passed when no test executed. Fix: when no node was reported and the filtered count is above zero, complete the class span as Skipped (status unset), for example by passing filteredCount to CompleteClass. Recurrence: assert the outcome tag and the status in FilteredMethods_Should_OnlyContributeToClassCount (test-runner.telemetry.cs), which today checks only the two counts.

### M2 — Severity: bug — Status: open

- Location: source/timewarp-jaribu/test-runner.summary.cs:228

Violation. RunAllTests names the wrong filter when a class or method filter matches and the tag filter then removes every test. Trigger (produced): a standalone runfile using TestRunOptions.FromArgs with `--filter-class Foo --filter-tag bar`, or `--filter-class Foo --exclude-tag slow`, where Foo exists and all its methods are removed by tag. Filtered methods no longer count in totalSkipped, so the total is 0 and the first branch prints "No tests matched --filter-class 'Foo'." That is false, and the tag-specific message below it is never reached. With an exclude-only filter the exit code also changes from 0 to 1, and only this wrong message explains it. Fix: when the summed FilteredCount is above zero, report that the tag filters removed every matching test, naming the include and exclude tags, and keep exit 1. Leave the class/method message for a true name miss. Update the Design lines that say skipped nodes count for name filters if the rule changes. Recurrence: add probe cases to test-runner.tag-filter.cs that combine --filter-class with a missing include tag and with an exclude tag, and assert the message and the exit code.

### M3 — Severity: suggestion — Status: open

- Location: skills/tw-jaribu/SKILL.md:355

Opportunity (documentation drift). Several documents still describe the behaviour this change removed; readme.md and architecture.md were updated but these were not. (1) skills/tw-jaribu/SKILL.md:355 says MTP reports Skipped and does not apply the empty-tag rule; MTP now gets no nodes and exits 8. (2) skills/tw-jaribu/SKILL.md:379 says a tag miss or exclude emits one Skipped node per method. (3) agent.md:67 says the same and that the exclude message names the tag. (4) tests/timewarp-jaribu/test-plan.md:41 says the same, and line 43 says a healthy sibling on a class tag miss stays Skipped. (5) glossary.md:12 (Carrier) says exclude skips the carrier; it now omits it. (6) The attribute table in documentation/telemetry.md does not list the new public class-span attributes `jaribu.test.filtered_count` and `jaribu.test.skipped_count`. Trigger (produced): agents in org repos load the skill and are told to expect Skipped nodes and a passing MTP run. Fix: edit those lines to say omitted, state the exit code 8 behaviour, and add the two attributes to the table. Add the required why-note to the skill edit.

### M4 — Severity: suggestion — Status: open

- Location: source/timewarp-jaribu-testing-platform/jaribu-test-framework.cs:269

Opportunity. The card asks for one line with the number removed, and no test covers that line under `dotnet test`. Only the runfile probe in test-runner.tag-filter.cs asserts "Filtered out by tag"; a search of the repository finds no MTP assertion. Trigger (produced): a change to the MTP summing across classes, or to the output device call, would drop or miscount the line with every test still green. Fix: in mtp-tag-filter.cs assert the exact line and count for at least one selection that runs some tests and for one that exits 8. If the validation launcher hides the platform output at its default verbosity, use the detailed output that mtp-validation-harness.cs already passes. Recurrence: that assertion.

### M5 — Severity: nit — Status: open

- Location: tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs:210

Opportunity. Leftovers from the removed skip messages. (1) mtp-node-identity.cs:210 and :226 assert that the output does not contain "No matching tag"; no code prints that text any more, so both assertions can never fail. (2) The fixture method Sibling_Should_Skip in test-runner.runner-guards.cs is now omitted, not skipped. (3) The Design comment at source/timewarp-jaribu/test-filter.cs:27 says a class tag miss does not turn a rejected case into Skipped, but a tag miss no longer produces Skipped at all. Trigger (produced): the current source. Impact: dead checks and a misleading name and comment. Fix: delete the two assertions or replace them with a check that "Filtered out by tag" is absent, rename the fixture method to Sibling_Should_BeOmitted, and reword the comment to say a class tag miss does not omit it.

## Reviewer notes

I reviewed the full diff against master, the task card, the goal restatement and the recorded results. I also read the code the change reaches: the class run, the method run, the shared filter, the terminal summary, the MTP adapter, telemetry, the CI test legs and the tests that use tag filters.

Correctness of the core change: discovery and the run use the same TagsMatch check in the same order, after name and method predicates and before row expansion. Rejected class and method attributes still surface as Error on a tag miss. A class tag miss runs no hooks, no signature diagnostics and no empty-class node. The empty-tag failure under `dotnet test` follows from publishing no nodes, and the MTP tests assert exit code 8. The queue limit was already raised by an earlier commit.

Problems found: two side effects of the now-empty results list. The class span of a fully filtered class reports passed (M1), and the standalone summary blames the wrong filter (M2). Documentation outside readme.md and architecture.md was not updated (M3), the MTP count line has no test (M4), and a few leftovers remain (M5).

The changed test expectations follow the decision stated on the card, so I do not treat them as weakened checks. The removal count is taken before row and case selection, so an IDE run of one test with a tag variable set can report a larger number than the user selected; the notes and readme state this, so I raised no finding. Listing tests under MTP does not print the removal line; the card does not clearly ask for it there. The recorded validation covers the 11 changed runfiles, a build and an audit, but not the full suite, which is left to CI. I ran no gates and no targeted test command.
