# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c7956a39c05c1fd69ebb8fbc8383ae96bb84efe6..e8c6c14031685323f0099bdb4593acdb9267c8f7
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tools/dev-cli/endpoints/ci-test-suite.cs:120

Violation, fixed in 1e86421. The MTP target selected zero tests under JARIBU_FILTER_TAG=macos or windows and exited 8, which would have failed both OS legs. RunMtpRunnerAsync now adds --ignore-exit-code 8 only when JARIBU_FILTER_TAG or JARIBU_EXCLUDE_TAG is non-blank, with a passed value taking precedence over an inherited one. Unfiltered runs still fail on exit 8, and the CI runfile still fails an empty selection. The rule is in the Design region. Results record the host run once per OS tag and once unfiltered. One targeted command checked the path CiTestSuite uses, because the record covered only the direct host and dotnet test sets its own exit code: JARIBU_FILTER_TAG=windows dotnet test --project tests/timewarp-jaribu/multi-file-runners/mtp-runner/timewarp-jaribu-tests-mtp.csproj --configuration Release --no-build with a temporary results directory, the coverage arguments and --ignore-exit-code 8. It reported 208 filtered out, total 0, and exit 0.

### M2 — Severity: suggestion — Status: fixed

- Location: readme.md:246

Opportunity, documentation drift, fixed in 1e86421. readme.md, agent.md, test-plan.md and ci-safe-tests.props now say both runners compile the shared list and only ci-runner/Directory.Build.props adds the six child-process suites. The comments in mtp-node-identity.cs and testing-platform-props.transitive-consumer.cs name the CI runfile instead of the MTP runner. The empty-selection sentences in readme.md and agent.md now say the CI runfile enforces the rule and the MTP target may run zero tests under a tag filter.

## Reviewer notes

Reviewed the fix delta since round 1 (commit 1e86421, plus the kanban-only commit e8c6c14) against M1, M2, the task and the goal restatement. In ci-test-suite.cs I checked the tag test, the precedence of passed over inherited values, blank handling against the workflow's blank ubuntu value, and the order of the two targets. Exit 8 is ignored only when a tag filter is set, and the CI runfile, which compiles a superset of the shared tests, still fails an empty selection first. One targeted dotnet test run with the windows tag confirmed exit 0 through the command path CiTestSuite uses, with the coverage file still written. The documentation and source comments match the project files. The recorded results cover the change. Both earlier findings are fixed, and the delta adds no new defect.
