# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 064472e54ac2e30b732103202c26a02fde5e3aeb..49e543aa4a3a14935a9dc62e955f394730ba81bf
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-jaribu/test-runner.summary.cs:215

Violation, resolved. A standalone run whose class or method filter selected nothing exited 0. RunAllTestsCore now checks, after the class loop and when not cancelled, whether a name filter is set and passed + failed + skipped is 0. If so it prints 'No tests matched' with the filter and returns 1. AllowEmpty does not waive it, and the Design region says so. The per-class result is unchanged. Arguments_Should_FailWhenNameFiltersSelectNothing asserts exit 1 and the message for a class miss and for a method miss with --allow-empty. Arguments_Should_RunMatchingClass covers a matching class through RunAllTests.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-jaribu/SKILL.md:337

Opportunity, documentation drift, resolved. The skill's standalone section now shows RunAllTests(TestRunOptions.FromArgs(args)), says unknown options throw and that program-specific options must be removed first, states the name-filter exit rule, and carries a why-note. The Runner section of documentation/architecture.md has the matching line.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: readme.md:415

Opportunity, documentation drift. The readme does not state the exit rule added for M1. Its --filter-class and --filter-method rows say only that non-matches are omitted, while the --filter-tag row states the equivalent tag rule. skills/tw-jaribu/SKILL.md:93 also says AllowEmpty opts out of the no-registered-classes failure 'unless a tag filter is resolved', but a class or method filter now fails that run too. Trigger (produced): a reader who uses only the readme table or that skill line. Impact: exit 1 is unexpected, though the run prints the unmatched filter. Fix: add 'A standalone run that selects no test exits 1 even with AllowEmpty' to the two readme rows, and add class and method filters to the skill line. Recurrence: none proposed; this is a prose fix. Wontfix rationale: the skill's standalone section and the architecture guide state the rule and the failure explains itself, so it does not justify another fix pass. Correct the lines on the next edit of those files.

## Reviewer summary

Round 2 review of task 110 at 49e543a, covering the fix delta since f0abb89. Both round 1 findings are fixed, and nothing is open.

- M1 (bug), fixed: `RunAllTests` now exits 1 and names the filter when `--filter-class` or `--filter-method` produces no test node across all classes, even with `--allow-empty`. Results for a single class are unchanged. New child-process tests cover a class miss, a method miss and a matching class.
- M2 (suggestion), fixed: the shipped `tw-jaribu` skill and `documentation/architecture.md` now document `TestRunOptions.FromArgs(args)` and the exit rule. The skill also says that unknown options throw.
- M3 (nit), new, wontfix: `readme.md` and line 93 of the skill do not mention the new exit rule. The rule is stated elsewhere in the skill and in the architecture guide, and the run prints the unmatched filter, so I did not hold the walk for it.

The disposition is accepted-exceptions because of M3. The implementer's restatement matches the task, so I recorded no misread.

This was a read-only review: I ran no build, tests, audit, hooks or targeted command. The recorded Results for fix pass 2 cover the build, three test files (13, 16 and 9 tests passed) and the audit (0 failures, one written-paths warning).

In the kitchen I added the review disposition to `## Results` in `work.md`, replacing a stray duplicate session line there, and wrote `review/disposition.md`. Both are unstaged.

Follow-up: replacing the 19 parser copies is still to do in timewarp-ganda. Programs there with their own options must remove them before calling `FromArgs`. The branch was also 6 commits behind its base when I started.
