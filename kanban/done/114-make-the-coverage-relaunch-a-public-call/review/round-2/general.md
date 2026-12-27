# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 18d3f822aa8f64b07570b75fa42cd522221f711f..d73c7aa641a229faa26c94c9bc2247036a70ccb6
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: readme.md:266

Opportunity (documentation drift). The README told readers to run the compiled Release DLL or apphost to measure Release, but a built file-based runner still relaunches its .cs source as Debug. Fixed in 9b3f381: the README and the work.md Results now state that limit for file-based runners and direct Release measurement to a .csproj runner started from its Release DLL or apphost. This matches runfile-coverage.cs:87-101, where the .cs path is used only when an entry-point file is set, and otherwise the running apphost or DLL is relaunched.

### M2 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs:59

Opportunity. The new test claimed [Proves] on TryRelaunchAsync, which it only reaches in a child process, so prove mode could not confirm it. Fixed in 9b3f381: the attribute is now [KnownTautology("child-process test")], matching the other child-process tests in the class. All assertions are unchanged, so the check is not weakened.

### M3 — Severity: nit — Status: fixed

- Location: source/timewarp-jaribu/runfile-coverage-options.cs:4

Opportunity. The Purpose and Design regions named only RunAllTests as the consumer of these options. Fixed in 9b3f381: both regions now name RunAllTests and RunfileCoverage.TryRelaunchAsync, and still describe the JARIBU_COVERAGE=1 opt-in when the options are omitted.

## Reviewer notes

Reviewed the delta since round 1: fix commit 9b3f381 (README, the options file's comments, one test attribute, work.md) and the host kitchen commits. Checked the new README wording against the code that chooses the relaunch command, including the case where a DLL is started through dotnet. The file-based and .csproj statements are both accurate. The attribute change follows the existing convention in the test class and removes no assertion. The options comments match the public surface. The fix commit changes no runtime code. The recorded Results and How to validate were refreshed for the fix pass and cover the change. The goal restatement matches the task. No new findings; M1, M2 and M3 are fixed and the disposition is clean.
