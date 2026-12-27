## Goal (implementer restatement)

Delete build, release, and style settings that are redundant or do nothing.

- RR-build-release-02. Delete the `--clean` option and its helper from `build-command.cs`.
- Delete the clean step, its step numbering, and the unused `RepoCleanService` field and constructor parameter from `workflow-command.cs`. Keep the service registration because `dev clean` uses it.
- RR-build-release-05. Compare each replacement before deleting release code.
- Replace the repository root fallback with `RepoRoot.TryFind`.
- Delete the NuGet index pre-check in favor of the shared version check.
- Use DevCli's `TagAssertion.Validate` for tag comparison.
- Use `BlobReader.ReadSerializedString()` for string decoding.
- Delete `--api-key` and "a key means release". Decide from the event name alone.
- RR-build-release-08. Delete the naming block that IDE1006 turns off, the unused analyzer keys, and the repeated keys.
- RR-build-release-09. Shorten `verify-samples` and keep the command.
- Delete `RepositoryName`, `BenchmarksDirectory`, and `ToolsDirectory` from `msbuild/repository.props`.
- Pin `dotnet-coverage` at the version of the matching library.
- Check each place against snapshot b64f65aa9. Change only what this card names. Stop before a release.
- M1. Remove the clean step from both workflow descriptions, document the shared NuGet check and quote the tag refusal exactly.

## Session

2026-12-27. The empty finding sections on the card refer to the tables in task 094's build-release boundary report.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T06:31:59Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session c41c6706-406a-4632-8596-bf09b5b82c1c, max-turns 120, artifacts verdict.json — 2026-12-27T06:34:09Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T06:35:54Z

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

- DevCli 4.0.0-beta.28 compares the tag ordinally to `v` plus the evaluated version. Its mode detector selects release only for the release event when no explicit mode is supplied.
- The shared NuGet service treats a missing ID (404) as unpublished. Other HTTP errors and malformed indexes fail the version check. Removed tests for the deleted local tag and HTTP rules.
- The .NET reader handles serialized strings including null and compressed lengths. The attribute prolog check, null fallback and malformed assembly handling remain.
- Kept the last effective value of all seven duplicate keys. Removed the inactive naming block and left IDE1006 unchanged.
- No samples are configured. The shortened route keeps the nonzero result required by tasks 036-003 and 052. It no longer discovers future sample projects automatically.

## Results

Removed the ineffective clean steps from Release builds and CI. Only a release event selects package promotion, and the workflow uses DevCli for tag and version checks and .NET for attribute decoding. Removed inactive and duplicate style settings and unused paths, shortened the samples command, and pinned dotnet-coverage to 18.12.0.

Round 1 M1 addressed. The release guide and agent.md now omit the removed clean step. The guide documents how DevCli handles HTTP 404 and quotes its tag mismatch message.

Review disposition: clean after 2 rounds (effort 1 in round 2, general reviewer). Final counts are 0 open, 1 fixed (M1, suggestion) and 0 wontfix. The rounds are under `review/round-1/` and `review/round-2/`, and the budget is in `review/review-framework.md`.

### How to validate

- Smoke — `dotnet run --file tools/dev-cli/dev.cs -- self-install` succeeded. Inspect `./bin/dev --capabilities` and run `./bin/dev verify-samples`.
- Expect — confirmed build offers only verbose, workflow offers only pack, clean remains registered, and verify-samples reports no configured samples and exits 1.
- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/release-gate.decisions.cs tests/timewarp-jaribu/single-file-tests/mtp/mtp-review-cleanups.cs` passed both files in one invocation.
  - `core/release-gate.decisions.cs` passed 3 of 3.
  - `mtp/mtp-review-cleanups.cs` passed 10 of 10.
- `ganda repo audit --fix` passed 50 checks with zero failures. The written-paths advisory lists unchanged patterns `_Imports.cs`, `*.g.cs`, and `**/bench-probe.g.cs` in .editorconfig.

#### Round 1 fix

- Smoke — compare the two workflow descriptions with `workflow-command.cs` and the release guide with DevCli's version and tag checks.
- Expect — CI builds without cleaning first. HTTP 404 allows first publication, other lookup failures stop promotion, and the refusal includes the expected tag and props path.
- `./bin/dev build` passed. No test files changed or were named in M1.
- `ganda repo audit --fix` passed all 50 checks with the same written-paths warning.
