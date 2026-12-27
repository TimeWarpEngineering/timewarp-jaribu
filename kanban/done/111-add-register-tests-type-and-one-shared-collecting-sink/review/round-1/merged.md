# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 48330f9d1bbe32490ebddfba8c61e928cc3572a7..8052b2705f39dbedd255021375e3c6912654b01f
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 1 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: wontfix

- Axis: general
- Location: source/timewarp-jaribu/test-runner.registration.cs:11

Opportunity. The new public overload makes a reflection lookup of RegisterTests by name ambiguous, and one org repo does that lookup. Trigger (produced at the next package bump): timewarp-ganda tests/timewarp-ganda-tests/jaribu-registration.cs calls typeof(TestRunner).GetMethod(nameof(TestRunner.RegisterTests), Public | Static), and two methods now match. Impact: the code still compiles, but JaribuRegistration.Restrict throws AmbiguousMatchException at run time, which stops its --class, --checkout-builds and --shard test runs. Nothing fails today because timewarp-ganda pins Jaribu 1.0.0-beta.27 and this change is not released. Fix: in the timewarp-ganda PR that bumps Jaribu, replace the reflection with TestRunner.RegisterTests(type) and correct that file's Design region. Recurrence: the typed overload removes the need for reflection. Wontfix rationale, decided by the reviewer: the overload is what the card asks for, breaking changes are allowed, and this repository has no fix to make. The follow-up is recorded in work.md under Review disposition.

## Reviewer summary

Round 1 review of task 111 at 8052b27. The change does what the card asks, and no finding is open.

`TestRunner.RegisterTests(Type)` has a null guard, and the generic form delegates to it under the same lock and duplicate check. The five named suites now share one collecting sink and one isolated-registry helper from `test-runner.helpers.cs`. Each of the five runfiles includes that file, and the MTP project lists it explicitly. The CI runner already removes duplicate includes. No assertion was loosened, and the implementer's restatement matches the task, so there is no misread to record.

There is one accepted exception, M1. The second overload makes a reflection lookup of `RegisterTests` by name ambiguous. timewarp-ganda does exactly that in `tests/timewarp-ganda-tests/jaribu-registration.cs`. It is pinned to Jaribu 1.0.0-beta.27, so nothing fails today, but its filtered and sharded test runs will throw when it moves to the release that carries this change. The fix belongs in the timewarp-ganda bump PR: call `TestRunner.RegisterTests(type)` directly. No task is filed for that yet; I recorded the follow-up in `work.md`.

I ran no build, tests or audit. The recorded results cover the build, the five suites (50 tests) and the audit. They do not record a combined CI-runner or MTP test run, so CI has to confirm those.

About 17 other test files still declare their own collecting sinks. The card names only these five suites, so I raised no finding.
