# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 96a88b205b44bc879396138d2500c8b0cf073c08..b06daf63a6371dd8f5981d30b613ab4a756d8a6f
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-jaribu/test-runner.cs:113

Opportunity. The Design region still says "The 1.0.0-beta.15 signature (token, no coverage argument) forwards to that overload." Trigger (produced): this change deleted that overload and removed the matching sentence from test-runner.summary.cs, but not this one. Impact: a Design region is an intent source, so it now tells the next reader that a compatibility layer exists and should be kept. Fix: delete that sentence (lines 113-114) and keep the Cobertura file sentence that follows it. Recurrence: search the repository for each deleted member and its description, not only for call sites.

### M2 — Severity: suggestion — Status: open

- Location: readme.md:291

Opportunity, documentation drift. readme.md:291 documents `RunAllTests(string?, bool, bool, ITerminal?, CancellationToken)` as the beta.15 signature that forwards to the coverage overload. The last sentence of skills/tw-jaribu/SKILL.md:62 says the same. Trigger (produced): the overload no longer exists. Impact: a person or agent following either text writes a positional call with the token fifth, which does not compile. Fix: delete the first two sentences of readme.md:291 and keep the `dotnet app.dll` relaunch sentence; delete the last sentence of SKILL.md:62. Recurrence: search the docs and skills for each deleted public member in the same change.

### M3 — Severity: suggestion — Status: open

- Location: agent.md:80

Opportunity, documentation drift. The TestHelpers list still has "TestPassed/TestFailed: Formatted status lines written to the supplied ITerminal". Trigger (produced): this change deleted both methods. Impact: agents that read agent.md are pointed at an API that does not exist. Fix: delete that line. Recurrence: same search of docs for deleted public members as M2.

## Reviewer notes

Reviewed the full source and test diff, the surrounding code, the task card, the restatement and the recorded results.

Deletions: the five-argument RunAllTests, TestPassed, TestFailed, TestCaseIdentity.DiscoverTestCases, the string overload of EnumerateReportedCases, IncludeOnly, NoneTagSelection and the string TagMissMessage are gone, and a repository search finds no remaining code reference. The one RunAllTests call in the tests that passes a token uses the named argument, so it binds to the remaining overload.

Discovery: TestRunner.DiscoverTestCases now holds the body its twin had, with the same null check, argument mapping and run depth. IsHookName covers the same four names as the list it replaced.

Session fixtures: GetAsync stores the instance and its CreationOrder entry under one lock, and TakeDisposeList walks that order under the same lock, so the removed dispose branch was unreachable. The per-session exception reset is kept. In Clear, dropping the exception reset only affects a caller already waiting on a dropped entry. That caller now gets the earlier create failure instead of an orphaned-session error, and it fails either way.

Tests: the two removed tests covered only the deleted helpers. The four Proves attributes now name DiscoverTestCases, which those tests exercise. No check was weakened.

Record: the build, three targeted test files and the audit are recorded as passing, which covers the changed test files. The full suite is left to CI.

Conclusion: the code is correct and in scope. Three suggestions are open for text that still describes the deleted APIs.
