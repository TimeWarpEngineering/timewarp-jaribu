## Session

- Implementation by Codex in the task 136 claim, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T10:48:27Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 7ee42ca9-308e-4faf-8de5-80bc0db99f8c, max-turns 80, artifacts verdict.json — 2026-12-27T10:50:25Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T10:52:41Z

## Goal (implementer restatement)

- Warn about tests on a base class that do not run.
- RR-runner-13: Inherited tests and unpaired `CleanUpOnce` are ignored silently.
- Tests on a base class do not run in the classes that inherit from it. Record the answer in `test-runner.discovery.cs`.
- Also warn about a class that has `CleanUpOnce` but no `SetupOnce`, because its cleanup never runs.
- Report both shapes as near-misses, which `strictSignatures` already turns into errors.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

Round 1 fix pass addressed M1 and M2. The diagnostics Design region lists all near-misses. The runner points there, and the guides, test plan, skill and CLI help explain both warnings. M3 remains marked wontfix.

Confirmed that discovery and diagnostics looked only at public static methods on the selected type. Hook resolution walks the hierarchy, and class cleanup requires SetupOnceInvoked. Reused the resolved hooks so an inherited setup counts and an invalid setup keeps its existing validation error.

## Results

Jaribu now warns when a base class declares tests that do not run on the selected derived class, or when CleanUpOnce has no matching SetupOnce. StrictSignatures reports each as a separate error. Discovery still runs only the selected class's own tests, and inherited lifecycle hooks still pair normally. The CLI help and guides describe both warnings and when they fail the run.

### How to validate

- Build with `./bin/dev build`. Passed during implementation and again after the round 1 documentation and help changes.
- Smoke with `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.cs tests/timewarp-jaribu/single-file-tests/mtp/mtp-review-cleanups.cs` in one sequential call.
  - `core/test-runner.silent-no-ops.cs` passed all 19 tests.
  - `mtp/mtp-review-cleanups.cs` passed all 10 tests.
- Expect one passing derived test and two warnings by default, two error nodes in strict mode, and no warning for a cleanup paired with inherited setup.
- `ganda repo audit --fix` passed with 49 checks, zero failures and two advisories on the fix pass. Three .editorconfig patterns are unmatched and task 135 has a separate live walk.

### Review

- Round 1 (effort 1, roster: general) at 407bead: 0 bugs, 2 suggestions open (M1, M2), 1 nit wontfix (M3, constructed trigger). Runner behavior matches the task; the restatement is not a misread. Files: `review/review-framework.md`, `review/round-1/`.
- Round 2 (effort 1, roster: general) at 5c28f7c: M1 and M2 fixed, 1 new nit wontfix (M4, wording of one comment in `test-runner.hooks.cs`). Files: `review/round-2/`.
- Final counts: 0 open. Suggestions: 2 fixed. Nits: 2 wontfix (M3, M4).
- Disposition: accepted-exceptions.
  - M3: a base test re-declared with `new` on the derived class still warns. No org repo has that setup.
  - M4: the hooks Design region says "near-miss hook" for an invalid hook signature, which the docs now call an invalid hook signature. Comment wording only, so it does not hold the walk.
