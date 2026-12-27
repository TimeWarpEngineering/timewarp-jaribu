# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 69c738594acd6ed604a86581d30e17ffd49b10e4..99cff76a6223cf26a7b1782044a3f8023d6b0245
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-jaribu/test-runner.diagnostics.cs:112

Violation. Two runtime messages named the removed allowEmpty argument. Fixed in 7412677: the NoTests message and the no-registered-classes message in test-runner.summary.cs name TestRunOptions.AllowEmpty through nameof. The merge of master did not touch either message, and test-runner.diagnostic-terminal.cs still asserts the no-registered-classes text.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-jaribu-testing-platform/jaribu-test-framework.cs:252

Opportunity, validation record gap for the MTP adapter. Fixed: work.md, under Round 1 fixes, records passing runs of mtp-tag-filter.cs and mtp-node-identity.cs with the command and the expected behavior. The merge of master did not change the adapter.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-jaribu/test-runner.class-run.cs:41

Opportunity, stale Design regions. Fixed in 7412677: the listed regions use the TestRunOptions property names, and test-runner.summary.cs says RunAllTests resolves tags once for all classes and the grand total. The merge of master did not change these regions.

### M4 — Severity: nit — Status: wontfix

- Axis: general
- Location: tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.cs:13

Opportunity. Three Design comments still use the old setting wording: test-runner.silent-no-ops.cs:13 (strictSignatures, allowEmpty), test-runner.reporting-cleanup.cs:16 (allowEmpty), and source/timewarp-jaribu/runfile-coverage-options.cs:8, which calls the coverage options an argument. Trigger (produced): a reader takes the setting name from the comment. Impact: wording only; the rules stated are still correct. Fix: use the TestRunOptions property names. Recurrence: none proposed. Wontfix rationale: no user sees this text and it does not justify another fix pass. The conflict resolution edited test-runner.silent-no-ops.cs but only converted call forms, so the decision stands; correct the comments when those files next get a content change.

## Reviewer summary

Round 3 review of task 109 at 99cff76, covering the changes since round 2 (8c97701). No finding is open and I found nothing new.

The only product change is cf21694, which merges origin/master (69c7385, task 111) to clear the conflict CI reported in four test files. The resolution keeps task 111's shared `RunnerCollectingSink`, isolated registry helper and `RegisterTests(Type)`. Compared with master, the four conflicted files differ only in call form: each old named argument became the matching `TestRunOptions` property, and no assertion changed. A search found no remaining caller using the removed arguments, no conflict markers and no leftover per-file sinks. The test that tags are read once is still in place after the merge.

M1, M2 and M3 stay fixed. M4 (old setting names in three Design comments) stays wontfix, so the disposition is accepted-exceptions. I updated the review section of `work.md` and `review/disposition.md`; both are unstaged for the host.

I ran no build, tests or audit. `work.md` records a passing build, audit and focused run of the conflicted files after the merge.

CI on PR 103 is not green yet: the Ubuntu, Windows and macOS test jobs were still running on cf21694 when I checked (https://github.com/TimeWarpEngineering/timewarp-jaribu/pull/103). 99cff76 adds only a `work.md` change on top of that commit. The branch is two kanban-only commits behind origin/master, and a trial merge was clean. Ganda and Nuru still need to migrate when they update the package, as the card says.
