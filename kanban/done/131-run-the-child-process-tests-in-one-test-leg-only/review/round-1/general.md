# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3b03dc73b947175017b0a90af2f9f3c6ec55b8b9..c7956a39c05c1fd69ebb8fbc8383ae96bb84efe6
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tools/dev-cli/endpoints/ci-test-suite.cs:91

Violation. The MTP target now fails on the macOS and Windows CI legs because it selects zero tests. Trigger (produced): .github/workflows/workflow.yml sets JARIBU_FILTER_TAG=macos or windows on those legs, and CiTestSuite runs both targets with it. The only registered classes with those tags are RunfileCoverage_Given_ (macos, windows) and TransitiveConsumer_Given_ (windows), and both moved to ci-runner. The one macos tag left in the shared set is TagFilterHitMarker, a fixture in test-runner.silent-no-ops.cs:413 that is not registered at startup. Checked with one targeted command, to settle this suspected bug: the already-built Release host timewarp-jaribu-tests-mtp, run once with JARIBU_FILTER_TAG=windows and once with macos. Each printed 'Filtered out by tag: 208', 'Zero tests ran' and exit 8. Impact: RunMtpRunnerAsync throws 'MTP tests failed!', both OS legs go red, and packages-prune (needs: test) never publishes packages. `dev test --filter-tag` with any tag found only in the moved suites fails the same way. The recorded Results do not cover this case. Fix: ci-runner compiles a superset of the shared tests and already fails when a filter executes no test, so when a tag filter is active (JARIBU_FILTER_TAG or JARIBU_EXCLUDE_TAG non-blank, from the passed environment or inherited) let the MTP target accept exit code 8 only, for example with the Microsoft.Testing.Platform option --ignore-exit-code 8. Keep exit 8 a failure when no filter is set. State the rule in the Design region, and do not tag unrelated tests macos or windows to get past it. Record in Results a run of the MTP target with each OS tag and one unfiltered. Recurrence: a test on the decision (filter active allows 8, no filter does not), or the recorded per-tag run.

### M2 — Severity: suggestion — Status: open

- Location: readme.md:246

Opportunity, documentation drift. Several places still describe the old single compile set. Trigger: ci-runner now has six suites that the MTP runner does not compile. Impact: a reader who runs only `dotnet test` on mtp-runner believes the whole CI set ran. Places: readme.md:246 calls mtp-runner 'the same CI-safe compile set under dotnet test'; agent.md:127 says 'The compile set is ci-safe-tests.props'; tests/timewarp-jaribu/test-plan.md:18 names only the shared list and does not say ci-runner adds six suites. Source comments: mtp-node-identity.cs:12-13 says MtpSink is exercised through the grant for the multi-file project timewarp-jaribu-tests-mtp, which no longer compiles that file; testing-platform-props.transitive-consumer.cs:27 gives 'the MTP runner runs under dotnet-coverage' as the reason for clearing the profiler, but only the CI runfile runs that suite now, and it also relaunches under dotnet-coverage; ci-safe-tests.props:5 says every runner that imports the file 'compiles the same set', which is true only of the shared part. Fix: say that both runners compile ci-safe-tests.props and that ci-runner/Directory.Build.props adds six child-process suites, and correct the source comments. If M1 changes the zero-test rule for the MTP target, update 'A filtered leg that executes no test fails' at readme.md:639 and agent.md:125 to say which target enforces it. Recurrence: none proposed; this is prose.

## Reviewer notes

Reviewed the diff 3b03dc7..c7956a3 outside the kitchen, the task card, the implementer's goal restatement and Results, the RR-runner-tests-03 source finding and its challenge, both runner projects, CiTestSuite, the CI workflow's OS tag filters, and the six moved suites with their tags and includes.

What holds: exactly the six measured suites left the shared list and joined ci-runner. The five coverage partials left the MTP project, and the runfile still gets them through #:include. The helper files that remaining shared tests need (mtp-validation-launcher.cs, slow-tests-report.cs) stay in the MTP project. The ci-runner duplicate-source target still applies. CiLists_Should_IncludeEveryRegisteredSuite reads the ci-runner props, so the moved suites stay covered by that check. No tag was used, as the card requires. The restatement matches the card, so no misread was recorded. The remaining child-process probes, such as mtp-tag-filter, stay in both legs; the card names only six and the Notes say so.

What fails: the move took every registered macos and windows test out of the MTP target, so that target exits 8 on both OS legs (M1). I confirmed it by running the already-built host with each tag. Documentation and some source comments still describe one shared set (M2).

Conclusion: not ready. M1 needs a code fix and M2 a text fix. No build, full test run, audit or hook was run.
