# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 24660f01e6d986dd29dc2279f322d6474b529c07..0e24930aa2bb665c64bafeecf946cd292ef8a1d9
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tests/timewarp-jaribu/single-file-tests/mtp/mtp-review-cleanups.cs:4

Opportunity. The new #:include of release-gate.cs is the second one in the CI runner's compile set; core/release-gate.decisions.cs:3 already includes the same file, and ci-safe-tests.props compiles both. Trigger (produced): every compile of multi-file-runners/ci-runner/run-ci-tests.cs. Checked with one targeted command, `dotnet build tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs`, run because the recorded results cover only the three standalone files and not the combined runner. It succeeds but prints `CSC : warning CS2002: Source file '.../tools/dev-cli/endpoints/release-gate.cs' specified multiple times`. At the merge base only release-gate.decisions.cs had the include, so the duplicate is new. Impact: the CI runner compiles with a new warning in a repo that sets TreatWarningsAsErrors; the compiler leaves this one as a warning today. Fix: keep the include, which the card requires for the standalone compile, and remove the duplicate Compile item in the ci-runner only, for example a small target in ci-runner/Directory.Build.targets that runs RemoveDuplicates over @(Compile) before CoreCompile. Do not add CS2002 to NoWarn. Then recompile run-ci-tests.cs, confirm no CS2002, and record that result in work.md under How to validate, since the combined runner is not covered there now. Recurrence: the same target covers any later file that two tests include.

## Reviewer notes

Reviewed the full product diff against the task, the goal restatement and the recorded results, plus the code it reaches: the Directory.Build.props chain, ci-safe-tests.props, the ci-runner and mtp-runner setup, release-gate.cs and its users, and the CI SDK version. The new props file imports its parent, so the existing NoWarn, usings and references still apply. The multi-file runners do not import it, so mtp-runner keeps its MTP entry point and ci-runner keeps its own opt-outs. The deleted runner and its friend-assembly grant have no remaining references outside kanban. The workflow uses SDK 11.0.x, and the combined runner compiles on 11.0.101 without the experimental property. The recorded before and after results cover the three standalone files but not the combined runner, so I compiled that one runfile. It builds, with a new CS2002 duplicate-source warning caused by the added include (M1). No correctness bug found. One suggestion is open.
