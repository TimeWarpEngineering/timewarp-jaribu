## Goal (implementer restatement)

Delete test-platform adapter code that has no effect or no user.

- RR-testing-platform-03. Delete the SDK 10 warning fallback, HostDropsOutputDeviceWarnings, WarningDisplayName, the Skipped-node branch, and the harness filter.
- Tighten the test to expect one warning line and zero skipped nodes.
- RR-testing-platform-05. Delete EnableJaribuRunner, both conditional blocks, the opt-in project in the sandbox test, and the readme section.
- Keep one rule in the targets file. Without a direct reference, IsTestingPlatformApplication is false.
- RR-testing-platform-07. Delete TreeNodeFilterCapability and the escaping of / in mtp-tree-filter.cs.
- Build the case predicate once above the branch. The session stack belongs to T20.
- Check each place against the review snapshot b64f65aa9 before changing it. Change only what this card names. Stop before a release.

## Session

2026-12-27. Implementing task 113 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T06:00:43Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session b21eb02d-7a18-412c-b56e-114acda0bc30, max-turns 120, artifacts verdict.json — 2026-12-27T06:02:15Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T06:05:01Z

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

Compared the adapter with b64f65aa9. The current JaribuTestFramework already sets CasePredicate once on the TestRunOptions shared by discovery and execution. The other items were still present. The only project setting EnableJaribuRunner in the repository was the sandbox fixture. Left the session stack unchanged.

## Results

Jaribu now reports signature warnings through the output device alone. The validation harness compares every reported node. Removed the unused EnableJaribuRunner opt-in and its sandbox project, the private tree-filter capability marker, and slash escaping in filter paths. Direct package references still create test applications and transitive consumers stay libraries. The Jaribu skill and agent guide now describe the same warning behavior.

### How to validate

- Smoke with `./bin/dev build`. Passed.
- Run `./bin/dev test tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs tests/timewarp-jaribu/single-file-tests/mtp/mtp-validation-harness.cs tests/timewarp-jaribu/single-file-tests/mtp/testing-platform-props.transitive-consumer.cs` in one call. All three files passed.
  - `mtp-node-identity.cs` passed 9 tests. Expect one near-miss warning, zero skipped nodes, and the requested tree-filter selection.
  - `mtp-validation-harness.cs` passed 6 tests. Expect the reported nodes to match the tables without exceptions for signature warnings.
  - `testing-platform-props.transitive-consumer.cs` passed 1 test. Expect IsTestingPlatformApplication to be false on the library and true on the direct consumer.
- `ganda repo audit --fix` passed 49 checks with 0 failures and 2 warnings. The report noted three unmatched written paths and a live walk on task 105.

Round 1 M1 documentation fix

- `./bin/dev build` passed. No test files changed or were named by M1.
- Checked `agent.md` and `skills/tw-jaribu/SKILL.md` for the obsolete fallback and SDK claim. Neither remains. Expect both guides to describe warnings from `dotnet test` and failures in strict mode.
- `ganda repo audit --fix` passed 49 checks with 0 failures and the same 2 warnings about unmatched paths and task 105.

### Review disposition

- Disposition: clean. Two rounds, one general reviewer, effort 2 in round 1 and effort 1 in round 2.
- Findings: 0 open, 1 fixed (M1, suggestion), 0 wontfix.
- Records: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.
