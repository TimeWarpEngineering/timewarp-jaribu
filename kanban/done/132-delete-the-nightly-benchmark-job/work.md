## Session

- 2026-12-27, Codex implementer on task 132.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T10:11:44Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 28f71763-80b9-40a7-aa70-ffa1a30c1658, max-turns 80, artifacts verdict.json — 2026-12-27T10:12:50Z

## Goal (implementer restatement)

- Delete the nightly benchmark job.
- RR-benchmarks-05: Replace the nightly benchmark job with a pull-request build of the benchmark projects.
- Build the in-process project, and any host project that stays, in the pull-request workflow.
- Delete `.github/workflows/benchmark.yml` and its SDK script, after task 104 builds the benchmarks on pull requests.
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Done

## Notes

Task 104 is done. The projects remain outside `timewarp-jaribu.slnx`. The Ubuntu pull-request step in `workflow.yml` builds the in-process generator first and then every other tracked benchmark project. The SDK pinning script lives entirely inside `benchmark.yml`.

## Results

Removed the nightly benchmark workflow and its inline SDK pinning script. Task 104 already compiles all five benchmark projects on pull requests. The benchmark guide now describes that check and explains how to match the SDK from a local report.

### How to validate

- `./bin/dev build` passed.
- No targeted tests applied. Only CI and documentation changed.
- Smoke — Inspect the Ubuntu pull-request step in `.github/workflows/workflow.yml` and run `git ls-files 'benchmarks/*.csproj'`. Expect the in-process build first, followed by Fixie, Jaribu MTP, TUnit and xUnit. Confirmed all five targets and verified the workflow is unchanged.
- Smoke — Search the workflows and benchmark guide for `benchmark.yml`, `nightly`, `Pin the benchmark SDK` and `benchmark-verdict`. Expect no matches. Passed.
- `ganda repo audit --fix` passed with 50 checks passed, zero failures and one advisory for three unmatched patterns in the unchanged `.editorconfig`.

### Review disposition

- Round 1, effort 1, roster `general`. Reviewed commit `dcb5a3cdc7c9c312583ca0402213ce70e7960b79`.
- Findings: 0 bug, 0 suggestion, 0 nit. Disposition: `clean`.
- The implementer restatement matches the task. No misread.
- Files: `review/review-framework.md`, `review/round-1/` (written by the host).
