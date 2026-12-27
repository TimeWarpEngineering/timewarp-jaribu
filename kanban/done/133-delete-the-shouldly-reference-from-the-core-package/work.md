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
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T10:30:27Z

## Review

- Round 1: Blocked — open M1
- M1 fix — Added direct Shouldly references to both README examples. No test files changed or were named in M1.
- Round 2: Done
## Notes

The core reference remained at line 14. The dependency descriptions moved to README line 18 and architecture line 74. The core source has no Shouldly calls. Tests reference Shouldly directly in `tests/Directory.Build.props`.

## Results

Removed the unused Shouldly dependency from TimeWarp.Jaribu. The README and architecture guide now explain that tests using Shouldly must reference it directly. The runfile and TestingPlatform examples both declare Shouldly 4.3.0. The restored core dependency graph contains no Shouldly package.

### How to validate

- Smoke — Run `./bin/dev build` and inspect the libraries in `source/timewarp-jaribu/obj/project.assets.json`.
- Expect — The build succeeds, Shouldly is absent from the core graph, and tests using their own Shouldly reference pass.

- Smoke — Compare the runfile package directive and the TestingPlatform project XML in the README with `Directory.Packages.props`.
- Expect — Both examples reference the central Shouldly version directly.

### Gate results

- `./bin/dev build` passed on implementation and the M1 fix. A Python check of the restored libraries confirmed that no Shouldly package resolved.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.discovery.cs` passed all 3 tests.
- `ganda repo audit --fix` passed with zero failures. Implementation had 50 passes and one advisory. The M1 pass had 49 passes and two advisories for three unmatched paths and the active task 134 worktree.
- M1 — Python parsed the project XML and checked the runfile directive. Both match the central Shouldly version.

### Review disposition

- Outcome — clean, after 2 rounds at effort 1 with the `general` reviewer.
- Final counts — 0 open, 1 fixed (M1, suggestion), 0 wontfix.
- Record — `review/review-framework.md`, `review/round-1/merged.md`, and `review/round-2/merged.md`.
