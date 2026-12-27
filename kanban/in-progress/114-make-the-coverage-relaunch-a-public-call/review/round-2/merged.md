# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 18d3f822aa8f64b07570b75fa42cd522221f711f..d73c7aa641a229faa26c94c9bc2247036a70ccb6
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: readme.md:266

Opportunity (documentation drift). The README told readers to run the compiled Release DLL or apphost to measure Release, but a built file-based runner still relaunches its .cs source as Debug. Fixed in 9b3f381: the README and the work.md Results now state that limit for file-based runners and direct Release measurement to a .csproj runner started from its Release DLL or apphost. This matches runfile-coverage.cs:87-101, where the .cs path is used only when an entry-point file is set, and otherwise the running apphost or DLL is relaunched.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs:59

Opportunity. The new test claimed [Proves] on TryRelaunchAsync, which it only reaches in a child process, so prove mode could not confirm it. Fixed in 9b3f381: the attribute is now [KnownTautology("child-process test")], matching the other child-process tests in the class. All assertions are unchanged, so the check is not weakened.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-jaribu/runfile-coverage-options.cs:4

Opportunity. The Purpose and Design regions named only RunAllTests as the consumer of these options. Fixed in 9b3f381: both regions now name RunAllTests and RunfileCoverage.TryRelaunchAsync, and still describe the JARIBU_COVERAGE=1 opt-in when the options are omitted.

## Reviewer summary

Round 2 review of task 114 at d73c7aa. All three round 1 findings are fixed, and the fix commit (9b3f381) introduced nothing new, so no finding is open.

- M1: the README and Results now say that a file-based runner always relaunches its `.cs` source with the SDK default configuration, even when started from its Release DLL or apphost. They say to measure Release with a `.csproj` runner. This matches how the code picks the relaunch command.
- M2: the direct-call test now carries `[KnownTautology("child-process test")]`, like the other child-process tests in the class. Its assertions are unchanged.
- M3: the Purpose and Design text on `RunfileCoverageOptions` now names both `RunAllTests` and `TryRelaunchAsync`.

The goal restatement still matches the task, so there is no misread to record. I did not run the build, tests or audit. The implementer's record for the fix pass says the build passed, all 17 tests in the coverage suite passed, and the audit had 50 passed and 0 failed. I ran no targeted check this round. I added the review disposition (clean, 2 rounds) to Results in work.md and left it unstaged for the host. Replacing the two copied checks in timewarp-nuru remains separate work.
