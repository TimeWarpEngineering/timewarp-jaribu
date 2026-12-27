# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 380e4d00fce8e5eef46934b2b4dd55be415aac52..4ad9f514de507b0dc222f2d3b976f2e4d4ad73f8
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/endpoints/ci-test-suite.cs:120

Violation, fixed in 1e86421 and unchanged by the merge of master. The MTP target selected zero tests under JARIBU_FILTER_TAG=macos or windows and exited 8, which would have failed the filtered runs. RunMtpRunnerAsync adds --ignore-exit-code 8 only when JARIBU_FILTER_TAG or JARIBU_EXCLUDE_TAG is non-blank, with a passed value taking precedence over an inherited one. Unfiltered runs still fail on exit 8, and the CI runfile still fails an empty selection. After the merge the Windows leg in workflow.yml and the separate macos.yml workflow both depend on this rule, and the Design region names both.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: readme.md:246

Opportunity, documentation drift, fixed in 1e86421 and kept through the merge of master. The documentation and source comments say both runners compile the shared list and only ci-runner/Directory.Build.props adds the six child-process suites. The merged agent.md and readme.md also describe the separate macOS workflow, and they replace master's sentence that either filtered run fails when it executes no tests with the correct rule: the CI runfile enforces it, and MTP may run zero tests under a tag filter.

## Reviewer summary

Round 3 found no new problems. M1 and M2 stay fixed, and the disposition is clean.

The change since round 2 is the merge of master (6c0ddcb), which brought in task 130's separate macOS workflow, plus kanban-only commits. The conflicts were in agent.md, readme.md and the Design comments of ci-test-suite.cs. The resolution keeps both sides: Ubuntu runs unfiltered, Windows filters to its own tag, and macos.yml runs daily or on demand without blocking publishing. No executable code under tools or tests changed since round 2, only comments. No conflict markers remain.

The M1 fix still matters after the merge. The Windows leg and the separate macOS workflow both set a tag that no shared test carries, so the MTP target still needs to accept exit code 8 under a filter. It still does, and unfiltered runs still fail when no test runs.

The implementer's goal restatement matches the task, so there is no misread to record. I ran no build, tests, audit or hooks, and no targeted command. I relied on the recorded results, which cover the merge with a build, two tag-filter test files and an audit. I added a round 3 line to work.md and left it unstaged.

Remaining risks: CI on PR #119 (https://github.com/TimeWarpEngineering/timewarp-jaribu/pull/119) was still running on Ubuntu and Windows when I checked, so the PR is not yet proven green. That run is on 6c0ddcb; the later commit 4ad9f51 changes only work.md. The macOS workflow does not run on pull requests, so its first real check is the next daily or manual run. Master has moved on by three kanban-only commits, which merge without conflict.
