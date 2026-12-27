## Session

- Codex implementation in the task 104 claim on 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T03:10:59Z
- Review oracle round 1: general, effort 1 (grok), session not reported, 2026-12-27. Disposition clean.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2b57b-d349-7a00-a2fc-3fcfba39914e, max-turns 80, artifacts verdict.json — 2026-12-27T03:20:49Z

## Goal (implementer restatement)

- Compile the benchmarks and standalone test files on every pull request.
- RR-x-02. CI does not compile the benchmarks, standalone test files, or `run-tests.cs`.
- Check dependencies 095 and 103 and the decision that `dev framework-compare` is deleted.
- On the ubuntu leg, build the benchmark projects and each test file that has a shebang line.
- Let the step find the files itself, so that a new one cannot be left out.
- If Q4 deletes the comparison, only the in-process benchmark project remains.
- Measure the time for the test files. If it is too slow, build only the changed files on a pull request and all of them on a schedule.
- Delete what is not needed first (RR-runner-tests-04, RR-benchmarks-06). Then compile the rest on the ubuntu leg.
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Done

## Notes

Tasks 095 and 103 landed. The solution omits the benchmarks and the CI suite runs the combined runner and MTP project. Task 103 removed `run-tests.cs`. Task 127 still owns comparison removal, so this step builds all five current projects. The in-process project generates the workloads first. Git discovery automatically drops the other hosts when 127 removes them.

The five preceding successful PR workflows took about 8–16 minutes (`gh run list --workflow workflow.yml --event pull_request --limit 5`). The local test compilation took 6 minutes 13 seconds. With a 45-minute job limit, keep every file on each PR and print the elapsed time so hosted performance is visible.

## Results

Ubuntu pull requests now compile the benchmark projects and every tracked C# file under tests that starts with a shebang. The step runs before the main pipeline so a classifier skip cannot hide a broken standalone build. It leaves test execution, packaging and releases unchanged.

### How to validate

- `./bin/dev build` passed. No test files or production code changed.
- Smoke by running the “Compile benchmarks and standalone tests” step from workflow.yml with `pwsh -NoProfile -File <extracted-step.ps1>`. Expect five Release benchmark builds and 38 file builds, including the CI runner, with no test execution. Passed locally on SDK 11.0.101 with a warm cache in 5 minutes 10.5 seconds for the test files. The logged paths matched `git grep -l '^#!' -- 'tests/*.cs'` exactly.
- Parsed the workflow as YAML and tested its PowerShell block with simulated paths and compiler failures. Expect paths containing spaces to stay intact, non-shebang files to be skipped and either loop to stop on exit 42. All passed.
- `ganda repo audit --fix` passed after converting the initial Bash step to the repository’s default PowerShell shell. 49 passed, 0 failed. Notices covered task 102’s active walk and three existing unmatched .editorconfig patterns.

### Review disposition

- Round 1. Roster: general. Effort: 1.
- Counts: bug 0 open / 0 fixed / 0 wontfix; suggestion 0; nit 0. No findings.
- Disposition: clean. The implementer restatement matches the task. No misread.
- Paths: `review/review-framework.md`. Round output is `review/round-1/` (host-rendered).
