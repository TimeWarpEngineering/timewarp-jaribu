# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 25a56079ade50e371b5885a2deb51c714da86ca4..e448d3a07200649098184cf44d244b5ac086c691
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: documentation/architecture.md:47

Violation, constructed. The runner no longer reads [KnownTautology] (source/timewarp-jaribu/test-runner.metadata.cs), so a constructor rejection on that attribute is no longer reported. architecture.md still says any constructor rejection on a discovered method is one Error node. Trigger (constructed): [KnownTautology(null)] on a test; a search of this repository's .cs files finds none. Impact: that test now runs normally instead of reporting an Error that names the attribute. Fix: say in the KnownTautology row that only the analyzer reads the attribute, or limit the rejection sentence to the attributes the runner reads. Recurrence: an analyzer diagnostic for a null reason would catch it at build time. Constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the full source, tools, props, docs and skill diff from 25a5607 to e448d3a, and the removed lines in the tests.

Task fit: the restatement matches the card. The trial counts add up to 267 (209 proved, 1 unproven, 25 zero-coverage, 28 known, 4 failed before proof). The tool-fault explanation holds in the old source: AttemptAsync pushed a scope with no broken prefixes, and IsBroken read only the current scope, so the nested run hid the outer break. Deletion follows from the card's decision. The 25 zero-coverage cases are explained as a group and not listed, and I could not find the raw log to check them.

Correctness: InvokeAsync keeps its budget, cancellation, timeout and skip classification after the probe calls were removed. ExecuteCaseAsync now calls RunPreparedTestAsync directly with the same arguments. The run-depth counter was renamed and still guards the tag environment reads. The MTP adapter keeps the filtered count and signature warnings. The MTP and runfile option lists agree.

Packaging: the package file check, the consumer smoke build, the solution and the package pins no longer mention the weaver or Mono.Cecil. The consumer smoke still checks JARIBU1002 on the test project only.

Tests: the removed tests covered only the removed feature, and the analyzer fixture test is intact. The skip test lost only its prove input and tautology assertions. The TW0007 exclusions were removed and replaced by shared usings, which tightens the check.

Audit fallout: the pin bumps are baseline policy. The WithFile adapter and the numeric run id are small, and the adapter's reason is recorded in the Design region.

Recorded gates cover the change: build, named test files, a rerun after the merge, and audit. The files that run only in the combined suite rely on CI. The only finding is M1, a constructed nit.
