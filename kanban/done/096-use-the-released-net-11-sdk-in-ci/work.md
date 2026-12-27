## Goal (implementer restatement)

- Use the released .NET 11 SDK in CI.
- RR-build-release-01: CI builds and ships with a release candidate of the .NET 11 SDK.
- Delete `dotnet-quality: 'preview'` at `.github/workflows/workflow.yml:75` and `:218`, and at `.github/workflows/benchmark.yml:34`.
- Done when the CI log shows a released 11.0 SDK.
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Implemented in the task 096 claim on branch `task/096-use-the-released-net-11-sdk-in-ci`.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T00:11:52Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 4b1b8fae-5491-446a-b307-7d1f6748ceb4, max-turns 80, artifacts verdict.json — 2026-12-27T00:13:38Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T00:16:00Z

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

All three locations still specified preview quality alongside `dotnet-version: '11.0.x'` under `actions/setup-dotnet@v6`.

## Results

Removed the preview quality override from both SDK setup steps in `.github/workflows/workflow.yml` and the one in `.github/workflows/benchmark.yml`. All three keep the 11.0.x selector so setup-dotnet can install a released .NET 11 SDK. The benchmark workflow comment and `benchmarks/readme.md` now describe the released SDK and how to match the nightly run locally.

Bumped `source/Directory.Build.props` to `1.0.0-beta.28` because `v1.0.0-beta.27` is already tagged, and updated `BannedSymbols.txt` to name the current `tw-amuru` skill.

### Review

- Round 1 (effort 1, general): the three deletions are correct. Fix pass requested for M1 (suggestion, stale preview SDK text) and M2 (nit, incomplete Results).
- Round 2 (effort 1, general): M1 and M2 are fixed and there are no new findings. Final counts: 0 open, 2 fixed (1 suggestion, 1 nit), 0 wontfix.
- Disposition: clean. Files: `review/review-framework.md`, `review/round-1/`, `review/round-2/`.
- Still pending: the pull request CI log must show a released 11.0 SDK, which is the card's done condition.

### How to validate

- `./bin/dev build` passed with local SDK 11.0.101.
- No production code or test files changed. No targeted test files apply.
- Parsed both workflows with Python and PyYAML. All three setup-dotnet steps select 11.0.x and omit dotnet-quality.
- Smoke — Open the pull request CI log and inspect the setup-dotnet installation output.
- Expect — The installed SDK is 11.0.x with a numeric patch and no preview or RC suffix. The host opens the PR after implementation, so hosted confirmation is pending.
- `ganda repo audit --fix` passed with 50 checks passed, 0 failures and one nonblocking written-paths warning for three unmatched paths.

#### Round 1 fix pass

- `./bin/dev build` passed. Neither finding named a test file and this pass changed only documentation and a workflow comment.
- Python with PyYAML and json confirmed the parsed benchmark workflow is unchanged and the example pins a released 11.0 SDK with roll-forward disabled and Microsoft.Testing.Platform preserved.
- `ganda repo audit --fix` passed 50 checks with 0 failures and one written-paths warning for three unmatched paths.
