# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 407bead55bd7292c6c35b0dcdcaf3aac77d4f929..5c28f7c3cb3ae6f5ade54d4950a2f7f841a6ddb9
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
| nit | 0 | 0 | 2 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-jaribu/test-runner.diagnostics.cs:9

Opportunity. The Design regions in test-runner.diagnostics.cs and test-runner.cs listed only the older near-miss shapes. Fixed in e67ebdf: the diagnostics Purpose and Design regions now cover base-class tests and a valid CleanUpOnce with no SetupOnce in the hierarchy, say that ResolveHook validates hook signatures, and say that an invalid SetupOnce keeps its validation error. test-runner.cs now points to that one list.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: readme.md:545

Opportunity (documentation drift). The user-facing docs and the --strict-signatures help omitted the two new near-misses. Fixed in e67ebdf: readme.md, agent.md, documentation/architecture.md, skills/tw-jaribu/SKILL.md (with a why note), tests/timewarp-jaribu/test-plan.md and the option help in jaribu-command-line-options.cs all describe both cases, the default warning and the strict failure, and they match the code.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-jaribu/test-runner.diagnostics.cs:67

Violation, constructed. A base-class static test that the derived class re-declares with 'public static new Task X()' is still reported as not running, although X runs on the derived class. Trigger (constructed): a static base test hidden by a static derived test; no org repo was found with one. Impact: a warning the author cannot clear by re-declaring the test. Fix if it ever occurs: skip a base method whose name and parameter types match a test declared on a more derived type. Recurrence: a fixture with a re-declared base test. Constructed trigger, recorded once; does not block.

### M4 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-jaribu/test-runner.hooks.cs:13

Opportunity. The hooks Design region says 'A near-miss hook fails the class before any body runs'. The runner now also uses 'Near-miss hook' for an unpaired CleanUpOnce, which only warns by default, so the term has two meanings. Trigger (produced): this change; the fix pass reworded the same sentence to 'invalid hook signature' in the docs but not in this comment. Impact: a reader could think an unpaired CleanUpOnce fails the class. Fix: change the comment to 'An invalid hook signature fails the class'. Recurrence: none automated. Wontfix rationale: it is comment wording only, the diagnostics Design region states the behavior correctly, and it should not hold the walk; correct it when that file is next edited.

## Reviewer summary

Round 2 review of task 136 at 5c28f7c, covering the changes since round 1 (407bead). No findings are open.

M1 is fixed. The Design region in test-runner.diagnostics.cs now lists base-class tests and an unpaired CleanUpOnce as near-misses, and test-runner.cs points to that list instead of keeping its own copy. M2 is fixed. The readme, agent.md, architecture.md, test-plan.md, the tw-jaribu skill and the --strict-signatures help text all describe both new warnings and say they fail a strict run. The wording matches what the code does.

M3 stays wontfix because no org repo has that setup. I recorded one new nit, M4, as wontfix: a comment in test-runner.hooks.cs still says "near-miss hook" for an invalid hook signature. The disposition is accepted-exceptions.

The fix pass changed only comments, documentation and one help string, so runner behavior is the same as in round 1. I ran no build, tests or audit. The recorded results show the build passing again after the fix, 19 and 10 tests passing in the two named files, and the audit with zero failures. They do not mention a full test run, which is left to CI. I added the round 2 result and disposition to work.md. The restated goal matches the task, so there is no misread.
