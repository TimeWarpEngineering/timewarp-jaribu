# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3b03dc73b947175017b0a90af2f9f3c6ec55b8b9..c7956a39c05c1fd69ebb8fbc8383ae96bb84efe6
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tools/dev-cli/endpoints/ci-test-suite.cs:91

Violation. The MTP target now fails on the macOS and Windows CI legs because it selects zero tests. Trigger (produced): .github/workflows/workflow.yml sets JARIBU_FILTER_TAG=macos or windows on those legs, and CiTestSuite runs both targets with it. The only registered classes with those tags are RunfileCoverage_Given_ (macos, windows) and TransitiveConsumer_Given_ (windows), and both moved to ci-runner. The one macos tag left in the shared set is TagFilterHitMarker, a fixture in test-runner.silent-no-ops.cs:413 that is not registered at startup. Checked with one targeted command, to settle this suspected bug: the already-built Release host timewarp-jaribu-tests-mtp, run once with JARIBU_FILTER_TAG=windows and once with macos. Each printed 'Filtered out by tag: 208', 'Zero tests ran' and exit 8. Impact: RunMtpRunnerAsync throws 'MTP tests failed!', both OS legs go red, and packages-prune (needs: test) never publishes packages. `dev test --filter-tag` with any tag found only in the moved suites fails the same way. The recorded Results do not cover this case. Fix: ci-runner compiles a superset of the shared tests and already fails when a filter executes no test, so when a tag filter is active (JARIBU_FILTER_TAG or JARIBU_EXCLUDE_TAG non-blank, from the passed environment or inherited) let the MTP target accept exit code 8 only, for example with the Microsoft.Testing.Platform option --ignore-exit-code 8. Keep exit 8 a failure when no filter is set. State the rule in the Design region, and do not tag unrelated tests macos or windows to get past it. Record in Results a run of the MTP target with each OS tag and one unfiltered. Recurrence: a test on the decision (filter active allows 8, no filter does not), or the recorded per-tag run.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: readme.md:246

Opportunity, documentation drift. Several places still describe the old single compile set. Trigger: ci-runner now has six suites that the MTP runner does not compile. Impact: a reader who runs only `dotnet test` on mtp-runner believes the whole CI set ran. Places: readme.md:246 calls mtp-runner 'the same CI-safe compile set under dotnet test'; agent.md:127 says 'The compile set is ci-safe-tests.props'; tests/timewarp-jaribu/test-plan.md:18 names only the shared list and does not say ci-runner adds six suites. Source comments: mtp-node-identity.cs:12-13 says MtpSink is exercised through the grant for the multi-file project timewarp-jaribu-tests-mtp, which no longer compiles that file; testing-platform-props.transitive-consumer.cs:27 gives 'the MTP runner runs under dotnet-coverage' as the reason for clearing the profiler, but only the CI runfile runs that suite now, and it also relaunches under dotnet-coverage; ci-safe-tests.props:5 says every runner that imports the file 'compiles the same set', which is true only of the shared part. Fix: say that both runners compile ci-safe-tests.props and that ci-runner/Directory.Build.props adds six child-process suites, and correct the source comments. If M1 changes the zero-test rule for the MTP target, update 'A filtered leg that executes no test fails' at readme.md:639 and agent.md:125 to say which target enforces it. Recurrence: none proposed; this is prose.

## Reviewer summary

The six suites moved as the card asked, but the change will turn the macOS and Windows CI legs red.

Every registered test tagged `macos` or `windows` was in the six moved suites. The shared list that the MTP target compiles now has none. With `JARIBU_FILTER_TAG` set to either tag, `dotnet test` on the MTP project selects zero tests and exits 8, and `CiTestSuite` throws "MTP tests failed!".

I confirmed this with one targeted command: I ran the implementer's already-built Release MTP host once per tag. Both runs printed "Filtered out by tag: 208", "Zero tests ran" and exit 8. The recorded Results do not mention this filtered case; they leave the full two-leg run to CI.

A second, smaller finding is that `readme.md`, `agent.md`, `test-plan.md` and three source comments still describe one shared compile set or name the wrong runner.

The rest of the move is sound. The six entries and five coverage partials are in the right places, no class tag was used, and the list-check test reads both lists. The implementer's goal restatement matches the task, so there is no misread to record. I did not run the build, the full tests, the audit or the hooks. I added a short review note to `work.md`, left unstaged. No PR is open for this branch yet.

## Reviewer detail

fix pass needed for open findings M1, M2
