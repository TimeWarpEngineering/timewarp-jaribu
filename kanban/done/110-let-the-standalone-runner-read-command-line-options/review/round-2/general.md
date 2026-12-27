# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 064472e54ac2e30b732103202c26a02fde5e3aeb..49e543aa4a3a14935a9dc62e955f394730ba81bf
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-jaribu/test-runner.summary.cs:215

Violation, resolved. A standalone run whose class or method filter selected nothing exited 0. RunAllTestsCore now checks, after the class loop and when not cancelled, whether a name filter is set and passed + failed + skipped is 0. If so it prints 'No tests matched' with the filter and returns 1. AllowEmpty does not waive it, and the Design region says so. The per-class result is unchanged. Arguments_Should_FailWhenNameFiltersSelectNothing asserts exit 1 and the message for a class miss and for a method miss with --allow-empty. Arguments_Should_RunMatchingClass covers a matching class through RunAllTests.

### M2 — Severity: suggestion — Status: fixed

- Location: skills/tw-jaribu/SKILL.md:337

Opportunity, documentation drift, resolved. The skill's standalone section now shows RunAllTests(TestRunOptions.FromArgs(args)), says unknown options throw and that program-specific options must be removed first, states the name-filter exit rule, and carries a why-note. The Runner section of documentation/architecture.md has the matching line.

### M3 — Severity: nit — Status: wontfix

- Location: readme.md:415

Opportunity, documentation drift. The readme does not state the exit rule added for M1. Its --filter-class and --filter-method rows say only that non-matches are omitted, while the --filter-tag row states the equivalent tag rule. skills/tw-jaribu/SKILL.md:93 also says AllowEmpty opts out of the no-registered-classes failure 'unless a tag filter is resolved', but a class or method filter now fails that run too. Trigger (produced): a reader who uses only the readme table or that skill line. Impact: exit 1 is unexpected, though the run prints the unmatched filter. Fix: add 'A standalone run that selects no test exits 1 even with AllowEmpty' to the two readme rows, and add class and method filters to the skill line. Recurrence: none proposed; this is a prose fix. Wontfix rationale: the skill's standalone section and the architecture guide state the rule and the failure explains itself, so it does not justify another fix pass. Correct the lines on the next edit of those files.

## Reviewer notes

Reviewed the fix delta f0abb89..49e543a: test-runner.summary.cs, the tag-filter tests, the skill and architecture guide. Also read the code it reaches: the class run, TestFilter, the options parser, the existing silent-no-op tests and the readme.

Exit rule: the new check runs after the grand total and before the tag check, only when a class or method filter is set and no node was produced. Skipped nodes count as matches, so a name match that a tag filter skips still falls through to the existing tag rule. Error nodes from strict signatures or rejected attributes count as failures and still fail the run. Cancellation is excluded here and already returns 1 in the caller. A run with no registered classes and AllowEmpty also fails when a name filter is set, which matches the Design region. RunTests<T> and RunTestsAsync are unchanged, so the per-class tests in test-runner.silent-no-ops.cs still describe the behavior.

Tests: the probe helper now takes an expected exit code, and every existing call passes 0, so no assertion was weakened. The new tests assert the exit code and the message for both misses, plus a matching class.

Docs: the skill and architecture guide are correct. The readme and one older skill line omit the new rule (M3, nit, wontfix).

Record: Results and How to validate cover the build, the three relevant test files and the audit for fix pass 2. The restatement matches the task. No dependency edges changed and no check was silenced. Conclusion: M1 and M2 are fixed, and no finding is open.
