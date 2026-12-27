# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 52af1fb02e72c236fda4f96fe0763a0c8385bab2..18d3f822aa8f64b07570b75fa42cd522221f711f
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: readme.md:266

Opportunity (documentation drift). The README states the wrong way to measure Release for a file-based runner. It says "To measure Release, run the compiled Release DLL or apphost" right after describing file-based relaunches. Trigger: `dotnet build runner.cs -c Release`, then run the built DLL or apphost with coverage on. The SDK writes EntryPointFilePath into that build's runtimeconfig.json, so runfile-coverage.cs:69 and :87-90 still pick `dotnet <runner>.cs`, and the child is built as Debug. Targeted check: a throwaway runfile in /tmp that prints its configuration and AppContext EntryPointFilePath, built with -c Release, run as the DLL, as the apphost, and as `dotnet <file>.cs`. Reason: to test this one sentence. Result: the DLL and the apphost printed Release with the .cs entry point set; `dotnet <file>.cs`, which is what the relaunch runs, printed Debug. The output of `dotnet publish -p:PublishAot=false` had no entry point. Impact: this sentence is the chosen fix for RR-run-artifacts-04, and following it silently measures Debug. Fix: say that only a compiled host project (a .csproj runner started as its Release DLL or apphost) keeps Release, and that a built file-based runner still relaunches its .cs source with the default configuration. Correct the same sentence in the work.md Results. Recurrence: none needed beyond the corrected text, since no org runner uses -c Release.

### M2 — Severity: suggestion — Status: open

- Location: tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs:59

Opportunity. The new test carries a [Proves] claim that prove mode cannot confirm. Trigger: running this suite with --prove against an instrumented build. TautologyExecutor breaks TryRelaunchAsync inside the test process, but DirectCall_Should_ContinueWhenOffAndReturnTheActiveChildExitCode only reaches that method through `dotnet run` of the probe, a separate process where nothing is broken. The test still passes, so the claim is reported as unproven, or as zero coverage, and strict mode fails it. Impact: the attribute states a proof that does not exist. The other child-process tests in this class use [KnownTautology("child-process test")], and the tw-jaribu skill names that attribute for child-process tests. Fix: replace the [Proves] line with [KnownTautology("child-process test")]. The assertions are good and should stay. Recurrence: strict prove mode already reports this case when it is run.

### M3 — Severity: nit — Status: open

- Location: source/timewarp-jaribu/runfile-coverage-options.cs:4

Opportunity. The Purpose and Design regions no longer match the public surface. Purpose says the options turn on collection "for a RunAllTests runfile launch", and Design (line 8) says opt-in is "the object passed to RunAllTests". After this change a custom runner can also pass the same record to RunfileCoverage.TryRelaunchAsync. Trigger: a reader using these regions as the intent source for the options type. Impact: the stated intent omits the new caller. Fix: name TryRelaunchAsync beside RunAllTests in both sentences. Recurrence: none; this is wording only.

## Reviewer notes

Reviewed the full product diff (README, the four RunfileCoverage partials, the probe fixture and the new test), the RunAllTests call site, the options type, ci-test-suite.cs, the tautology executor and its documentation, the original findings from task 094, and the two timewarp-nuru runners that copy the check. Correctness: the relaunch logic is unchanged and only its visibility and default arguments differ. Null is returned only when coverage is not requested or the process is already instrumented; every failure path returns 1, so a caller that returns any non-null value behaves correctly. A custom runner that calls it and later calls RunAllTests does not relaunch twice, because the child carries JARIBU_COVERAGE_ACTIVE=1. Constants and helpers stay internal or private. The new test covers both the continue path (exit 7, tool not invoked) and the relaunch path (exit 4, one launch, active child). RR-run-artifacts-07 is met on the library side, and removing the two copies belongs to timewarp-nuru#679. RR-run-artifacts-04 was answered by stating the limit in the README, which the task allows, but the stated workaround is wrong for file-based runners (M1). The transitive-directives property is already absent from ci-test-suite.cs. The new test's [Proves] claim cannot be proven across a process boundary (M2), and the options file's regions are slightly stale (M3). The goal restatement matches the task. The recorded Results and How to validate cover the change, and the build, tests and audit were not rerun.
