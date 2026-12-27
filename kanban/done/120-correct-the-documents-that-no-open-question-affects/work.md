## Session

- Implementation: 01a2b65c-f748-7b70-8e7e-005fd9fff2d8 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T07:31:21Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 9d5f0723-e7e1-492f-a1fd-5da1cc97550f, max-turns 80, artifacts verdict.json — 2026-12-27T07:33:21Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T07:35:18Z

## Goal (implementer restatement)

Correct the documents that no open question affects.

- RR-runner-14: Correct the Design line and the documents. Delete the attribute row. Replace the copied record declarations in the readme with a link to the source files.
- RR-testing-platform-10: Correct the documents and comments. Keep the option table in one place and link to it.
- Correct the misleading `dotnet run -- --filter "Name~Addition"` example because no such option exists.
- Leave the loose comments for task 138.
- RR-build-release-10: Correct each statement.
- Combine the releasing guide edits with open task 088.
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes
Round 1 fixes M1 and M2 use absolute GitHub links so the distributed skill and NuGet README can reach the same references outside the checkout.

The adapter project now grants internals to five test assemblies. Refer to the conditional project entries so the comment stays accurate when that list changes. Task 088's beta.23 example has advanced to beta.28 in `source/Directory.Build.props`.

## Results

Use the supported method filter in the README and link to one adapter option table and the runner record definitions. Correct the runner and adapter comments, package description and CI guidance. The release guide incorporates task 088 and explains when the beta version advances, which build runs the tests and how the release job selects and publishes CI packages.

### Review disposition

- Disposition: `clean` after 2 rounds, effort 1, roster `general`.
- Final counts: bug 1 fixed (M1), suggestion 1 fixed (M2), 0 open, 0 wontfix.
- Artifacts: `review/review-framework.md`, `review/round-1/`, `review/round-2/`.

### How to validate

- Smoke — Follow the README and skill links to the adapter table and compare the option names with `JaribuCommandLineOptions`. Follow both README record links.
- Expect — All ten option names match and both record links open the current definitions. The method example uses `--filter-method Addition`. Verified with a local Python check and inspection.
- Smoke — Compare the release guide with `workflow.yml` and `workflow-command.cs`.
- Expect — CI runs tests before Ubuntu rebuilds for packaging. The release job verifies and pushes the downloaded packages. Confirmed by inspection.
- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs tests/timewarp-jaribu/single-file-tests/mtp/mtp-review-cleanups.cs` ran both files sequentially.
  - `mtp-node-identity.cs` passed.
  - `mtp-review-cleanups.cs` passed.
- `ganda repo audit --fix` passed 50 checks with no failures. The written-paths advisory lists three unchanged patterns in `.editorconfig` on lines 11, 14 and 19.
- Fix pass M1 and M2 — `./bin/dev build` passed. No test files changed or were named by the findings.
- Smoke — Check the four URLs against the GitHub master path and resolve each target in the checkout.
- Expect — Both adapter links match the heading anchor and each record file declares the linked type. All four passed a local Python check.
- Fix pass `ganda repo audit --fix` passed all 50 checks with the same written-paths warning.
