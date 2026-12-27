# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: bd4748eb746e5330087afe72130004652465bf6e..037ede2196c3828d378ec1ee049148db6636e594
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: skills/tw-jaribu/SKILL.md:90

Opportunity (documentation drift). Two agent-facing documents still describe the fallback this change deletes. skills/tw-jaribu/SKILL.md:90 says "A host that drops output-device warnings reports the same text as a skipped node", with its provenance note on line 91 ("SDK 10.0.403 drops the warning line"). agent.md:63 has the same sentence. The matching readme.md sentence was removed, but these two were missed. Trigger (produced): any agent that loads the tw-jaribu skill or agent.md reads this today. Impact: it is told to expect a skipped node that JaribuTestFramework no longer publishes. Fix: delete that sentence from SKILL.md:90 and agent.md:63. Remove the SDK 10.0.403 clause from the note on SKILL.md:91, keep the task 044 provenance, and add a task 113 why-note for the edit. Change no code. Recurrence: none proposed, because this is a one-time cleanup.

## Reviewer notes

Reviewed the full product diff against origin/master, the task spec, the goal restatement, the recorded results, and the task 094 evidence behind RR-testing-platform-03, 05 and 07.

Correctness: signature warnings now go only through IOutputDevice.DisplayAsync, under the same class-selection condition as before, and strict mode still passes StrictSignatures to the runner. The project targets net11.0 and CI installs SDK 11.0.x, which fits the recorded evidence that no supported host reaches the fallback. JaribuCapabilities returns an empty collection. The Design region still explains why tree filtering works without a declared capability, and the recorded node-identity tests exercise tree-filter selection. Removing EncodeSegment does not change paths for real C# type, method or assembly names, which cannot contain a slash. The targets file forces IsTestingPlatformApplication to false only when the direct-reference marker from build/ props is absent, so direct consumers are unaffected.

Tests: the changed assertions are tighter. Skipped must be exactly 0 instead of at most 1, and the harness no longer ignores near-miss nodes. The removed opt-in assertions covered only the deleted feature, and the task names that removal.

The case predicate is already built once above the discovery/run branch, so no edit was needed there. The session stack was left alone, as the task requires. A trial merge with origin/master reported no conflicts. A leftover search found stale fallback text in two documents, raised as M1. No other findings.
