# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8222d1813513b54733429f08151b7ab846b836a3..28e24dc2370c4262f731bf8bbca389960baacadd
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-jaribu/test-runner.diagnostics.cs:112

Violation. Two runtime messages name an argument this change removed. Trigger (produced): run a class with no discoverable tests, and the NoTests error node says "No tests executed. Pass allowEmpty: true to allow an empty run." Call RunAllTests with no registered classes, and test-runner.summary.cs:131 prints "An empty run fails unless allowEmpty is true." Impact: a user who follows the first message writes `allowEmpty: true`, which no longer compiles. The docs were updated to TestRunOptions.AllowEmpty, but these messages were not. Fix: name `TestRunOptions.AllowEmpty` in both messages. The NoTests text also appears under dotnet test, so naming `--allow-empty` there as well would help. Keep the prefixes "No tests executed" and "No test classes registered", because mtp-node-identity.cs and test-runner.diagnostic-terminal.cs assert on them. Recurrence: build the option name with nameof(TestRunOptions.AllowEmpty), so a rename updates the text or fails to compile.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-jaribu-testing-platform/jaribu-test-framework.cs:252

Opportunity, validation record gap. The change rewrites how the MTP adapter passes tags, the method filter, the case predicate, strict signatures, allow-empty and tautology options to discovery and execution. The 15 test files recorded in work.md include nothing from single-file-tests/mtp, so for the adapter the record shows only that it compiles. Trigger: a wrong or missing property in that initializer would still pass every recorded test. Impact: `dotnet test` filtering and flags have no recorded behavioral check. I read the mapping and found no error in it. Fix: run tests/timewarp-jaribu/single-file-tests/mtp/mtp-tag-filter.cs and mtp-node-identity.cs with ./bin/dev test, and record the results under How to validate. Recurrence: both files are already in ci-safe-tests.props, so CI covers this later; no new check is needed.

### M3 — Severity: nit — Status: open

- Location: source/timewarp-jaribu/test-runner.class-run.cs:41

Opportunity, stale Design regions. test-runner.class-run.cs:41 still says "Null on the outer run reads the tag environment. Inside a run, null stays off.", but RunTestsAsyncCore now receives a resolved TagSelection and never reads the environment. The Design region in test-runner.summary.cs does not say that RunAllTests resolves the tags once for all classes, which is the main decision of this task. The removed names `allowEmpty` and `strictSignatures` also remain in Design text in test-runner.cs:83,87,90, test-runner.class-run.cs:21,30, test-runner.diagnostics.cs:11,18 and test-runner.summary.cs:16,24. test-runner.cs:108 calls the coverage options an argument. Trigger: a reader or agent uses these regions as the statement of intent. Impact: they point to the wrong file for tag resolution and to settings that no longer exist by those names. Fix: delete the class-run sentence, add one sentence on single resolution to the summary Design region, and use the TestRunOptions property names. Recurrence: none proposed.

## Reviewer notes

I reviewed master...HEAD (28e24dc) against the task and the goal restatement, then followed the options record through each entry point, the MTP adapter, the tests and the docs.

Correct as written:
- `TestFilter.Resolve` is called once per public call: in `DiscoverTestCases`, `RunTestsAsync`, `RunTests` and `RunAllTests`. The class core and the grand total receive the resolved `TagSelection`.
- `RunAllTests` resolves after the coverage relaunch and before any class runs, so the run depth is still that of the caller. The rule that nested runs ignore the environment is unchanged.
- A null list still reads the environment at depth zero, and a non-null list suppresses that read.
- `TestCaseIdentity.EnumerateReportedCases`, which the card names, already took a `TagSelection` and needed no change.
- The adapter maps every setting it passed before, and discovery and execution now share one options object.
- The updated tests keep their assertions. The extended two-class terminal test counts reads of lazy include and exclude lists and expects one each, which would fail under the old per-class resolution.
- The break is intentional and allowed by the card. The version is already 1.0.0-beta.28, ahead of the latest tag, beta.27.
- Commits on master since the branch point add no callers of the old arguments.

Not handled:
- Two runtime messages still name the removed argument (M1).
- The recorded validation has no adapter tests (M2).
- Design regions were not updated with the docs (M3).

Considered and not raised: terminal runs can now take a method or case filter, and one that selects nothing exits 0. The Design region in test-runner.cs says a method-name or predicate filter that selects nothing does not fail, so this matches stated intent. Terminal and coverage settings are ignored by entry points that do not use them; the card asked for one record, and its Design region says where each applies.

The restatement matches the task. I ran no gates and no targeted command.
