# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 24660f01e6d986dd29dc2279f322d6474b529c07..0e24930aa2bb665c64bafeecf946cd292ef8a1d9
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-jaribu/single-file-tests/mtp/mtp-review-cleanups.cs:4

Opportunity. The new #:include of release-gate.cs is the second one in the CI runner's compile set; core/release-gate.decisions.cs:3 already includes the same file, and ci-safe-tests.props compiles both. Trigger (produced): every compile of multi-file-runners/ci-runner/run-ci-tests.cs. Checked with one targeted command, `dotnet build tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs`, run because the recorded results cover only the three standalone files and not the combined runner. It succeeds but prints `CSC : warning CS2002: Source file '.../tools/dev-cli/endpoints/release-gate.cs' specified multiple times`. At the merge base only release-gate.decisions.cs had the include, so the duplicate is new. Impact: the CI runner compiles with a new warning in a repo that sets TreatWarningsAsErrors; the compiler leaves this one as a warning today. Fix: keep the include, which the card requires for the standalone compile, and remove the duplicate Compile item in the ci-runner only, for example a small target in ci-runner/Directory.Build.targets that runs RemoveDuplicates over @(Compile) before CoreCompile. Do not add CS2002 to NoWarn. Then recompile run-ci-tests.cs, confirm no CS2002, and record that result in work.md under How to validate, since the combined runner is not covered there now. Recurrence: the same target covers any later file that two tests include.

## Reviewer summary

Round 1 review of task 103 at 0e24930. The diff does what the card asks. The four MTP opt-out properties now sit once in single-file-tests/Directory.Build.props, and the copy in test-runner.tautology.cs is gone. mtp-review-cleanups.cs includes ReleaseGate. run-tests.cs, its InternalsVisibleTo grant and its mentions are removed, with no leftovers outside kanban. agent.md points at dev test. The experimental property is gone from ci-test-suite.cs and correctly left in benchmark-measure.cs. The goal restatement matches the task, so there is no misread.

One finding is open. M1 (suggestion): the combined CI runner now gets release-gate.cs from two compiled files, so its compile prints a new CS2002 warning.

I did not run the build, the test suite, the audit or the hooks. I ran one targeted command, `dotnet build tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs`, because the recorded results do not cover the combined runner, which this change touches in two ways (second include, dropped property). It compiled on SDK 11.0.101 without the experimental property, with that one warning. I also evaluated a few MSBuild properties of that runfile without building it. The combined suite has not been run on this change in the record, so CI is the first run of it.

I added a Review section to work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1
