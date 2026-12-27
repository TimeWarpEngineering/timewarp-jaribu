# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 380e4d00fce8e5eef46934b2b4dd55be415aac52..4ad9f514de507b0dc222f2d3b976f2e4d4ad73f8
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tools/dev-cli/endpoints/ci-test-suite.cs:120

Violation, fixed in 1e86421 and unchanged by the merge of master. The MTP target selected zero tests under JARIBU_FILTER_TAG=macos or windows and exited 8, which would have failed the filtered runs. RunMtpRunnerAsync adds --ignore-exit-code 8 only when JARIBU_FILTER_TAG or JARIBU_EXCLUDE_TAG is non-blank, with a passed value taking precedence over an inherited one. Unfiltered runs still fail on exit 8, and the CI runfile still fails an empty selection. After the merge the Windows leg in workflow.yml and the separate macos.yml workflow both depend on this rule, and the Design region names both.

### M2 — Severity: suggestion — Status: fixed

- Location: readme.md:246

Opportunity, documentation drift, fixed in 1e86421 and kept through the merge of master. The documentation and source comments say both runners compile the shared list and only ci-runner/Directory.Build.props adds the six child-process suites. The merged agent.md and readme.md also describe the separate macOS workflow, and they replace master's sentence that either filtered run fails when it executes no tests with the correct rule: the CI runfile enforces it, and MTP may run zero tests under a tag filter.

## Reviewer notes

Reviewed the delta since round 2 (e8c6c14 to 4ad9f51): the merge of master at 6c0ddcb and the kanban-only commits around it. Compared the merge result with both parents outside the kanban folder, read the three conflict resolutions, and read the merged ci-test-suite.cs, macos.yml and the filter step of workflow.yml. Both sides are kept: task 130's independent macOS workflow and this task's runfile-only suites with the filtered MTP exception. The code delta under tools and tests is comments only, no conflict markers remain, and the documentation matches the workflows. The recorded results cover the resolution with a build, two tag-filter test files and an audit. Both earlier findings stay fixed and there are no new findings. PR 119 had no completed test check at review time; the Ubuntu and Windows jobs were still running.
