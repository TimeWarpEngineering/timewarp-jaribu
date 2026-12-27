# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8222d1813513b54733429f08151b7ab846b836a3..28e24dc2370c4262f731bf8bbca389960baacadd
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-jaribu/test-runner.diagnostics.cs:112

Violation. Two runtime messages name an argument this change removed. Trigger (produced): run a class with no discoverable tests, and the NoTests error node says "No tests executed. Pass allowEmpty: true to allow an empty run." Call RunAllTests with no registered classes, and test-runner.summary.cs:131 prints "An empty run fails unless allowEmpty is true." Impact: a user who follows the first message writes `allowEmpty: true`, which no longer compiles. The docs were updated to TestRunOptions.AllowEmpty, but these messages were not. Fix: name `TestRunOptions.AllowEmpty` in both messages. The NoTests text also appears under dotnet test, so naming `--allow-empty` there as well would help. Keep the prefixes "No tests executed" and "No test classes registered", because mtp-node-identity.cs and test-runner.diagnostic-terminal.cs assert on them. Recurrence: build the option name with nameof(TestRunOptions.AllowEmpty), so a rename updates the text or fails to compile.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-jaribu-testing-platform/jaribu-test-framework.cs:252

Opportunity, validation record gap. The change rewrites how the MTP adapter passes tags, the method filter, the case predicate, strict signatures, allow-empty and tautology options to discovery and execution. The 15 test files recorded in work.md include nothing from single-file-tests/mtp, so for the adapter the record shows only that it compiles. Trigger: a wrong or missing property in that initializer would still pass every recorded test. Impact: `dotnet test` filtering and flags have no recorded behavioral check. I read the mapping and found no error in it. Fix: run tests/timewarp-jaribu/single-file-tests/mtp/mtp-tag-filter.cs and mtp-node-identity.cs with ./bin/dev test, and record the results under How to validate. Recurrence: both files are already in ci-safe-tests.props, so CI covers this later; no new check is needed.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-jaribu/test-runner.class-run.cs:41

Opportunity, stale Design regions. test-runner.class-run.cs:41 still says "Null on the outer run reads the tag environment. Inside a run, null stays off.", but RunTestsAsyncCore now receives a resolved TagSelection and never reads the environment. The Design region in test-runner.summary.cs does not say that RunAllTests resolves the tags once for all classes, which is the main decision of this task. The removed names `allowEmpty` and `strictSignatures` also remain in Design text in test-runner.cs:83,87,90, test-runner.class-run.cs:21,30, test-runner.diagnostics.cs:11,18 and test-runner.summary.cs:16,24. test-runner.cs:108 calls the coverage options an argument. Trigger: a reader or agent uses these regions as the statement of intent. Impact: they point to the wrong file for tag resolution and to settings that no longer exist by those names. Fix: delete the class-run sentence, add one sentence on single resolution to the summary Design region, and use the TestRunOptions property names. Recurrence: none proposed.

## Reviewer summary

Round 1 review of task 109 at 28e24dc. The refactor is sound. `TestRunOptions` replaces the positional settings on `DiscoverTestCases`, `RunTestsAsync`, `RunTests` and `RunAllTests`. Tags are resolved once at each public entry point, and `RunAllTests` uses that one selection for every class and for the grand-total check. I found no old-style callers left in this repo, and none in the commits master has gained since the branch point.

Three findings are open:
- M1 (bug): two runtime messages still tell the user to pass `allowEmpty`, an argument this change removes.
- M2 (suggestion): the `dotnet test` adapter was changed, but the recorded validation includes none of the adapter's test files.
- M3 (nit): several Design regions still use the removed argument names, and one describes tag resolution in a file that no longer does it.

The goal restatement matches the task, so there is no misread. Ganda and Nuru still have to migrate when they update the package, as the card says.

I ran no build, tests or audit, and no targeted command. These findings come from reading the code and the recorded results. I added a short review note to `work.md` under Results. The disposition waits for the fix pass.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
