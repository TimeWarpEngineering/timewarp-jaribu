# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d61f2123ecd60ea47018d0c10df8aadf00960350..064472e54ac2e30b732103202c26a02fde5e3aeb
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
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-jaribu/test-runner.summary.cs:149

Violation. A standalone run whose class or method filter selects nothing reports success. Trigger (produced): a mistyped or renamed name passed through the new entry point. Checked with one targeted command, because the new `continue` leaves allStats empty and the method then returns 0: `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/fixtures/tag-filter-probe.cs -- --filter-class Nope` exits 0 and prints nothing; `--filter-method Nope` exits 0 with an empty table. Impact: a script or CI step that names a renamed class passes without running a test. This file's Design region states the opposite intent for tags ('A renamed CI tag cannot turn the leg into a pass'), and only the tag filter has that guard. The MTP host, whose options this copies, uses exit 8 when discovery finds nothing (noted in mtp-node-identity.cs). The method-filter result existed for callers setting MethodNameContains, but this change exposes it on the command line. Fix: in RunAllTestsCore, after the class loop and when not cancelled, if ClassNameContains or MethodNameContains is set and the run produced no test node (passed + failed + skipped is 0), print a line naming the filter and return 1. Keep the per-class result unchanged: test-runner.silent-no-ops.cs asserts that one class with a method-filter miss succeeds. State the rule in the Design region, including whether AllowEmpty waives it. Recurrence: child-probe tests that assert exit 1 and the message for a class miss and a method miss, plus one matching --filter-class run through RunAllTests. The current class-filter tests call only RunTestsAsync and DiscoverTestCases, so the new RunAllTests branch is untested.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: skills/tw-jaribu/SKILL.md:343

Opportunity, documentation drift. The new entry point is documented only in readme.md. The shipped tw-jaribu skill lists the filter options under 'Jaribu M.T.P. filters' and shows only environment variables for standalone runs, and documentation/architecture.md lists the options only under the MTP adapter section. Trigger (produced): an agent writing or migrating a standalone runner, such as the 19 timewarp-ganda programs, loads this skill. Impact: it is told nothing about FromArgs and may write another hand-made parser, which is what this task removes. Fix: in the skill's standalone section add `return await TestRunner.RunAllTests(TestRunOptions.FromArgs(args));`, say that unknown options throw, so a program with its own options must remove them first, and add the required why-note. Add one line on FromArgs to the Runner section of documentation/architecture.md. Include the M1 exit rule in both. Recurrence: none proposed; this is a prose fix.

## Reviewer summary

Round 1 review of task 110 at 064472e. The entry point does what the card asks. `TestRunOptions.FromArgs(args)` uses the MTP adapter's option names, accepts repeated and grouped tags, and leaves absent tag lists null, so `JARIBU_FILTER_TAG=ci,smoke` selects both tags. The implementer's restatement matches the task, so I recorded no misread.

Two findings are open:
- M1 (bug): a `--filter-class` or `--filter-method` value that matches nothing makes the standalone run exit 0. With `--filter-class` it also prints nothing, so a mistyped class name looks like a passing run.
- M2 (suggestion): the shipped `tw-jaribu` skill and `documentation/architecture.md` do not mention `FromArgs` and still present the filter options as MTP-only.

I ran one targeted command to check the suspected silent pass: `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/fixtures/tag-filter-probe.cs -- <args>`, with three argument sets. `--filter-class Nope` exited 0 with no output. `--filter-method Nope` exited 0 with an empty table. `--filter-tag=ci` threw `ArgumentException`, so the unsupported `=` form fails loudly. I did not run the build, the test suite, the audit or the hooks; the recorded Results cover build, the tag-filter tests and the audit.

Follow-up in timewarp-ganda, not a finding here: `timewarp-ganda-tests` and `timewarp-ganda-audit-tests` also take their own options (`--shard`, `--durations`, `--class`, `--checkout-builds`). `FromArgs` rejects unknown options, so those two programs must remove their own options before calling it.

I added a short Review note to `work.md` and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2
