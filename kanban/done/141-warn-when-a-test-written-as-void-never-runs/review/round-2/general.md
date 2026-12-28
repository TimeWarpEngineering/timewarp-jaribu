# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 12e82999eecf06a9595859d88a8e8bffc57480e1..fa598745e99c6b324c9e0790f8c852ad5eb92412
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: skills/tw-jaribu/SKILL.md:79

Opportunity. Documentation drift: the skill's Test Methods list said only that ordinary void helpers are ignored, so a test author was not told that a public static void X_Should_Y() method never runs and now warns. Fixed in 478021d: line 79 now covers the name form, parameters, base classes, the default warning and the strict failure, and says other ordinary void helpers are ignored. Line 74 says a synchronous test returns Task and ends with return Task.CompletedTask. The why note for task 141 is present.

## Reviewer notes

Reviewed the delta 12e8299..fa59874. The only product file in it is skills/tw-jaribu/SKILL.md; the rest is the task kitchen.

I compared the new skill text with test-runner.diagnostics.cs, readme.md and documentation/architecture.md. The claims about parameterized methods, base-class methods, one warning per method and strict failure match AddSignatureWarnings and IsNearMissTest. The phrase 'other ordinary void helpers' stays accurate, because async void methods on the test class are still reported as near-misses. The replaced line 'Must be public static async Task' was too narrow, since a non-async method returning Task is discovered, so the new wording is a correction.

The recorded results cover the fix: build and repo audit passed, and no test files changed.

Conclusion: M1 is fixed and there are no new findings.
