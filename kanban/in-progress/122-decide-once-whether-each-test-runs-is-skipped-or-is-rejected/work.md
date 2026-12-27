## Session

- Implementation by Codex on 2026-12-27 in the task 122 claim.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T08:54:02Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session f56a3a47-a3e6-4578-8731-8e5c644c1f1f, max-turns 200, artifacts verdict.json — 2026-12-27T08:56:07Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T08:59:22Z

## Goal (implementer restatement)

- Decide once whether each test runs, is skipped, or is rejected.
- RR-runner-05. One planned-case list instead of five copies of run, skip, or reject.
- A test that a tag filter removes is left out of the results.
- One function returns the plan for a class as a closed set of cases, Execute(case), Skip(case, reason), or Reject(case, rejection).
- Discovery projects the plan to cases. The run switches over it.
- Remove the three reporting branches in class-run.cs, the checks at the top of RunTestWithSinkAsync, SelectCases, and the duplicate loop.
- Check that each place still looks as described before changing it. Change only what this card names. Stop before a release.
- M1. Verify cancellation during SetupOnce reports both input rows of the first discovered method, no later method, zero body runs and one CleanUpOnce.
- M2. Run cancellation, setup-once and input-identity together and record their results.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

Tasks 109 and 121 are in done. The current selection loop moved up in test-filter.cs after tag misses were removed. The runner still repeats selection and reporting in class-run, method-run, discovery and test-case-identity.

## Results

Discovery and execution now use one ordered class plan. Each selected case carries its execution decision, skip reason, or rejection. Tag misses are counted once per method and omitted from results. Rejected attributes remain visible across tag misses, and invalid hooks report errors for the same rows discovery lists. Case predicates now run during planning, before any test body starts.

### How to validate

Smoke — Run the build, the three files in one ordered test command, and the repository audit.

- `./bin/dev build` passed after correcting nullable assertions and unused fixture parameters in the new tests.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.{filter-parity,runner-guards,cancellation}.cs` passed all three files.
  - `test-runner.filter-parity.cs` passed 7 tests, including mixed outcomes and invalid hook signatures.
  - `test-runner.runner-guards.cs` passed 7 tests covering rejected attributes and runner safeguards.
  - `test-runner.cancellation.cs` passed 15 tests covering cancellation and cleanup.
- `ganda repo audit --fix` passed 50 checks with zero failures and one written-paths advisory for three unmatched paths.

Expect — Discovery and the sink agree on ordered UIDs. A mixed class selects each candidate once, runs only the selected input, keeps the skip reason and timeout error, and counts one excluded method. With a bad hook the four listed cases are errors and the rejected timeout keeps its own message.

#### Round 1 fix pass

Smoke — Run the three files together in the order below.

- `./bin/dev build` passed after removing an inline comment flagged by TWA0053.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.{cancellation,setup-once,input-identity}.cs` passed all three files.
  - `test-runner.cancellation.cs` passed the expanded SetupOnce cancellation test and the other cancellation cases.
  - `test-runner.cancellation.fixtures.cs` has no standalone guard. The cancellation runfile includes it and CI runs it in the multi-file suite.
  - `test-runner.setup-once.cs` passed lazy setup, failure reporting, parameterized inputs and cleanup.
  - `test-runner.input-identity.cs` passed all four tests covering row selection, identity and invalid hooks.
- `ganda repo audit --fix` passed 50 checks with zero failures and one written-paths warning for three unmatched paths.

Expect — Both methods have two inputs. Cancelling SetupOnce reports exactly the first two discovered UIDs as Cancelled, skips the other method entirely, runs no bodies and calls CleanUpOnce once.

### Review

- Round 1, effort 3, roster `general`: no bugs, two open suggestions (M1 multi-row SetupOnce cancellation has no test, M2 the recorded test run leaves out the setup-once and input-identity files). The fix pass addressed M1 and M2 as recorded above. The framework is `review/review-framework.md` and the round is under `review/round-1/`.
- Round 2, effort 1, roster `general`, fix delta only: M1 and M2 are fixed and there are no new findings. The round is under `review/round-2/`.
- Final counts: 0 bugs, 2 suggestions fixed, 0 nits, 0 open, 0 wontfix. Disposition: `clean`.
