# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 370d4037ff05e22f14af5e502a88ba9e9b5749ec..12e82999eecf06a9595859d88a8e8bffc57480e1
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: skills/tw-jaribu/SKILL.md:79

Opportunity. Documentation drift: the skill's Test Methods list still says only "Ordinary `void` helpers are ignored". The change updated readme.md and documentation/architecture.md but not this skill, although the checklist asks for the user documentation to be updated. Trigger (produced): an author or agent writes a synchronous test as `public static void X_Should_Y()`, the mistake the task describes in timewarp-ganda task 955, and reads this skill for the rules. Impact: the skill does not say that this form never runs, that it now warns, or that strict signatures fail it. Fix: replace the line with one saying that a `public static void` method named `X_Should_Y`, with parameters or on a base class included, never runs and is a near-miss that warns by default and fails under strict signatures; that a synchronous test returns `Task` and ends with `return Task.CompletedTask`; and that other `void` helpers are ignored. Add the `why: task 141` note the skill uses for its edits. Recurrence: none needed beyond the runtime warning this change adds.

## Reviewer notes

Reviewed the full diff against master, the callers of DescribeNearMissTests, both places that print SignatureWarnings (terminal-sink.cs and jaribu-test-framework.cs), the changed tests, the documentation, and the recorded results.

Correctness: the name check requires at least one character on each side of _Should_, so Missing_Should_ and _Should_Missing stay silent, and the shortest valid name is accepted. Reflection now uses DeclaredOnly per type and walks the base classes, so each declared method is listed once. On base classes only void methods with the test name form are added; Task tests there are still reported by the existing base-class message. Hook names are excluded before the return type is checked. Strict mode reuses the existing Error node path with an indexed uid, so overloads stay distinct. No test or source asserts the old message text.

Tests: they cover a parameterized method, a base-class method, a plain helper, both incomplete names, terminal output, strict Error nodes, and dotnet test output in default and strict mode. The three fixtures that are void on purpose now expect the warning. The ShouldBeFalse to ShouldBeTrue change in runner-guards is the contract change the task requests, not a weakened check.

Record: Results and How to validate cover the build, the five affected test files and the audit. The restated goal matches the task.

Conclusion: no correctness findings. One documentation gap in the tw-jaribu skill (M1).
