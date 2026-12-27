# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 249bcc2424ceb0ea37d0593102a0b2db264345e2..407bead55bd7292c6c35b0dcdcaf3aac77d4f929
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
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-jaribu/test-runner.diagnostics.cs:9

Opportunity. The Design region no longer describes this file. Trigger (produced): this change. Line 9 lists the near-misses as only the return-type and open-generic shapes, and line 10 says 'Hook names are validated by ResolveHook, not here', but DescribeNearMissTests now also reports base-class tests and an unpaired CleanUpOnce hook. The Purpose line also says only 'near-miss test signatures'. The Design region in source/timewarp-jaribu/test-runner.cs:74-76 has the same incomplete list. Impact: Design regions are intent evidence, so a later reader could remove the new checks as out of place. Fix: in diagnostics.cs, add that tests declared on a base class, and a valid CleanUpOnce with no SetupOnce in the hierarchy, are near-misses too; say that hook signatures are validated by ResolveHook while the missing pair is reported here, and that an invalid SetupOnce keeps its validation error. Bring the test-runner.cs list in line. Recurrence: keep the full list in one Design region and point to it from the other.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: readme.md:545

Opportunity (documentation drift). The user-facing docs list the near-miss shapes in full and omit the two new ones. Trigger (produced): a user runs --strict-signatures on a derived class whose base has public static Task tests, or on a class with CleanUpOnce and no SetupOnce. The run now fails, and no document says why. Places: readme.md:545, agent.md:63, documentation/architecture.md:13, skills/tw-jaribu/SKILL.md:75, tests/timewarp-jaribu/test-plan.md:39, and the --strict-signatures help text at source/timewarp-jaribu-testing-platform/jaribu-command-line-options.cs:69 ('has a near-miss test signature'). Fix: add one short sentence in each document saying that tests declared on a base class do not run on the derived class, and that a CleanUpOnce without a SetupOnce never runs; both warn by default and fail under strict signatures. Reword the option help to cover them, and add the why note the skill file uses. Recurrence: none automated; keep the full list in the readme and shorten the other copies.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-jaribu/test-runner.diagnostics.cs:65

Violation, constructed. A base-class test that the derived class re-declares with 'public static new Task X()' is still reported as not running, although X runs on the derived class; strict mode adds an Error node named X#index. Trigger (constructed): a static base test hidden by a static derived test. The nearest org code, timewarp-architecture tests/libraries/timewarp-identity-tests/in-memory-principal-store-contract-tests.cs, re-exports instance base methods, which DiscoverTests does not return, so it does not warn. Impact: a warning the author cannot clear by re-exporting the test. Fix if it ever occurs: skip a base method whose name and parameter types match a test declared on a more derived type. Recurrence: a fixture with a re-exported base test. Constructed trigger, recorded once; does not block.

## Reviewer summary

Round 1 review of task 136 at 407bead. The code does what the task asks. Tests on a base class still do not run on a derived class. They now produce a warning, or an Error node under StrictSignatures. A CleanUpOnce with no SetupOnce anywhere in the hierarchy is reported the same way. The decision is recorded in the Design region of test-runner.discovery.cs, and the implementer's restated goal matches the task, so there is no misread.

I found no bugs. Two suggestions are open. M1: the Design comments in test-runner.diagnostics.cs and test-runner.cs still describe the old, narrower set of near-misses. M2: the readme, agent.md, architecture.md, test-plan.md, the tw-jaribu skill and the --strict-signatures help text do too, so a strict run can now fail for reasons nobody documented. One nit, M3, is recorded as wontfix because no org repo has that setup.

I ran no build, tests or audit; I read the diff and the recorded results. Those results cover the build, the 19 tests in the changed file and the audit, but not a full test run, which is left to CI. I added a short review note under Results in work.md. The final disposition waits for the fix pass.

## Reviewer detail

fix pass needed for open findings M1, M2
