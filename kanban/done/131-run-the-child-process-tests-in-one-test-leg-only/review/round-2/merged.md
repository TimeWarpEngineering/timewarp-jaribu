# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c7956a39c05c1fd69ebb8fbc8383ae96bb84efe6..e8c6c14031685323f0099bdb4593acdb9267c8f7
- Round: 2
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

Violation, fixed in 1e86421. The MTP target selected zero tests under JARIBU_FILTER_TAG=macos or windows and exited 8, which would have failed both OS legs. RunMtpRunnerAsync now adds --ignore-exit-code 8 only when JARIBU_FILTER_TAG or JARIBU_EXCLUDE_TAG is non-blank, with a passed value taking precedence over an inherited one. Unfiltered runs still fail on exit 8, and the CI runfile still fails an empty selection. The rule is in the Design region. Results record the host run once per OS tag and once unfiltered. One targeted command checked the path CiTestSuite uses, because the record covered only the direct host and dotnet test sets its own exit code: JARIBU_FILTER_TAG=windows dotnet test --project tests/timewarp-jaribu/multi-file-runners/mtp-runner/timewarp-jaribu-tests-mtp.csproj --configuration Release --no-build with a temporary results directory, the coverage arguments and --ignore-exit-code 8. It reported 208 filtered out, total 0, and exit 0.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: readme.md:246

Opportunity, documentation drift, fixed in 1e86421. readme.md, agent.md, test-plan.md and ci-safe-tests.props now say both runners compile the shared list and only ci-runner/Directory.Build.props adds the six child-process suites. The comments in mtp-node-identity.cs and testing-platform-props.transitive-consumer.cs name the CI runfile instead of the MTP runner. The empty-selection sentences in readme.md and agent.md now say the CI runfile enforces the rule and the MTP target may run zero tests under a tag filter.

## Reviewer summary

Both round 1 findings are fixed, there are no new findings, and the disposition is clean.

**M1 (macOS and Windows CI legs would fail):** `CiTestSuite` now passes `--ignore-exit-code 8` to the MTP target only when a non-blank include or exclude tag is set. The tag can come from the passed environment or be inherited. Unfiltered runs still fail when no test runs. The CI runfile runs first, compiles a superset of the shared tests, and still fails an empty selection, so a mistyped tag is caught there.

The fix pass had checked only the test host directly, not `dotnet test`, which is what `CiTestSuite` calls. I ran one targeted command to check that path: `dotnet test --no-build` on the MTP project with `JARIBU_FILTER_TAG=windows`, the coverage arguments and `--ignore-exit-code 8`. It filtered out 208 tests, ran zero, wrote the coverage file and exited 0.

**M2 (outdated descriptions of the compile set):** `readme.md`, `agent.md`, `test-plan.md` and the three source comments now describe the shared list plus the six suites that only ci-runner adds. The empty-selection rule is stated correctly.

The implementer's goal restatement matches the task, so there is no misread to record. I did not run the build, the full tests, the audit or the hooks. I added the round 2 result and disposition to `work.md` and left it unstaged.

**Remaining risk:** the filtered legs have been checked only on Linux, so the first real macOS and Windows proof is the pull request's CI. The branch is also 15 commits behind master.
