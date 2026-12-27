## Session

- Implementation by Codex in the task 136 claim, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T10:48:27Z

## Goal (implementer restatement)

- Warn about tests on a base class that do not run.
- RR-runner-13: Inherited tests and unpaired `CleanUpOnce` are ignored silently.
- Tests on a base class do not run in the classes that inherit from it. Record the answer in `test-runner.discovery.cs`.
- Also warn about a class that has `CleanUpOnce` but no `SetupOnce`, because its cleanup never runs.
- Report both shapes as near-misses, which `strictSignatures` already turns into errors.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Notes

Confirmed that discovery and diagnostics looked only at public static methods on the selected type. Hook resolution walks the hierarchy, and class cleanup requires SetupOnceInvoked. Reused the resolved hooks so an inherited setup counts and an invalid setup keeps its existing validation error.

## Results

Jaribu now warns when a base class declares tests that do not run on the selected derived class, or when CleanUpOnce has no matching SetupOnce. StrictSignatures reports each as a separate error. Discovery still runs only the selected class's own tests, and inherited lifecycle hooks still pair normally.

### How to validate

- Build with `./bin/dev build`. Passed after fixing IDE0305 in the new test.
- Smoke with `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.cs`. All 19 tests passed.
- Expect one passing derived test and two warnings by default, two error nodes in strict mode, and no warning for a cleanup paired with inherited setup.
- `ganda repo audit --fix` passed with 50 checks, zero failures and one advisory about three unmatched .editorconfig patterns.
