## Goal (implementer restatement)

- Delete the Shouldly reference from the core package.
- RR-runner-11: Evidence gap: core depends on Shouldly and never uses it.
- Yes. The core package drops its reference to Shouldly.
- Delete `timewarp-jaribu.csproj:14`.
- Correct `readme.md:19` and `documentation/architecture.md:76`.
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Implementation: 01a2b708-51f9-7190-9d1d-a21488a82c2c (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T10:27:14Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 9154a3b7-1145-4a6b-8929-c93b3298a1ee, max-turns 80, artifacts verdict.json — 2026-12-27T10:28:47Z

## Review

- Round 1: Blocked — open M1

## Notes

The core reference remained at line 14. The dependency descriptions moved to README line 18 and architecture line 74. The core source has no Shouldly calls. Tests reference Shouldly directly in `tests/Directory.Build.props`.

## Results

Removed the unused Shouldly dependency from TimeWarp.Jaribu. The README and architecture guide now explain that tests using Shouldly must reference it directly. The restored core dependency graph contains no Shouldly package.

### How to validate

- Smoke — Run `./bin/dev build` and inspect the libraries in `source/timewarp-jaribu/obj/project.assets.json`.
- Expect — The build succeeds, Shouldly is absent from the core graph, and tests using their own Shouldly reference pass.

### Gate results

- `./bin/dev build` passed. A Python check of the restored libraries confirmed that no Shouldly package resolved.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.discovery.cs` passed all 3 tests.
- `ganda repo audit --fix` passed 50 checks with no failures and one advisory for three unmatched patterns in the unchanged `.editorconfig`.
