# Review framework — task 085

**Date:** 2026-12-10
**Host task:** kanban/in-progress/085-adopt-the-shared-dev-cli-dev-test-command/
**Diff scope:** branch `task/085-adopt-the-shared-dev-cli-dev-test-command` vs `master` (ahead 3). Product files: `Directory.Packages.props`, `agent.md`, `source/Directory.Build.props`, `tools/dev-cli/Directory.Build.targets`, `tools/dev-cli/endpoints/ci-dev-test-runner.cs`, `tools/dev-cli/endpoints/ci-test-suite.cs`, deletion of `tools/dev-cli/endpoints/test-command.cs`.
**Plan / brief:** Adopt TimeWarp.Nuru.DevCli 4.0.0-beta.22 `dev test` (timewarp-nuru task 614). Delete this repo's `TestCommand`, compile the shared test content and `JaribuDevTestRunner`, register a runner whose suite is `CiTestSuite` and whose files are `dotnet run --file`, declare only the tag options, and set the package `<Version>` to 1.0.0-beta.22. Do not cut the release.
**Effort:** 2 (general only)
**Reviewer roster:** general
**Session IDs:** review grok `01a25df2-2c38-7fd0-b438-80d0cd7532d9` (ganda session 3114859); implementer claude `8b99e2b4-aaa2-4d7c-b914-dade465ecb37`

## Budget (by-diff)

- Lines changed: 322
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
