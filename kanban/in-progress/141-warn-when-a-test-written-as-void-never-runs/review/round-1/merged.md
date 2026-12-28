# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 370d4037ff05e22f14af5e502a88ba9e9b5749ec..12e82999eecf06a9595859d88a8e8bffc57480e1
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
- Location: skills/tw-jaribu/SKILL.md:79

Opportunity. Documentation drift: the skill's Test Methods list still says only "Ordinary `void` helpers are ignored". The change updated readme.md and documentation/architecture.md but not this skill, although the checklist asks for the user documentation to be updated. Trigger (produced): an author or agent writes a synchronous test as `public static void X_Should_Y()`, the mistake the task describes in timewarp-ganda task 955, and reads this skill for the rules. Impact: the skill does not say that this form never runs, that it now warns, or that strict signatures fail it. Fix: replace the line with one saying that a `public static void` method named `X_Should_Y`, with parameters or on a base class included, never runs and is a near-miss that warns by default and fails under strict signatures; that a synchronous test returns `Task` and ends with `return Task.CompletedTask`; and that other `void` helpers are ignored. Add the `why: task 141` note the skill uses for its edits. Recurrence: none needed beyond the runtime warning this change adds.

## Reviewer summary

Round 1 review of task 141 at 12e8299. The code does what the task asks: a public static void method with text on both sides of _Should_ is now a near-miss, on the test class and on its base classes. Each one warns once by default and becomes an Error node under strict signatures. Other void helpers and the lifecycle hooks behave as before. TerminalSink and the MTP framework already print every signature warning, so the new ones show in runfiles and in dotnet test. The implementer's restated goal matches the task, so there is no misread.

I found no bugs. One suggestion is open (M1): the tw-jaribu skill, which test authors read, still says only that ordinary void helpers are ignored and does not mention the new warning. It needs a short documentation fix.

I ran no build, test or audit. I read the diff, the surrounding code and the recorded results, which cover the five affected test files, the build and the repo audit. I added a Review section to work.md and left it unstaged for the host; its disposition line needs updating after the fix pass.

## Reviewer detail

fix pass needed for open findings M1
