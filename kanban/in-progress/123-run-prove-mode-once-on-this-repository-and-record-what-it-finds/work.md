## Session

- Verify fix pass, 2026-12-27. Integrated origin/master at 25a5607, including tasks 121 and 122.

- Implementer, task 123, 2026-12-27. Starting at 7fd0abc.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T09:12:29Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T09:29:21Z
- Conflict: verify found origin/master (671d51dd2) conflicting in source/timewarp-jaribu-testing-platform/jaribu-test-framework.cs, source/timewarp-jaribu/test-runner.class-run.cs, source/timewarp-jaribu/test-runner.summary.cs, tests/timewarp-jaribu/single-file-tests/core/test-runner.edges.cs, tests/timewarp-jaribu/single-file-tests/core/test-runner.filter-parity.cs, tests/timewarp-jaribu/single-file-tests/core/test-runner.tag-filter.cs, tests/timewarp-jaribu/single-file-tests/core/test-runner.telemetry.cs, tests/timewarp-jaribu/single-file-tests/output/test-runner.reporting-cleanup.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T09:12:36Z
- Review oracle round 1: reviewer, Claude Code, model claude-opus-5-6, effort 3, axis general, Done, 2026-12-27.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session fd0a029d-2aee-4db3-8160-ee4e13a7bcf9, max-turns 200, artifacts verdict.json, disposition.md — 2026-12-27T09:31:35Z

## Goal (implementer restatement)

- Run prove mode once on this repository and record what it finds.
- Delete it if it finds no weak test worth fixing.
- RR-tautology-07: Nothing runs prove mode. Run it in a gate or delete it.
- Read the results with its known faults in mind.
- The first tests may be told to instrument a project that already is (RR-tautology-03).
- A claim on an interface member always looks unproven (RR-tautology-04).
- A test that asserts nothing counts as proved (RR-tautology-02).
- Task 039 also listed six tests that fail only in prove mode.
- Sort each unproven test into a weak test worth fixing or a fault of the tool. That list settles Q2.
- Run it in a scheduled or pre-release job on this repository’s suite, then ganda’s, after fixing RR-tautology-01 to 05 and addressing the six failures, or delete it.
- Delete it means remove prove mode, the instrumenter, and [Proves], and keep the analyzer.
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.
- Resolve each conflict so both changes stand, and run the tests that cover those files. Commit the merge.

## Prove trial and Q2

On 7fd0abc with SDK 11.0.101 I ran `JaribuInstrument=true JARIBU_PROVE=1 dotnet run --file tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs` once. Exit 1. The outer summary had 267 cases, 262 passed and five failed. Its final report had 209 proved, one unproven, 25 zero-coverage, 28 known child-process cases and four failures before proof. Nested fixture and telemetry output is excluded from these counts.

| Unproven case | Claim | Classification |
|---|---|---|
| `TestRunner_.SkipExceptions_Given_.RuntimeSkip_Should_EndTheBodyAndReportTheReason[1]` | `TimeWarp.Jaribu.TestRunner.Skip` (129 covered, 0 proven) | Tool fault. The true input explicitly enables proof in the nested runner. Its baseline calls `TautologyProbe.Push(null)` through `TautologyExecutor.AttemptAsync`. That replaces the ambient scope, and `IsBroken` reads only the current scope. The outer break never reaches Skip. Input [0] uses the same assertions with the nested mode off and proves the claim (150 covered, 1 proven). The test checks two skipped nodes, exact reasons, cleanup count, no failures and no exceptions. |

The four manifest failures were `RootManifestOutsideWorkingDirectory`, `ConfigDirectoryManifest`, `NestedManifest` and `RootManifestWithoutTheTool`. Sandboxed launches inherited instrumentation. The child build logs show MSB6003 starting sh in the weave target, and the missing-tool case never got the expected install message. The fifth failure, `Session_Should_ShareOneFixtureAcrossClassesUntilClose`, saw six events instead of four in the child process, consistent with repeated attempts. It was scored as known. Task 039’s registration failure did not recur. All five failing cases passed in ordinary mode after removal.

There was no request to instrument an already woven assembly and no unproven interface claim. Zero-coverage cases exercise child processes, reflection or code outside the woven library, including the adapter and dev tools. A break can fail a test that never asserts anything, so the 209 proofs cannot certify assertion quality. No weak test worth fixing emerged. Q2 resolves to deletion under RR-tautology-07. The static analyzer still checks assertion patterns and uses KnownTautology.

## Results

The repository trial found one unproven case caused by nested instrumentation and no actionable weak test. Removed prove mode, its per-test instrumentation and strict claim options, the packaged weaver, [Proves], and the associated runner and MTP reporting. Kept the build-time analyzer, its fixture checks, [KnownTautology], and ordinary runfile coverage. This removes public APIs and command-line options. Consumers using them must remove those references before upgrading.

The audit upgraded package pins and broke CLI compilation. The CLI now uses Amuru’s file target and numeric run ID, with a local WithFile adapter for the Nuru.DevCli beta.31 runner. Shared imports moved to CLI global usings and test build settings to resolve TW0007.

Tag filters still omit unmatched tests and report the filtered count in the runner and MTP. Discovery and execution share task 122’s class plan. Each selected case runs directly without the retired proof wrapper.

### Review disposition

- One round, effort 3, roster `general`. Reviewed e448d3a against merge base 25a5607.
- Final counts: 0 bugs, 0 suggestions, 1 nit (`wontfix`), 0 open.
- Disposition: `accepted-exceptions`. M1: the runner no longer reads `[KnownTautology]`, so a null reason is no longer reported as an Error node, while `documentation/architecture.md` still states that rule for every attribute. Constructed trigger. No test here passes null.
- Files: `review/review-framework.md`, `review/round-1/merged.md`, `review/disposition.md`.

### How to validate

- Smoke — On the updated branch run the build and named test files below. To reproduce the original trial use the command above on 7fd0abc.
- Expect — The ordinary runner reports skips and failures without replaying tests. The analyzer fixture detects JARIBU1001 through JARIBU1004 and leaves the negative cases clean.
- `dotnet run --file tools/dev-cli/dev.cs -- self-install` passed.
- `./bin/dev build` passed.
- `./bin/dev test <files…>` passed all 31 files below in one sequential call with the updated pins.
  - `tests/timewarp-jaribu/single-file-tests/api/test-runner.multi-class-registration.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/api/test-runner.structured-results.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.cancellation.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.case-display.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.cleanup-outcome.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.discovery.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.edges.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.exit-and-helpers.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.filter-parity.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.input-identity.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.parameterized.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.runner-guards.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.session-fixture.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.setup-once.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.skip-exceptions.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.tag-filter.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.tag-filtering.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.tautology.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.telemetry.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.timeout-policy.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/mtp/mtp-review-cleanups.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/output/terminal-sink.tabular-output.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/output/test-runner.diagnostic-terminal.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/output/test-runner.reporting-cleanup.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/release-gate.decisions.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/slow-tests.report.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.durations.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/mtp/mtp-validation-harness.cs` passed.
- `tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs` has no standalone guard. CI compiles it in the combined suite.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.deterministic.cs` has no standalone guard. CI compiles it in the combined suite.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.static.cs` has no standalone guard. CI compiles it in the combined suite.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.session-fixture.concurrency.cs` has no standalone guard. CI compiles it in the combined suite.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.session-fixture.failure.cs` has no standalone guard. CI compiles it in the combined suite.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.session-fixture.lifecycle.cs` has no standalone guard. CI compiles it in the combined suite.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.filters.cs` has no standalone guard. CI compiles it in the combined suite.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.telemetry.fixtures.cs` has no standalone guard. CI compiles it in the combined suite.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.timeout-policy.fixtures.cs` has no standalone guard. CI compiles it in the combined suite.
- `ganda repo audit --fix --verbose` passed after the compatibility fixes. 50 checks passed, zero failed. The written-paths advisory covers three existing .editorconfig patterns for _Imports.cs, *.g.cs and **/bench-probe.g.cs.

#### Verify fix pass

- Smoke — Run the following files together after building. Check filtered counts, omitted spans and cancellation during SetupOnce.
- Expect — Tag misses produce no test nodes or spans. Cancelled setup retains all input rows.
- `./bin/dev build` passed on 671d51d and again after integrating 25a5607.
- `./bin/dev test <files…>` passed all 11 files on the first resolution and all 12 below on the final resolution, which added cancellation coverage.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.cancellation.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.edges.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.filter-parity.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.input-identity.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.runner-guards.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.setup-once.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.tag-filter.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.telemetry.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/mtp/mtp-tag-filter.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/mtp/mtp-validation-harness.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/output/test-runner.reporting-cleanup.cs` passed.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.cancellation.fixtures.cs` has no standalone guard. CI compiles it in the combined suite.
- `ganda repo audit --fix` passed 50 checks with zero failures and one written-paths warning for three unmatched paths.

## Review

- Round 1: Done
