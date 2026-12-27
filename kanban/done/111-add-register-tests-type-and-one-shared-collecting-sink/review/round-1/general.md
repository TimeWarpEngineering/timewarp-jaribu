# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 48330f9d1bbe32490ebddfba8c61e928cc3572a7..8052b2705f39dbedd255021375e3c6912654b01f
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: wontfix

- Location: source/timewarp-jaribu/test-runner.registration.cs:11

Opportunity. The new public overload makes a reflection lookup of RegisterTests by name ambiguous, and one org repo does that lookup. Trigger (produced at the next package bump): timewarp-ganda tests/timewarp-ganda-tests/jaribu-registration.cs calls typeof(TestRunner).GetMethod(nameof(TestRunner.RegisterTests), Public | Static), and two methods now match. Impact: the code still compiles, but JaribuRegistration.Restrict throws AmbiguousMatchException at run time, which stops its --class, --checkout-builds and --shard test runs. Nothing fails today because timewarp-ganda pins Jaribu 1.0.0-beta.27 and this change is not released. Fix: in the timewarp-ganda PR that bumps Jaribu, replace the reflection with TestRunner.RegisterTests(type) and correct that file's Design region. Recurrence: the typed overload removes the need for reflection. Wontfix rationale, decided by the reviewer: the overload is what the card asks for, breaking changes are allowed, and this repository has no fix to make. The follow-up is recorded in work.md under Review disposition.

## Reviewer notes

Reviewed the full source and test diff against the task and the implementer's restatement, which agree. Registration: the generic form delegates to RegisterTests(Type), the null guard runs before the lock, and duplicate handling and order are unchanged. [Proves] claims resolve by name across all overloads, so the new overload does not break them. Shared helper: it saves a snapshot, clears the registry, and restores the original order in a finally block. The cancellation test still releases its hold and drains before the registry is restored. The shared sink covers what each of the five removed sinks collected. Includes: all five runfiles include the helper, the MTP project compiles it explicitly, and the CI runner's DeduplicateCiRunnerSources target handles the repeated include. Tests: the assertions are kept. The duplicate test now mixes both overloads, and the new null test would fail if the guard were removed. The recorded results cover the build, the five suites and the audit; a combined CI-runner or MTP test run is not recorded and is left to CI. A search of the org repos' master worktrees found one outside caller affected by the overload, timewarp-ganda, recorded as M1. Conclusion: approve with one accepted exception.
