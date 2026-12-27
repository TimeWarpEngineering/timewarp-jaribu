# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d61f2123ecd60ea47018d0c10df8aadf00960350..064472e54ac2e30b732103202c26a02fde5e3aeb
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-jaribu/test-runner.summary.cs:149

Violation. A standalone run whose class or method filter selects nothing reports success. Trigger (produced): a mistyped or renamed name passed through the new entry point. Checked with one targeted command, because the new `continue` leaves allStats empty and the method then returns 0: `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/fixtures/tag-filter-probe.cs -- --filter-class Nope` exits 0 and prints nothing; `--filter-method Nope` exits 0 with an empty table. Impact: a script or CI step that names a renamed class passes without running a test. This file's Design region states the opposite intent for tags ('A renamed CI tag cannot turn the leg into a pass'), and only the tag filter has that guard. The MTP host, whose options this copies, uses exit 8 when discovery finds nothing (noted in mtp-node-identity.cs). The method-filter result existed for callers setting MethodNameContains, but this change exposes it on the command line. Fix: in RunAllTestsCore, after the class loop and when not cancelled, if ClassNameContains or MethodNameContains is set and the run produced no test node (passed + failed + skipped is 0), print a line naming the filter and return 1. Keep the per-class result unchanged: test-runner.silent-no-ops.cs asserts that one class with a method-filter miss succeeds. State the rule in the Design region, including whether AllowEmpty waives it. Recurrence: child-probe tests that assert exit 1 and the message for a class miss and a method miss, plus one matching --filter-class run through RunAllTests. The current class-filter tests call only RunTestsAsync and DiscoverTestCases, so the new RunAllTests branch is untested.

### M2 — Severity: suggestion — Status: open

- Location: skills/tw-jaribu/SKILL.md:343

Opportunity, documentation drift. The new entry point is documented only in readme.md. The shipped tw-jaribu skill lists the filter options under 'Jaribu M.T.P. filters' and shows only environment variables for standalone runs, and documentation/architecture.md lists the options only under the MTP adapter section. Trigger (produced): an agent writing or migrating a standalone runner, such as the 19 timewarp-ganda programs, loads this skill. Impact: it is told nothing about FromArgs and may write another hand-made parser, which is what this task removes. Fix: in the skill's standalone section add `return await TestRunner.RunAllTests(TestRunOptions.FromArgs(args));`, say that unknown options throw, so a program with its own options must remove them first, and add the required why-note. Add one line on FromArgs to the Runner section of documentation/architecture.md. Include the M1 exit rule in both. Recurrence: none proposed; this is a prose fix.

## Reviewer notes

Reviewed the full diff against master, the MTP option provider and framework, TestFilter, TautologyOptions, the coverage relaunch, the readme, skill and architecture docs, and the timewarp-ganda programs that will call the new entry point.

Parser: all ten adapter option names are present. Tags accept repeated and grouped values, class and method filters take exactly one value, and flags reject an argument. Absent tag lists stay null, so each side falls back to its own environment variable at depth zero. The tautology flags are added on top of the environment and assembly settings, as the adapter does. The `--option=value` form is not supported, but it throws rather than being ignored.

Coverage relaunch: the child process receives the original arguments, so filters survive it.

Class filter: matching uses the same full-name, ignore-case rule as the adapter in both discovery and runs. The gap is the exit code when a class or method filter selects nothing (M1).

Tests and record: the done-when case is covered by a child-process test, and Results records the build, the 11 tag-filter tests and the audit. The RunAllTests class-filter branch has no test (included in M1).

Docs: the readme is updated; the skill and architecture page are not (M2).

No dependency edges changed, and no check was silenced or weakened. Conclusion: a fix pass is needed for M1 and M2.
