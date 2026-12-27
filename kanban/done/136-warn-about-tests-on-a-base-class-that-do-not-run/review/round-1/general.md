# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 249bcc2424ceb0ea37d0593102a0b2db264345e2..407bead55bd7292c6c35b0dcdcaf3aac77d4f929
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-jaribu/test-runner.diagnostics.cs:9

Opportunity. The Design region no longer describes this file. Trigger (produced): this change. Line 9 lists the near-misses as only the return-type and open-generic shapes, and line 10 says 'Hook names are validated by ResolveHook, not here', but DescribeNearMissTests now also reports base-class tests and an unpaired CleanUpOnce hook. The Purpose line also says only 'near-miss test signatures'. The Design region in source/timewarp-jaribu/test-runner.cs:74-76 has the same incomplete list. Impact: Design regions are intent evidence, so a later reader could remove the new checks as out of place. Fix: in diagnostics.cs, add that tests declared on a base class, and a valid CleanUpOnce with no SetupOnce in the hierarchy, are near-misses too; say that hook signatures are validated by ResolveHook while the missing pair is reported here, and that an invalid SetupOnce keeps its validation error. Bring the test-runner.cs list in line. Recurrence: keep the full list in one Design region and point to it from the other.

### M2 — Severity: suggestion — Status: open

- Location: readme.md:545

Opportunity (documentation drift). The user-facing docs list the near-miss shapes in full and omit the two new ones. Trigger (produced): a user runs --strict-signatures on a derived class whose base has public static Task tests, or on a class with CleanUpOnce and no SetupOnce. The run now fails, and no document says why. Places: readme.md:545, agent.md:63, documentation/architecture.md:13, skills/tw-jaribu/SKILL.md:75, tests/timewarp-jaribu/test-plan.md:39, and the --strict-signatures help text at source/timewarp-jaribu-testing-platform/jaribu-command-line-options.cs:69 ('has a near-miss test signature'). Fix: add one short sentence in each document saying that tests declared on a base class do not run on the derived class, and that a CleanUpOnce without a SetupOnce never runs; both warn by default and fail under strict signatures. Reword the option help to cover them, and add the why note the skill file uses. Recurrence: none automated; keep the full list in the readme and shorten the other copies.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-jaribu/test-runner.diagnostics.cs:65

Violation, constructed. A base-class test that the derived class re-declares with 'public static new Task X()' is still reported as not running, although X runs on the derived class; strict mode adds an Error node named X#index. Trigger (constructed): a static base test hidden by a static derived test. The nearest org code, timewarp-architecture tests/libraries/timewarp-identity-tests/in-memory-principal-store-contract-tests.cs, re-exports instance base methods, which DiscoverTests does not return, so it does not warn. Impact: a warning the author cannot clear by re-exporting the test. Fix if it ever occurs: skip a base method whose name and parameter types match a test declared on a more derived type. Recurrence: a fixture with a re-exported base test. Constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the source and test diff against the task, the restated goal and the recorded results, and read the code it reaches: PlanClass, ResolveHook, ClassMetadata, the class-run cleanup path, ApplySignatureDiagnosticsAsync and the callers of DiscoverTests.

Correctness: DeclaredOnly makes the decision explicit without changing which tests run, because reflection already left out inherited static methods. The base-type walk visits each base once and stops at object, so each base test is reported once. The unpaired-cleanup check uses the same resolved hooks the runner uses: an inherited SetupOnce counts as a pair, and an invalid SetupOnce or CleanUpOnce keeps its existing validation error instead of also warning. Both new shapes go through the existing near-miss path, so strict mode, filters and unique node ids behave as before. A search of the repo's test fixtures found no existing class with a valid CleanUpOnce and no SetupOnce outside the new fixture.

Tests: the three new tests cover the default warning, the strict errors and the inherited-setup pair, and the fixtures throw if a base test or an unpaired cleanup runs. No check was weakened.

Record: the results cover the build, the changed test file (19 passed) and the audit. They do not mention a full test run, which CI covers. No targeted command was needed.

Conclusion: the behavior is correct and matches the task. The remaining work is stale Design regions (M1) and documentation (M2). M3 is a constructed case, recorded as wontfix.
