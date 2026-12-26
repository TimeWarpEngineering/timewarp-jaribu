# Disposition

- Snapshot: b64f65aa9 (identity in `scope.md`). The commits since then on `master` change only `kanban/`.
- Written by: claude-opus-5-6 / 6d460cd4-5fbd-40ab-aab9-8f4c896e12f2. This session wrote every row below.
- Independence: this session neither raised nor challenged a finding. It runs the same model that raised all of
  them, claude-opus-5-6. The verdicts rest on challenges by two other models, grok-4.7 and gpt-6.3-astra.
- Input: the host's `Verified` receipts in `state.md`, both challenge rounds, and `synthesis.md`. This session read
  the source only for the three revised findings. Nothing was built or run.

## Result

| Verdict | Count | Meaning here |
|---------|------:|--------------|
| Accept | 63 | The finding and its fix stand |
| Revise | 3 | The corrected text below replaces the original |
| Escalate | 12 | The facts stand, but the owner decides what to do |
| Reject | 0 | No challenge refuted a finding |

- **Not double-checked:** 0. All 78 open findings have a receipt.
- **Correction not confirmed:** 0 by the host's count. RR-build-release-02's correction was upheld in round 2. Round 2
  changed the wording of RR-runner-02 and RR-tautology-05 once more, and the two-round limit means no other challenger
  checked that last wording. This session compared both with the source and found that they match.
- **Unverified:** 0.
- **Coverage:** partial. `assets/` was skipped, and two files were sampled (`coverage.md`).

The challenger often did not repeat counts, timings, or searches of other repositories. A row says so where a task
would rest on one.

## Escalated findings

Every escalation has the reason `human`: it reverses a recorded decision, or no source records one. No debate or
ballot was set up, and the review does not wait for the answers. `recommendations.md` should list each as a conditional
task under the question it depends on.

## Questions for the owner

| Question | Finding | Asks | Recommended | Also affects |
|----------|---------|------|-------------|--------------|
| Q1 | RR-x-01 | Should tests that a tag filter removes be left out of the results, instead of being reported as skipped? | Yes | RR-testing-platform-04, RR-run-artifacts-02, RR-run-artifacts-05, RR-runner-05, RR-runner-tests-01 |
| Q2 | RR-tautology-07 | Should prove mode be run in a gate, or be deleted with the instrumenter and `[Proves]`? | Run it once on this repository; delete it if it finds nothing worth fixing | RR-tautology-01 to 05, 08, 09, 10; RR-testing-platform-06, 08; RR-build-release-03 |
| Q3 | RR-tautology-02 | If prove mode stays, must a test fail on a wrong returned value to count as proved, or is it enough that it calls the member? | None. The cheap choice is to keep the check and rename the result | RR-tautology-02 only |
| Q4 | RR-benchmarks-06 | Does anyone still need the comparison with other test frameworks, or should it be deleted? | Delete it | RR-benchmarks-02, 04, 07, 08, 09, 10, 11; RR-x-02 |
| Q5 | RR-run-artifacts-05 | Should the durations file be written only when `JARIBU_DURATIONS_PATH` is set? | Yes | RR-benchmarks-03, RR-run-artifacts-09, RR-run-artifacts-10 |
| Q6 | RR-build-release-04 | Should packages be published without waiting for the macOS leg? | Yes; report that leg separately | None |
| Q7 | RR-runner-tests-03 | After the child-process tests are reduced, should the rest run in only one of the two test legs? | Yes | RR-runner-tests-06 |
| Q8 | RR-benchmarks-05 | Should the nightly benchmark job be deleted once pull requests build the benchmark projects? | Yes | RR-benchmarks-11 |
| Q9 | RR-runner-11 | Should the core package drop its unused Shouldly reference? | Yes | RR-runner-14 |
| Q10 | RR-run-artifacts-08 | Should the telemetry exporter and Amuru stay dependencies of the core package, or move to a separate package? | None | None |
| Q11 | RR-runner-tests-10 | Should a test body be able to read the run's cancellation token? | Yes | RR-runner-tests-11 |
| Q12 | RR-runner-13 | Should tests declared on a base class run in the classes that inherit from it? | None | None |

Q1, Q2, and Q4 matter most, because about twenty other findings change or disappear with them.

## Revised findings

### RR-runner-02

**Violation. A run cancelled during `SetupOnce` reports no result for the interrupted tests, and its stats say success.**

- **Cause:** `EnsureSetupOnceAsync` reports the cancel (`test-runner.hooks.cs:387`), and the method run then returns an
  empty list (`test-runner.method-run.cs:69-73`). Nothing counts as failed, so `Success` is true
  (`test-run-stats.cs:19`). `RunAllTests` still exits 1 (`test-runner.summary.cs:147-149`).
- **Fix:** report the method's selected cases as Cancelled through `ReportCasesFailedDueToHookAsync`. `Cancelled` already
  counts as failing, so `Success` becomes false. Do not add a `Cancelled` field.
- **Keep** the separate token checks. They cover a cancel before any case is selected or between methods, which this
  fix does not reach.
- **Not covered by RR-runner-01:** the shared invoke helper does not repair this early return.
- **Test:** extend `SetupOnce_Should_SkipBodiesAndStillCleanUpOnce` (`test-runner.cancellation.cs:176-193`) with a
  collecting sink. Assert the Cancelled results and `Success == false`.
- **Sources:** `challenge/round-1/grok-4.7-reviewer-grok.md#RR-runner-02`; `challenge/round-2/rr-runner-02.md`.

### RR-tautology-05

**Violation. A test cancelled during prove mode is reported as Passed, or as Failed in strict mode when a claim is
unproven.**

- **During a break:** `Cancelled` counts as failing (`test-run-stats.cs:25-30`), so the cancelled break looks like a
  successful one (`tautology-executor.cs:177`).
- **During a restore:** the claim is recorded as "restore failed" (`:189-192`).
- **Between claims:** the loop stops and records nothing (`:166-168`). The report says "Proved N claim(s)" when nothing
  is unproven, and "Unproven" otherwise. Claims that could not be resolved are on the unproven list from the start
  (`:162`).
- **Result shown:** the first passing attempt, or the most recent successful restore. It is never Cancelled.
- **Fix:** return the Cancelled result as soon as an attempt is cancelled. When the loop stops because of the token,
  create a Cancelled result.
- **Test:** cancel during a break, during a restore, and between claims. Include an earlier successful restore and an
  unresolved claim.
- **Sources:** `challenge/round-1/grok-4.7-reviewer-grok.md#RR-tautology-05`; `challenge/round-2/rr-tautology-05.md`.

### RR-build-release-02

**Violation. `dev build --clean` and the CI clean step do not clean the Release output that is then built.**

- **Cause:** both call `dotnet clean` without a configuration, which means Debug (`build-command.cs:53-66`;
  `workflow-command.cs:137-147`). The boundary review saw Release output survive. A fresh CI checkout has nothing to
  clean, so there the step only wastes time.
- **Fix:** delete the `--clean` option with its helper, and the workflow's clean step with its step numbering. Delete the
  unused `RepoCleanService` field and constructor parameter (`workflow-command.cs:74`, `:81`, `:87`).
- **Keep** the service registration at `tools/dev-cli/dev.cs:42`. `dev clean` uses it, and already removes every `bin`
  and `obj` folder.
- **Sources:** `challenge/round-1/grok-4.7-reviewer-grok.md#RR-build-release-02`; `challenge/round-2/rr-build-release-02.md`.

## Verdicts

Paths without a folder are in the boundary's own folder; the `findings.md` row gives the full path. Round 1 is
`challenge/round-1/grok-4.7-reviewer-grok.md` under the finding's ID, and round 2 is `challenge/round-2/<id>.md`.
Q numbers refer to **Questions for the owner**. "Moot" means that the answer named would remove the code.

### Runner

| ID | Verdict | Challenge | Rationale |
|----|---------|-----------|-----------|
| RR-runner-01 | Accept | round 1 Uphold | `Invoke` returns before the timeout source exists (`test-runner.single-test.cs:254`, `:280`; `test-runner.cancellation.cs:97`), so a synchronous overrun passes. One helper owns invoke and wait, for the body, the hooks, and `CreateAsync`. Carries the missing test from RR-runner-tests-05. |
| RR-runner-02 | Revise | round 1 Revise; round 2 Revise | See **Revised findings**. The early return is at `test-runner.method-run.cs:69-73`. Both challenge rounds reject the added `Cancelled` field. |
| RR-runner-03 | Accept | round 1 Uphold | Constructed trigger. `session-fixture.end.cs:152-182` starts every dispose before it waits for any. Small separate fix; does not block other work. |
| RR-runner-04 | Accept | round 1 Uphold | Constructed trigger. A null task becomes Passed (`test-runner.single-test.cs:309-312`), while per-test hooks throw for the same mistake (`test-runner.hooks.cs:45`). Fixed in the RR-runner-01 helper. |
| RR-runner-05 | Accept | round 1 Uphold | Tag miss, skip, and reject are decided separately in the method run, the class run, and case enumeration (`test-runner.method-run.cs:43-67`). No wrong result was found today. Do it after Q1, which may remove one of the three. |
| RR-runner-06 | Accept | round 1 Uphold | Accepted with the fix in `synthesis.md`, **Session object**, which is what the challenger tested, not the boundary file's handle. A handle inside a test cannot see a dispose while the suite holds the session (`session-fixture.end.cs:77-80`). Carries RR-runner-tests-07. |
| RR-runner-07 | Accept | round 1 Uphold | `RunAllTests` passes each setting separately (`test-runner.summary.cs:85-95`). One `TestRunOptions` record comes before RR-x-04, whose parser builds it. |
| RR-runner-08 | Accept | round 1 Uphold | `FailureMark.StateFor` and `FoldCleanupFailure` map the same marks differently (`test-runner.timeout.cs:125-137`; `test-runner.hooks.cs:137-158`). Use the closed outcome of the RR-runner-01 helper, mapped once. |
| RR-runner-09 | Accept | round 1 Uphold | `TestSkipped` only prints (`test-helpers.cs:39-43`) and the test then passes. Add the runtime skip, then delete the helper. The seven call sites are in timewarp-amuru; the challenger did not reopen them. |
| RR-runner-10 | Accept | round 1 Uphold | The challenger found no caller for the listed members outside their own cluster (`test-runner.summary.cs:69-82`; `test-case-identity.cs:117-122`). Breaking changes are allowed, so delete them. |
| RR-runner-11 | Escalate | round 1 Uphold | `human`, Q9. No file in the library uses Shouldly (`timewarp-jaribu.csproj:14`). Only documents call it a gift to consumers, and documents are not intent. Recommended: delete the reference. |
| RR-runner-12 | Accept | round 1 Uphold | Accepted as a measurement only. That the decoder in `input-row-order.cs:35-144` never changes the order is a hypothesis nobody has tested. Delete it only if the comparison finds no difference. |
| RR-runner-13 | Escalate | round 1 Uphold | `human`, Q12. Constructed triggers. No source says whether tests on a base class should run (`test-runner.discovery.cs:13-20`). The second shape, a `CleanUpOnce` with no `SetupOnce`, needs only a warning and does not wait for the answer. |
| RR-runner-14 | Accept | round 1 Uphold | Documentation drift. Correct the text (`timewarp-jaribu.csproj:5`, `readme.md`, the skill), never the runner. |

### Testing platform

| ID | Verdict | Challenge | Rationale |
|----|---------|-----------|-----------|
| RR-testing-platform-01 | Accept | round 1 Uphold | The two files lack the opt-out properties, and `mtp-review-cleanups.cs` lacks the `ReleaseGate` include. The challenger read this but did not rebuild them. Compile them first to confirm the errors. |
| RR-testing-platform-02 | Accept | round 1 Uphold | The child process inherits `JARIBU_FILTER_TAG` and has no timeout (`mtp-node-identity.cs:428-440`). One child launcher clears both filter variables and sets a deadline. |
| RR-testing-platform-03 | Accept | round 1 Uphold | The package targets only `net11.0`, and SDK 10 cannot build that. The one unshown case, running a built DLL with SDK 10, has no known user. |
| RR-testing-platform-04 | Accept | round 1 Uphold | Every node is Skipped, so the platform reports success (`jaribu-test-framework.cs:239`). If Q1 is "omit", that change fixes this too. The separate Error node is needed only if Q1 is "keep". Do not do both. |
| RR-testing-platform-05 | Accept | round 1 Uphold | Task 056 added the switch, and no org project uses it. The challenger confirmed that inside this repository only. Delete it. |
| RR-testing-platform-06 | Accept | round 1 Uphold | The lines go out as `TextOutputDeviceData` (`jaribu-test-framework.cs:331-333`), which `dotnet test` drops. Mostly moot if Q2 deletes prove mode; the challenger notes that the send path remains for coverage lines. |
| RR-testing-platform-07 | Accept | round 1 Uphold | The capability is not what sends the filter, and the encoded names never contain `/` (`jaribu-capabilities.cs:31-38`; `mtp-tree-filter.cs:55-61`). The session stack goes with RR-runner-06. |
| RR-testing-platform-08 | Accept | round 1 Uphold | Accepted with the public-API limit from `synthesis.md`, **Settled here**. The cost is a hypothesis; the two readers and static caches are fact. Do it after Q2, which decides whether core keeps a reader. |
| RR-testing-platform-09 | Accept | round 1 Uphold | Three copies of the launcher, and each call rebuilds (`mtp-node-identity.cs:428-440`). Share one launcher and one build, then measure. The count of 30 was not recounted. Comes before Q7. |
| RR-testing-platform-10 | Accept | round 1 Uphold | Documentation drift. The option is `filter-tag` (`jaribu-command-line-options.cs:25`). Correct the documents. Misplaced comments belong to RR-x-03. |

### Tautology

| ID | Verdict | Challenge | Rationale |
|----|---------|-----------|-----------|
| RR-tautology-01 | Accept | round 1 Uphold | The reader looks at the test method and never at its state machine (`tautology-location.cs:85-114`), so an async test gets line 0. Moot if Q2 deletes prove mode; then only the adapter's reader matters. |
| RR-tautology-02 | Escalate | round 1 Uphold | `human`, Q3. The fact is settled: a call with no assertion scores as proved (`tautology-executor.cs:171-196`, `:215`). What "proved" should mean is the owner's choice, and only matters if prove mode stays. |
| RR-tautology-03 | Accept | round 1 Uphold | `AnyInstrumented` sees only assemblies already loaded (`tautology-probe.cs:147-164`), so early tests get the wrong reason. Moot if Q2 deletes prove mode. |
| RR-tautology-04 | Accept | round 1 Uphold | An interface member has no body to break, yet the claim is accepted and then called unproven (`tautology-claim.cs:56-65`; `tautology-executor.cs:177-180`). Moot if Q2 deletes prove mode. |
| RR-tautology-05 | Revise | round 1 Revise; round 2 Revise | See **Revised findings**. Moot if Q2 deletes prove mode. |
| RR-tautology-06 | Accept | round 1 Uphold | Constructed trigger. The documented package reference brings the analyzer into a production project (`tautology-analyzer.cs:310`). Holds whatever Q2 decides, because the analyzer stays. |
| RR-tautology-07 | Escalate | round 1 Uphold | `human`, Q2. No workflow turns prove mode on, and it costs 1,892 lines and a Mono.Cecil download for consumers. Recommended: run it once on this repository, then delete it if it finds nothing worth fixing. |
| RR-tautology-08 | Accept | round 1 Uphold | The fixture lacks the shapes that once broke the instrumenter (`instrumenter.cs:16`). Add them only if prove mode stays. |
| RR-tautology-09 | Accept | round 1 Uphold | The later `missingClaim` branches cannot run (`tautology-executor.cs:141-158`, `:204`, `:216`), and `IsActive` has no caller. If Q2 deletes prove mode, the whole file goes instead. |
| RR-tautology-10 | Accept | round 1 Uphold | Documentation drift. The analyzer stays silent for any production call (`tautology-analyzer.cs:114-116`), which the text does not say. Write it after Q2. |

### Run artifacts

| ID | Verdict | Challenge | Rationale |
|----|---------|-----------|-----------|
| RR-run-artifacts-01 | Accept | round 1 Uphold | An unmatched column reads as 0, and a group with count 0 is dropped (`slow-tests-signoz.cs:443-449`, `:163-166`). SigNoz's real column names were not rechecked. Save a live response first; it confirms the finding and becomes the fixture. |
| RR-run-artifacts-02 | Accept | round 1 Uphold | The exporter uses the default queue (`jaribu-telemetry.export.cs:123-127`), and filtered tests fill it with spans. The larger queue is needed even if Q1 is "omit". |
| RR-run-artifacts-03 | Accept | round 1 Uphold | Every run uses the same `jaribu-fake-dotnet` folder and recreates it (`test-runner.runfile-coverage.fake-dotnet.cs:22-25`). Two worktrees testing at once collide. Use one folder per process. |
| RR-run-artifacts-04 | Accept | round 1 Uphold | Constructed trigger for `-c Release` (`runfile-coverage.static.cs:258-266`). The unneeded property at `ci-test-suite.cs:77` can go now. `benchmark-measure.cs:194` was not checked; leave it. |
| RR-run-artifacts-05 | Escalate | round 1 Uphold | `human`, Q5. Every run writes a file (`jaribu-durations.cs:38-60`), and no reader of the default path was found. Task 076 asked for this, so an agent should not reverse it. Recommended: write only on request. |
| RR-run-artifacts-06 | Accept | round 1 Uphold | The service name is fixed unless a variable overrides it (`jaribu-telemetry.export.cs:117-121`). Do it with RR-run-artifacts-01, or the repaired report mixes repositories. |
| RR-run-artifacts-07 | Accept | round 1 Uphold | The relaunch check is private (`runfile-coverage.cs:170-200`), so callers copy it. Add one public call. The copies are in timewarp-nuru; the challenger did not reopen them. |
| RR-run-artifacts-08 | Escalate | round 1 Uphold | `human`, Q10. Only the telemetry file needs the exporter (`timewarp-jaribu.csproj:12-16`), and no source says why it is in core. No recommendation: the reviews measured the cost but found no complaint about it. |
| RR-run-artifacts-09 | Accept | round 1 Uphold | Small deletions. If Q5 is "on request", the durations on/off parser is deleted, not shared (`jaribu-durations.cs:147-150`). |
| RR-run-artifacts-10 | Accept | round 1 Uphold | Documentation drift. `RunSingleTestAsync` exports spans but records no duration (`test-runner.single-test.cs:61-111`), so "one record per executed case" is false. Write it after Q5. |

### Build and release

| ID | Verdict | Challenge | Rationale |
|----|---------|-----------|-----------|
| RR-build-release-01 | Accept | round 1 Uphold | `workflow.yml:75`, `:218`, and `benchmark.yml:34` ask for the preview quality. The finding cites the CI log that installed rc.3 while other repositories got 11.0.101. Delete the three lines. |
| RR-build-release-02 | Revise | round 1 Revise; round 2 Uphold | See **Revised findings**. Round 2 upheld the round 1 correction. |
| RR-build-release-03 | Accept | round 1 Uphold | The core package's analyzer, targets, and wildcard-collected instrumenter files are unchecked (`timewarp-jaribu.csproj:42-44`). Use the single consumer check from `synthesis.md`, **Settled here**. It covers a woven project only if Q2 keeps prove mode. |
| RR-build-release-04 | Escalate | round 1 Uphold | `human`, Q6. Publishing waits for all three systems (`workflow.yml:55-63`, `:123-130`), as task 074 chose. New since then: GitHub supplied no macOS runner in 5 of 52 runs. Recommended: publish without waiting for it. |
| RR-build-release-05 | Accept | round 1 Uphold | The root fallback assumes four folder levels, and an API key alone forces the release path (`workflow-command.cs:97-104`). The other rows were not compared line by line with DevCli; compare each before deleting it. |
| RR-build-release-06 | Accept | round 1 Uphold | The steps are copied from timewarp-nuru (`release-promotion.cs:19`). The count of sixteen was not repeated. The shared code belongs in timewarp-nuru; this repository keeps its package ids and internals check. |
| RR-build-release-07 | Accept | round 1 Uphold | No source explains `GeneratePackageOnBuild` (`source/Directory.Build.props:9`). Try removing it, and check the NU5026 note first. If it must stay, write the reason beside it. The time saved is a hypothesis. |
| RR-build-release-08 | Accept | round 1 Uphold | IDE1006 is off (`.editorconfig:443`), so the naming block above it does nothing. Delete the block and the unused analyzer keys, or turn the rule on. |
| RR-build-release-09 | Accept | round 1 Uphold | The coverage tool has no version (`workflow.yml:85`). Pin it, and delete the unused command and properties. |
| RR-build-release-10 | Accept | round 1 Uphold | Documentation drift in `agent.md`, `releasing.md`, and `release-gate.cs:2`. Write it after RR-build-release-03. |

### Runner tests

| ID | Verdict | Challenge | Rationale |
|----|---------|-----------|-----------|
| RR-runner-tests-01 | Accept | round 1 Uphold | The six tests at `test-runner.tag-filtering.cs:29-69` only print. The seventh asserts a count that is true without the filter (`test-runner.multi-class-registration.cs:186-188`). Delete six and repair one; its assertion follows Q1. |
| RR-runner-tests-02 | Accept | round 1 Uphold | The analyzer ships with the package (`timewarp-jaribu.csproj:18-21`), but the suite does not reference it. It would report the six tests above. Nobody has run it on this suite; expect noise from fixture classes. |
| RR-runner-tests-03 | Escalate | round 1 Uphold | `human`, Q7. The child-process tests run in both legs. The Design region of `ci-test-suite.cs` says both targets are one set, so this changes a stated rule. Recommended: reduce them first (RR-testing-platform-09), then move what is left to one leg. |
| RR-runner-tests-04 | Accept | round 1 Uphold | Nothing runs `run-tests.cs`. Delete it, its access grant, and the property at `ci-test-suite.cs:77`. |
| RR-runner-tests-06 | Accept | round 1 Uphold | The check names six files (`test-runner.runner-guards.cs:261-272`), so a seventh can be missing. Compare the folder with both lists, which also works after Q7. |
| RR-runner-tests-08 | Accept | round 1 Uphold | Registration is generic only, and a test restores the registry by reflection (`test-runner.multi-class-registration.cs:191-203`). The count of 22 sinks was not repeated. |
| RR-runner-tests-09 | Accept | round 1 Uphold | Keep one of each pair, including the exit-code check. RR-runner-09 and RR-runner-10 delete the `TestHelpers` pair. |
| RR-runner-tests-10 | Escalate | round 1 Uphold | `human`, Q11. The token is internal (`test-runner.cancellation.cs:35-37`), and no source says whether a test should see it. Recommended: expose it. |
| RR-runner-tests-11 | Accept | round 1 Uphold | Documentation drift in the test plan, readme, architecture document, and skill. Write it after the owner's answers. |

### Benchmarks

| ID | Verdict | Challenge | Rationale |
|----|---------|-----------|-----------|
| RR-benchmarks-01 | Accept | round 1 Uphold | Six lambdas name their parameter `bench` (`metric-sample.cs:72-77`), which rule TWA0023 rejects. The boundary review built it and saw six errors. Rename it. Needed whatever Q4 decides. |
| RR-benchmarks-02 | Accept | round 1 Uphold | The report is written only after the BenchmarkDotNet step returns (`benchmark-suite.cs:80-100`), so its failure discards finished timings. Delete that step. Moot if Q4 deletes the comparison. |
| RR-benchmarks-03 | Accept | round 1 Uphold | The timed call also writes durations and exports spans (`metric-sample.cs:59`; `jaribu-durations.cs:38-60`). Clear the export endpoint in the benchmark. The file write goes with Q5; a separate opt-out is needed only if Q5 is "keep". |
| RR-benchmarks-04 | Accept | round 1 Uphold | The clock is read after a final process scan (`benchmark-measure.cs:122-134`; `working-set-sampler.cs:43-52`), so the start looks later than it was. Moot if Q4 deletes the comparison. |
| RR-benchmarks-05 | Escalate | round 1 Uphold | `human`, Q8. No pull request compiles the benchmarks, which is how RR-benchmarks-01 merged. Tasks 040 and 063 chose the nightly job, so deleting it reverses them. Recommended: replace it. Adding the pull-request build does not wait for the answer (RR-x-02). |
| RR-benchmarks-06 | Escalate | round 1 Uphold | `human`, Q4. No source says who still uses `framework-compare` (`framework-compare-command.cs:16`). Recommended: delete it, about 2,000 lines and five packages. |
| RR-benchmarks-07 | Accept | round 1 Uphold | A launch counts as good when it exits 0 (`benchmark-measure.cs:127-131`), whatever number of tests ran. Moot if Q4 deletes the comparison. |
| RR-benchmarks-08 | Accept | round 1 Uphold | The counter's start value is set on first use, not at load (`emit-text.cs:42-47`). Moot if Q4 deletes the comparison. |
| RR-benchmarks-09 | Accept | round 1 Uphold | Workload names repeat in the generator, the benchmark project, and the dev CLI (`metric-sample.cs:70-78`). Keep one list. Smaller if Q4 deletes the comparison. |
| RR-benchmarks-10 | Accept | round 1 Uphold | The report names the commit but not uncommitted changes (`benchmark-suite.cs:87-88`). Mostly moot if Q4 deletes the comparison. |
| RR-benchmarks-11 | Accept | round 1 Uphold | Documentation drift. Fixie is 4.2.0 (`Directory.Packages.props:36`), not 4.1. Write it after Q4 and Q8. |

### Cross-boundary

| ID | Verdict | Challenge | Rationale |
|----|---------|-----------|-----------|
| RR-x-01 | Escalate | round 1 Uphold | `human`, Q1. A tag miss becomes a Skipped result (`test-runner.method-run.cs:48-51`), while other filters omit. The Design region of `test-filter.cs:21-26` states that rule, so reversing it is the owner's choice. Recommended: omit. |
| RR-x-02 | Accept | round 1 Uphold | The solution leaves out the benchmarks and the standalone test files (`workflow-command.cs:144-147`). Delete unused code first, then compile the rest on the ubuntu leg. The time for 33 files was not measured. |
| RR-x-03 | Accept | round 1 Uphold | Step comments sit in Design regions without naming their code (`test-runner.class-run.cs:39-49`). One pass by hand, last. The count of 172 lines was not repeated. |
| RR-x-04 | Accept | round 1 Uphold | `filterTag` is one tag, but `JARIBU_FILTER_TAG` is a list (`test-filter.cs:12-16`), so passing one as the other is wrong. Add the parser here. Replacing the 19 copies is work in timewarp-ganda. |

Two merged findings take the verdict of the finding they joined: RR-runner-tests-05 (RR-runner-01) and
RR-runner-tests-07 (RR-runner-06).

Status: complete
