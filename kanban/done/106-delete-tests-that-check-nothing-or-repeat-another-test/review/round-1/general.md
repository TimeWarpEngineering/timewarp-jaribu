# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: c050dd46123fa8646e91cd25244b2066561bfd5c..aaf0a5b28ce4c3b2b5f5a8fb907f25acd0182c20
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: tests/timewarp-jaribu/single-file-tests/core/test-runner.runner-guards.cs:5

Opportunity. The file's Purpose still says it covers "discovery of open generics", and the fixture is still named OpenGenericDiscoveryFixture. The merged test, Discovery_Should_OmitNonQualifyingMethods, now also covers void and ValueTask methods and their signature warnings. Trigger (produced): this change moved those assertions here from test-runner.edges.cs. Impact: a reader looking for the void or ValueTask discovery test is not pointed to this file; no behavior is affected. Fix: change the Purpose to "discovery of non-qualifying methods (open generic, void, ValueTask)". Recurrence: none proposed. Wontfix rationale: the line is incomplete, not wrong, and does not justify a fix pass; widen it on the next edit to this file.

## Reviewer notes

Reviewed the full test diff c050dd4..aaf0a5b against the task card, the goal restatement, and the original RR-runner-tests-01 and RR-runner-tests-09 findings in task 094.

Tag filtering: the behavior of the six deleted tests is asserted in test-runner.tag-filter.cs (include-any, class include with different letter case, environment list) and test-runner.edges.cs (several tags on one method). TestFilter.IncludeMatches uses one case-insensitive comparison for classes and methods, so the class-level letter-case test covers both. The three method-name tests remain and the file's Purpose is corrected. The repaired multi-class test counts body runs of a class with a different tag, so it fails if the filter is ignored, and it does not depend on whether filtered tests are reported as skipped.

Merged pairs: I compared each deleted test with the kept one. The empty-class discovery check and signature warning moved to reporting-cleanup. The discovery count, the void and ValueTask omissions and the warning checks moved to runner-guards. The null-input uid and failed count, and the FormatTestName argument-list and TerminalSink checks, moved to exit-and-helpers. No distinct assertion was lost, and the RunTests exit-code checks are unchanged. No references to the deleted fixtures remain in tests or source, and the fixture names I checked do not collide.

The color assertions are stricter than before. No check was weakened, and no product code changed. The TestHelpers pair is correctly left to task 108. The recorded results cover all eight changed test files, the build and the audit; I did not rerun them. One nit on a Purpose line, recorded as wontfix.
