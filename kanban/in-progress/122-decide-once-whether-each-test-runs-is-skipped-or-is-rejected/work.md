## Session

- Implementation by Codex on 2026-12-27 in the task 122 claim.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T08:54:02Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session f56a3a47-a3e6-4578-8731-8e5c644c1f1f, max-turns 200, artifacts verdict.json — 2026-12-27T08:56:07Z

## Goal (implementer restatement)

- Decide once whether each test runs, is skipped, or is rejected.
- RR-runner-05. One planned-case list instead of five copies of run, skip, or reject.
- A test that a tag filter removes is left out of the results.
- One function returns the plan for a class as a closed set of cases, Execute(case), Skip(case, reason), or Reject(case, rejection).
- Discovery projects the plan to cases. The run switches over it.
- Remove the three reporting branches in class-run.cs, the checks at the top of RunTestWithSinkAsync, SelectCases, and the duplicate loop.
- Check that each place still looks as described before changing it. Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2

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

### Review

- Round 1, effort 3, roster `general`: no bugs, two open suggestions (M1 multi-row SetupOnce cancellation has no test, M2 the recorded test run leaves out the setup-once and input-identity files). Disposition is pending the fix pass. The framework is `review/review-framework.md` and the round is under `review/round-1/`.
