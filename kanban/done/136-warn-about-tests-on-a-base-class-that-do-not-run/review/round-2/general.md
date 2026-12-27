# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 407bead55bd7292c6c35b0dcdcaf3aac77d4f929..5c28f7c3cb3ae6f5ade54d4950a2f7f841a6ddb9
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-jaribu/test-runner.diagnostics.cs:9

Opportunity. The Design regions in test-runner.diagnostics.cs and test-runner.cs listed only the older near-miss shapes. Fixed in e67ebdf: the diagnostics Purpose and Design regions now cover base-class tests and a valid CleanUpOnce with no SetupOnce in the hierarchy, say that ResolveHook validates hook signatures, and say that an invalid SetupOnce keeps its validation error. test-runner.cs now points to that one list.

### M2 — Severity: suggestion — Status: fixed

- Location: readme.md:545

Opportunity (documentation drift). The user-facing docs and the --strict-signatures help omitted the two new near-misses. Fixed in e67ebdf: readme.md, agent.md, documentation/architecture.md, skills/tw-jaribu/SKILL.md (with a why note), tests/timewarp-jaribu/test-plan.md and the option help in jaribu-command-line-options.cs all describe both cases, the default warning and the strict failure, and they match the code.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-jaribu/test-runner.diagnostics.cs:67

Violation, constructed. A base-class static test that the derived class re-declares with 'public static new Task X()' is still reported as not running, although X runs on the derived class. Trigger (constructed): a static base test hidden by a static derived test; no org repo was found with one. Impact: a warning the author cannot clear by re-declaring the test. Fix if it ever occurs: skip a base method whose name and parameter types match a test declared on a more derived type. Recurrence: a fixture with a re-declared base test. Constructed trigger, recorded once; does not block.

### M4 — Severity: nit — Status: wontfix

- Location: source/timewarp-jaribu/test-runner.hooks.cs:13

Opportunity. The hooks Design region says 'A near-miss hook fails the class before any body runs'. The runner now also uses 'Near-miss hook' for an unpaired CleanUpOnce, which only warns by default, so the term has two meanings. Trigger (produced): this change; the fix pass reworded the same sentence to 'invalid hook signature' in the docs but not in this comment. Impact: a reader could think an unpaired CleanUpOnce fails the class. Fix: change the comment to 'An invalid hook signature fails the class'. Recurrence: none automated. Wontfix rationale: it is comment wording only, the diagnostics Design region states the behavior correctly, and it should not hold the walk; correct it when that file is next edited.

## Reviewer notes

Reviewed the delta from 407bead to 5c28f7c against M1, M2, the task and the restated goal, and compared each reworded sentence with the code in test-runner.diagnostics.cs and test-runner.discovery.cs.

M1: the diagnostics Design region now matches DescribeNearMissTests, including the hierarchy check for SetupOnce and the invalid-SetupOnce case. test-runner.cs points to that region, so the list has one owner.

M2: all six places named in round 1 are updated and accurate. A search for the near-miss and strict-signatures terms found no other user-facing text that omits the new cases.

New defects: the delta changes only comments, documentation and one help string, so behavior is unchanged and no check was weakened. One leftover comment in test-runner.hooks.cs uses 'near-miss hook' in the older sense; it is recorded as M4, wontfix.

Record: the results show the build passing again after the fix, the two named test files passing (19 and 10 tests) and the audit with zero failures. A full test run is not recorded and is left to CI. No targeted command was needed.

Conclusion: no open findings; disposition accepted-exceptions for M3 and M4.
