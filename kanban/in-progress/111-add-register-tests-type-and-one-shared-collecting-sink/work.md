## Session

- Implementation: 01a2b5cd-e72b-7920-a8f1-087681c23eb9 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T04:47:35Z

## Goal (implementer restatement)

- RR-runner-tests-08: Add `RegisterTests(Type)` and one shared collecting sink.
- Let the generic form call the new overload.
- Put one collecting sink and one "run with an isolated registry" helper in a shared test file.
- Each test file that uses them must include that file, so that it still runs alone (task 103).
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Notes

All five named suites still restored registrations with reflection. The silent-no-ops filter partial also used its suite's sink. The MTP project needs an explicit Compile item because it ignores runfile includes.

## Results

Added `TestRunner.RegisterTests(Type)` so callers can restore runtime types without reflection. Generic registration delegates to the same locked duplicate check. Five runner suites now share a collecting sink and a helper that restores the original registration order in a finally block. Tests cover mixed registration forms and restoration after a null type throws.

### How to validate

- Smoke — `./bin/dev build` passed after changing the CA2263 test calls to use a runtime registry entry.
- Run the five files below together with `./bin/dev test` in the order shown. All five passed sequentially.
  - `tests/timewarp-jaribu/single-file-tests/api/test-runner.multi-class-registration.cs` passed (9).
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.cancellation.cs` passed (14).
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.runner-guards.cs` passed (7).
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.cs` passed (16).
  - `tests/timewarp-jaribu/single-file-tests/output/test-runner.diagnostic-terminal.cs` passed (4).
- `test-runner.helpers.cs` and `core/test-runner.silent-no-ops.filters.cs` have no standalone guard. The runfiles include them and CI compiles them in the combined suite.
- Expect one registration when both overloads receive the same type, and the original registry after an exception.
- `ganda repo audit --fix` passed with 50 checks, zero failures and one written-paths advisory for three existing .editorconfig patterns.
