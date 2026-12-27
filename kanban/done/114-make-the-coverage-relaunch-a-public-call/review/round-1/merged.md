# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 52af1fb02e72c236fda4f96fe0763a0c8385bab2..18d3f822aa8f64b07570b75fa42cd522221f711f
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: readme.md:266

Opportunity (documentation drift). The README states the wrong way to measure Release for a file-based runner. It says "To measure Release, run the compiled Release DLL or apphost" right after describing file-based relaunches. Trigger: `dotnet build runner.cs -c Release`, then run the built DLL or apphost with coverage on. The SDK writes EntryPointFilePath into that build's runtimeconfig.json, so runfile-coverage.cs:69 and :87-90 still pick `dotnet <runner>.cs`, and the child is built as Debug. Targeted check: a throwaway runfile in /tmp that prints its configuration and AppContext EntryPointFilePath, built with -c Release, run as the DLL, as the apphost, and as `dotnet <file>.cs`. Reason: to test this one sentence. Result: the DLL and the apphost printed Release with the .cs entry point set; `dotnet <file>.cs`, which is what the relaunch runs, printed Debug. The output of `dotnet publish -p:PublishAot=false` had no entry point. Impact: this sentence is the chosen fix for RR-run-artifacts-04, and following it silently measures Debug. Fix: say that only a compiled host project (a .csproj runner started as its Release DLL or apphost) keeps Release, and that a built file-based runner still relaunches its .cs source with the default configuration. Correct the same sentence in the work.md Results. Recurrence: none needed beyond the corrected text, since no org runner uses -c Release.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs:59

Opportunity. The new test carries a [Proves] claim that prove mode cannot confirm. Trigger: running this suite with --prove against an instrumented build. TautologyExecutor breaks TryRelaunchAsync inside the test process, but DirectCall_Should_ContinueWhenOffAndReturnTheActiveChildExitCode only reaches that method through `dotnet run` of the probe, a separate process where nothing is broken. The test still passes, so the claim is reported as unproven, or as zero coverage, and strict mode fails it. Impact: the attribute states a proof that does not exist. The other child-process tests in this class use [KnownTautology("child-process test")], and the tw-jaribu skill names that attribute for child-process tests. Fix: replace the [Proves] line with [KnownTautology("child-process test")]. The assertions are good and should stay. Recurrence: strict prove mode already reports this case when it is run.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-jaribu/runfile-coverage-options.cs:4

Opportunity. The Purpose and Design regions no longer match the public surface. Purpose says the options turn on collection "for a RunAllTests runfile launch", and Design (line 8) says opt-in is "the object passed to RunAllTests". After this change a custom runner can also pass the same record to RunfileCoverage.TryRelaunchAsync. Trigger: a reader using these regions as the intent source for the options type. Impact: the stated intent omits the new caller. Fix: name TryRelaunchAsync beside RunAllTests in both sentences. Recurrence: none; this is wording only.

## Reviewer summary

Round 1 review of task 114 at 18d3f82. The code change is correct. `RunfileCoverage.TryRelaunchAsync` is now public with optional arguments. It returns the child's exit code, or null when coverage is off or the process is already instrumented. `RunAllTests` still uses the same call, so the rule has one owner. The public surface is only that method, because the other members stay internal or private. The new signature fits both timewarp-nuru runners that copy the check today; replacing those copies is the separate task timewarp-nuru#679. The transitive-directives property is already gone from ci-test-suite.cs, as the record says. The implementer restatement matches the task, so there is no misread to record.

Three findings are open. M1: the README tells readers to run the compiled Release DLL or apphost to measure Release, but for a file-based runner that still relaunches the .cs file as Debug. M2: the new test claims `[Proves]` on a method that only runs in a child process, so prove mode can never confirm the claim. M3: the Purpose and Design text in runfile-coverage-options.cs still says only RunAllTests takes these options.

I did not run the build, tests or audit. The recorded Results cover them: build passed, 17 of 17 tests in the coverage suite passed, and the audit had 50 passed and 0 failed. I ran one targeted check for M1, using a throwaway runfile in /tmp that I have since removed. No kitchen or product files were edited. The disposition still has to be added to Results after the fix pass.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
