## Session

- Implementation on 2026-12-27 in the task 130 claim.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T09:51:20Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session a7b95aaf-4c13-4e44-a1af-acef31462cf7, max-turns 80, artifacts verdict.json — 2026-12-27T09:53:02Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T09:58:05Z

## Goal (implementer restatement)

- Publish without waiting for macOS.
- Packages are published without waiting for macOS, and its result is reported separately.
- RR-build-release-04 — A missing macOS runner blocks publishing.
- Run the macOS leg after publishing or on a schedule, with its own result.
- The ubuntu and Windows legs still block publishing.
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

- M1 — Correct the descriptions of the publishing gates and the independent macOS schedule.
- M2 — Add workflow_dispatch to macos.yml for on-demand branch testing.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

The current test matrix still included macOS and packages-prune still needed the whole matrix. Release promotion also looks up successful workflow.yml runs by commit. A separate workflow keeps a queued or failed macOS run out of both decisions.

The initial write of this goal failed because the shell glob included the new filename. I saved it with the explicit path after the workflow edits and build.

## Results

Ubuntu and Windows must both pass before CI publishes the package artifact. The macOS tests run daily at 06:17 UTC or on demand in macos.yml and report their own result and coverage. Release promotion still selects successful workflow.yml runs.

### How to validate

- `./bin/dev build` passed.
- Only comments changed in DevCli. No test files changed or were named in the findings. No standalone test applies.
- Python with PyYAML passed checks for both workflows, including the two required runners, unchanged publishing and release jobs, and scheduled macOS filtering and coverage. The fix pass also verified that manual dispatch is the only change to macos.yml.
- Smoke — Inspect the next qualifying master push in GitHub Actions. After merge, manually dispatch macos.yml for a selected branch.
- Expect — Both Ubuntu and Windows must succeed before packages-prune runs. The independent macOS run tests the macos tag and uploads coverage on success without packing or publishing.
- `ganda repo audit --fix` passed 50 checks with zero failures. The written-paths advisory covers three existing .editorconfig patterns at lines 11, 14 and 19.

### Review

- Round 1, effort 1, roster general: 0 bugs, 2 suggestions open (M1 stale macOS CI wording, M2 no manual trigger in macos.yml). The fix pass corrected all four descriptions and added manual dispatch. See `review/round-1/`.
- Round 2, effort 1, roster general: M1 and M2 fixed, no new findings. Final counts: 0 open, 2 fixed, 0 wontfix. Disposition: clean. See `review/round-2/`.
