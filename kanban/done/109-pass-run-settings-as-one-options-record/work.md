## Session

- Implementation by Codex on 2026-12-27 after task 108.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T04:51:21Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 71f45e5d-473b-44ac-834f-d3c61b3059f6, max-turns 120, artifacts verdict.json — 2026-12-27T04:53:21Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T05:00:35Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T05:06:32Z
- Conflict: ci found origin/master (3e98b3132) conflicting in tests/timewarp-jaribu/single-file-tests/api/test-runner.multi-class-registration.cs, tests/timewarp-jaribu/single-file-tests/core/test-runner.runner-guards.cs, tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.cs, tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.filters.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T05:03:53Z

## Goal (implementer restatement)

- Pass run settings as one options record.
- **RR-runner-07:** One run options record instead of 13 positional settings.
- Add `TestRunOptions` with one include list and one exclude list. Resolve the tags once, at the outermost call.
- Callers found by the review: timewarp-ganda (`filterTag`, `allowEmpty`), timewarp-nuru (`allowEmpty`), and this repository. They change when they update the package.
- **Where:** `test-runner.summary.cs:31-40`, `:85-95`, `:164-173`, `:283-293`; `test-runner.class-entry.cs:9-21`, `:40-53`; `test-runner.class-run.cs:58-71`; `test-runner.discovery.cs:23-31`; `test-case-identity.cs:147-155`
- **Fix:** one `TestRunOptions` record with a single include list and a single exclude list. Resolve it once at the outermost entry point and pass the resolved `TagSelection` down. Breaking the named arguments is allowed. The callers found are ganda (`filterTag`, `allowEmpty`), nuru (`allowEmpty`), and this repository.
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
- Round 3: Done
## Notes

- Checked the named entry points after task 108. The class core resolved tags on every invocation and the summary resolved them again. TestCaseIdentity.EnumerateReportedCases already takes TagSelection.
- CancellationToken remains the last method parameter. The type and sink remain required inputs for the applicable overloads.
- Ganda and Nuru migrate when they update the package. Replace filterTag with IncludeTags = [tag] and allowEmpty with AllowEmpty. No release on this task.

## Results

Discovery, sink runs and terminal runs now accept `TestRunOptions`. Each runner call resolves its include and exclude lists once. All registered classes and the grand total use the same selection, even for a lazy sequence. This breaks calls that passed individual settings. The platform adapter, repository callers and examples now use the record.

### How to validate

- Smoke with the focused runfiles below. The two-class terminal test counts enumerations of both sequences.
- Expect one read per sequence, a successful grand total, and identical discovered and executed case IDs for the same filters.
- `./bin/dev build` passed after correcting TWA0023 by naming the two nested options properties after their types.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/api/test-runner.multi-class-registration.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.edges.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.exit-and-helpers.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.filter-parity.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.input-identity.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.runner-guards.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.setup-once.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.skip-exceptions.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.tag-filter.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.tag-filtering.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.tautology.cs tests/timewarp-jaribu/single-file-tests/output/test-runner.diagnostic-terminal.cs tests/timewarp-jaribu/single-file-tests/output/test-runner.reporting-cleanup.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs` passed all 15 files in sequence.
- `tests/timewarp-jaribu/single-file-tests/api/test-runner.multi-class-registration.cs` passed (49.7s)
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.edges.cs` passed (10.6s)
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.exit-and-helpers.cs` passed (10.8s)
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.filter-parity.cs` passed (11.0s)
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.input-identity.cs` passed (11.2s)
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.runner-guards.cs` passed (12.6s)
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.setup-once.cs` passed (11.6s)
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.cs` passed (12.0s)
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.skip-exceptions.cs` passed (14.9s)
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.tag-filter.cs` passed (53.3s)
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.tag-filtering.cs` passed (13.4s)
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.tautology.cs` passed (59.8s)
- `tests/timewarp-jaribu/single-file-tests/output/test-runner.diagnostic-terminal.cs` passed (10.5s)
- `tests/timewarp-jaribu/single-file-tests/output/test-runner.reporting-cleanup.cs` passed (10.4s)
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs` passed (155.1s)
- `tests/timewarp-jaribu/coverage-muxer-host/coverage-muxer-host.cs` has no `#if !JARIBU_MULTI` guard. CI runs it through its host.
- `tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs` has no `#if !JARIBU_MULTI` guard. CI runs it through its host.
- `tests/timewarp-jaribu/single-file-tests/core/fixtures/runfile-coverage-probe.cs` has no `#if !JARIBU_MULTI` guard. CI runs it through its host.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.deterministic.cs` has no `#if !JARIBU_MULTI` guard. CI runs it through its host.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.manifest.cs` has no `#if !JARIBU_MULTI` guard. CI runs it through its host.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.filters.cs` has no `#if !JARIBU_MULTI` guard. CI runs it through its host.
- A shell expansion while recording results started a duplicate focused run. I stopped it and used the completed run above.
- `ganda repo audit --fix` passed after condensing the README examples to fit the line cap. 50 passed, 0 failed. The written-paths warning covers three unmatched patterns in the existing .editorconfig (_Imports.cs, *.g.cs and **/bench-probe.g.cs).

#### Round 1 fixes

- M1 and M3. Both messages name TestRunOptions.AllowEmpty via nameof. The design notes now describe the options properties and the single tag selection shared by all classes and the grand total.
- Smoke with the adapter and terminal runfiles below (M2). Expect the CLI tag filters to select the requested nodes, the empty class to suggest --allow-empty, and both empty-run messages to name TestRunOptions.AllowEmpty.
- `./bin/dev build` passed after combining two assertions to stay within the TWA0038 file limit.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/mtp/mtp-tag-filter.cs tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs tests/timewarp-jaribu/single-file-tests/output/test-runner.diagnostic-terminal.cs` passed all three files in sequence.
- `tests/timewarp-jaribu/single-file-tests/mtp/mtp-tag-filter.cs` passed (52.5s)
- `tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs` passed (214.6s)
- `tests/timewarp-jaribu/single-file-tests/output/test-runner.diagnostic-terminal.cs` passed (10.0s)
- `ganda repo audit --fix` passed 50 checks with no failures and the existing written-paths warning for three unmatched paths.

#### CI conflict resolution

- Integrated origin/master (69c7385) to preserve task 111's shared sink, isolated registry and null registration test alongside task 109's options record.
- Smoke with the focused command below. Expect registration state to be restored, strict signatures and filters to retain their behavior, and both tag sequences to be read once.
- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/api/test-runner.multi-class-registration.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.runner-guards.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.cs tests/timewarp-jaribu/single-file-tests/output/test-runner.diagnostic-terminal.cs` passed all four runfiles in sequence.
- `tests/timewarp-jaribu/single-file-tests/api/test-runner.multi-class-registration.cs` passed.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.runner-guards.cs` passed.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.cs` passed.
- `tests/timewarp-jaribu/single-file-tests/output/test-runner.diagnostic-terminal.cs` passed.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.filters.cs` has no standalone guard. The silent-no-ops runfile included it and passed.
- `ganda repo audit --fix` passed 50 checks with zero failures and one existing written-paths warning for three unmatched paths.

### Review

- Round 1 (effort 2, roster `general`) reviewed 28e24dc. Open: M1 bug, M2 suggestion, M3 nit. All three were fixed in 7412677.
- Round 2 (effort 1, roster `general`) reviewed 8c97701. M1, M2 and M3 are fixed. One new nit, M4, is wontfix: three Design comments outside the fix delta still use the old setting names.
- Round 3 (effort 1, roster `general`) reviewed 99cff76, the merge of origin/master (69c7385). No new findings. M4 stays wontfix.
- Disposition: `accepted-exceptions`. Final counts: 0 open, 3 fixed (1 bug, 1 suggestion, 1 nit), 1 wontfix (nit).
- The goal restatement matches the task. No misread.
- Files: `review/review-framework.md`, `review/round-1/`, `review/round-2/`, `review/round-3/` and `review/disposition.md`.
