# Challenge round 1

- Challenger: grok-4.7 / reviewer-grok
- Profile: reviewer-grok
- Independence: `different model` on every finding in this file. Every open finding was raised by claude-opus-5-6, and the same model wrote `synthesis.md`. This session raised none of them and did not revise them before this round.
- Scope: the 78 `open` rows. Merged rows `RR-runner-tests-05` and `RR-runner-tests-07` are out of scope.
- Fixes in force: where `synthesis.md` "Settled here" or "Session object" changes a fix, that revised fix is what was tested. A finding not named there was challenged from its boundary or synthesis text.
- What was re-read: the cited source in the master checkout. Nothing was built, tested, or queried live. Measured times, span counts, nightly logs, and the SigNoz column-name comment were not repeated. The control flow those claims depend on was.
- Counts: 75 Uphold, 3 Revise, 0 Refute, 0 Uncertain. No miss (`RR-x-NN`) added.

Round 2 is the three revisions below. A challenger other than grok-4.7 and other than claude-opus-5-6 should take them.

## Revisions

| ID | Verdict | What changes |
|----|---------|--------------|
| RR-runner-02 | Revise | Publish the selected cases as Cancelled. Do not add a `Cancelled` field. The synthesis "one invoke helper" does not reach this path. |
| RR-tautology-05 | Revise | A cancel between claims is "Proved N" only when nothing is unproven yet. Otherwise the text is "Unproven", still with no mention of the cancel. |
| RR-build-release-02 | Revise | Delete the two `dotnet clean` calls, and delete `WorkflowCommand`'s unused `IRepoCleanService` field with them. |

## Runner

### RR-runner-01

- Independence: different model
- Verdict: Uphold
- Checked: `test-runner.single-test.cs:254` calls `Invoke` before `WaitForCompletionAsync` at `:280`. The timeout source is created at `test-runner.cancellation.cs:97`, after that invoke returns. At `:115` a task that is already completed is `Completed`, with no comparison of elapsed time to the budget. `InvokeOnceHookAsync` (`test-runner.hooks.cs:327-345`) uses the same order.
- Disproof: none. A body that finishes synchronously never sees the timer.
- Remedy: the finding's timestamp-before-invoke helper is the right fix, including the clause that a body which already finished past the budget is Timeout. That helper is also the right home for RR-runner-04 and RR-runner-08. It does not fix RR-runner-02.

### RR-runner-02

- Independence: different model
- Verdict: Revise
- Checked: `EnsureSetupOnceAsync` returns true when the wait is cancelled or the token is already cancelled (`test-runner.hooks.cs:364-366`, `:387-391`). `RunTestWithSinkAsync` then returns the empty list (`test-runner.method-run.cs:69-72`). `TestRunStats.Success` is `FailedCount == 0` (`test-run-stats.cs:19`). Class stats count `IsFailingState`, and that set includes `Cancelled` (`test-runner.class-run.cs:172`, `test-run-stats.cs:25-30`).
- Disproof: the missing node and the false `Success` hold. `RunAllTests` still returns 1 when the token is cancelled (`test-runner.summary.cs:147-149`), as the finding says.
- Corrected fix: when setup is cancelled, report the selected cases as Cancelled through the existing hook-failure report. `FailedCount` then counts them, so `Success` is already false. Do not add a `Cancelled` fact. The invoke helper from RR-runner-01 never runs on this path, because the method returns before any body invoke. Keep the extra token checks until a caller is shown that reads only `Success`.

### RR-runner-03

- Independence: different model
- Verdict: Uphold
- Checked: `DisposeCreatedAsync` starts every `DisposeAsync` in one loop and only then waits (`session-fixture.end.cs:152-182`). Newest-first is the list order, not an await between neighbors. The trigger stays constructed: no org pair of dependent fixtures was shown.
- Disproof: none. A synchronous dispose hides the overlap, which is why the existing test cannot see it.
- Remedy: await each dispose while the token has not fired. Keep the cancelled-end rule that every `DisposeAsync` is still entered.

### RR-runner-04

- Independence: different model
- Verdict: Uphold
- Checked: a null `as Task` becomes `Passed` at `test-runner.single-test.cs:309-312`. `InvokeOnceHookAsync` treats a non-`Task` as completed (`test-runner.hooks.cs:336-339`). Per-test hooks throw "did not return Task" (`test-runner.hooks.cs:45`, `:74`). The trigger stays constructed.
- Disproof: none.
- Remedy: one invoke helper that throws, so `InvokeFault` reports Error. Same helper as RR-runner-01.

### RR-runner-05

- Independence: different model
- Verdict: Uphold
- Checked: tag miss, skip, and reject are separate in `RunTestWithSinkAsync` (`test-runner.method-run.cs:43-67`) and again in the class run and in `EnumerateReportedCases`. No current disagreement was found, which matches the finding.
- Disproof: none.
- Remedy: one planned-case union is the smaller shape. It is the same deletion RR-x-01 needs if tag misses stop being nodes.

### RR-runner-06

- Independence: different model
- Verdict: Uphold
- Revised fix challenged: `synthesis.md` "Session object", not the original handle.
- Checked: `RunAllTests` calls `BeginSession` for the whole suite (`test-runner.summary.cs:111`). `TryBeginRunLease` does nothing while `HostDepth > 0` (`session-fixture.cs:258-260`). `DecideHostEnd` returns no dispose list until both depths are zero (`session-fixture.end.cs:77-80`). A handle opened inside a test therefore cannot observe dispose. The cancellation token is already an `AsyncLocal` (`test-runner.cancellation.cs:35-37`). Registered types and live instances are one static registry.
- Disproof: the original handle does not give a test its own session. The session object does.
- Remedy: keep the session object, the `AsyncLocal`, and the two design points (the adapter must re-enter the session per request; overlapping runs share fixtures only inside one session).

### RR-runner-07

- Independence: different model
- Verdict: Uphold
- Checked: `RunAllTests` takes the tag sides as separate positional and optional arguments (`test-runner.summary.cs:85-95`), and resolves tags again from the environment at `:267`.
- Disproof: none.
- Remedy: one `TestRunOptions` record, resolved once. RR-x-04's parser should build that record.

### RR-runner-08

- Independence: different model
- Verdict: Uphold
- Checked: `FailureMark.StateFor` maps both fixture marks (`test-runner.timeout.cs:125-137`). `FoldCleanupFailure` reads only the hook-timeout mark, so any other cleanup failure on a pass becomes Error (`test-runner.hooks.cs:137-158`). The cleanup paths that need a fixture failure are still constructed, as the finding says.
- Disproof: none. The two mappers disagree in the source.
- Remedy: one closed outcome from the RR-runner-01 helper, mapped once. Pass the `MethodInfo` already in hand.

### RR-runner-09

- Independence: different model
- Verdict: Uphold
- Checked: `TestHelpers.TestSkipped` only writes a line (`test-helpers.cs:39-43`, cited). A returned task is then `Passed` by RR-runner-01's path.
- Disproof: none in this repository. The amuru call sites were not re-opened.
- Remedy: a skip outcome on the same helper, then delete `TestSkipped`. That deletion meets the `TestHelpers` row of RR-runner-10.

### RR-runner-10

- Independence: different model
- Verdict: Uphold
- Checked: `TagMissMessage(string)` has no caller; the list overload is what `ClassSkipReason` and `TagSkipReason` call (`test-filter.cs:84`, `:102`, `:120-124`). `IncludeOnly` is used only by the string `EnumerateReportedCases` (`test-case-identity.cs:117-122`), and that overload has no caller outside the cluster. The five-argument `RunAllTests` only forwards (`test-runner.summary.cs:69-82`). Shouldly is a package reference and is not named under `source/timewarp-jaribu/` (that fact is RR-runner-11).
- Disproof: none of the listed members has a caller outside the cluster.
- Remedy: delete them.

### RR-runner-11

- Independence: different model
- Verdict: Uphold
- Checked: `timewarp-jaribu.csproj:14` references Shouldly. No file under `source/timewarp-jaribu/` names it. The package description at `:5` still says "assertion helpers".
- Disproof: none. Whether the reference is a gift to consumers is still an evidence gap. The readme is not an intent source.
- Remedy: delete the reference, or record the reason in the project file. The synthesis recommendation to drop it matches the code.

### RR-runner-12

- Independence: different model
- Verdict: Uphold
- Checked: the finding is a hypothesis, and it says so. The measurement it names was not run here.
- Disproof: none available without that comparison. The finding does not claim the decoder is already dead.
- Remedy: keep the measurement as the gate. Do not delete the files before it.

### RR-runner-13

- Independence: different model
- Verdict: Uphold
- Checked: `DiscoverTests` uses `GetMethods` without `FlattenHierarchy` (`test-runner.discovery.cs:13-20`). `CleanUpOnce` runs only when `SetupOnceInvoked` is true (`test-runner.class-run.cs:328`). Both triggers stay constructed. No Design region found in these files says inherited static tests are in or out.
- Disproof: none. This remains an evidence gap, not a Violation.
- Remedy: record the decision, then near-miss both shapes. The synthesis recommendation of "none" on inheritance is the owner's, not a code fact.

### RR-runner-14

- Independence: different model
- Verdict: Uphold
- Checked: the package description claims assertion helpers (`timewarp-jaribu.csproj:5`) and the library has none (RR-runner-11). `TestRunStats` has `SignatureWarnings` and `TautologyFindings` (`test-run-stats.cs:21-23`). The class loop's loose Design line is the kind of moved comment RR-x-03 covers (`test-runner.class-run.cs:39-49`).
- Disproof: none on the rows that were opened.
- Remedy: edit the documents. Do not change the runner to match them.

## Testing platform

### RR-testing-platform-01

- Independence: different model
- Verdict: Uphold
- Checked: `mtp-node-identity.cs` and `mtp-review-cleanups.cs` reference the adapter project and have no `#:property` opt-out. `test-runner.tautology.cs:6-9` has the four properties. `mtp-review-cleanups.cs:206-223` calls `ReleaseGate` and the file has no `#:include`.
- Disproof: the standalone entry-point clash was not rebuilt here. The missing opt-out and the missing include are in the files.
- Remedy: the four properties once, under `single-file-tests/`, and the include. Compiling each shebang file is RR-x-02.

### RR-testing-platform-02

- Independence: different model
- Verdict: Uphold
- Checked: with `--filter-tag` unset, the adapter passes null tag lists (`jaribu-test-framework.cs:209`, `:382-386`), and a null side reads `JARIBU_FILTER_TAG` at run depth 0 (`test-filter.cs:8-16`). `mtp-node-identity.cs:428-440` starts `dotnet test` without clearing that variable and without a timeout. The validation harness does clear `JARIBU_FILTER_TAG` and sets a timeout (`mtp-validation-harness.cs:241-248`) and does not clear `JARIBU_EXCLUDE_TAG`.
- Disproof: the three named failures were not re-run. The inherited filter is what the code does.
- Remedy: one child launcher that clears both variables unless the call sets them, and that applies the deadline.

### RR-testing-platform-03

- Independence: different model
- Verdict: Uphold
- Checked: the package targets `net11.0` and the fallback is keyed off reflected host types (`jaribu-test-framework.cs:230` area, as cited). SDK 10 not building `net11.0` was not re-tested.
- Disproof: none in the cited shape. "No supported host reaches it" depends on that target, which the project file states.
- Remedy: delete the fallback and tighten the test. The "already built DLL on SDK 10" case stays unshown.

### RR-testing-platform-04

- Independence: different model
- Verdict: Uphold
- Checked: an all-skipped class still completes a run (`test-runner.class-run.cs:162-183` publishes the skipped nodes and counts them). The Design in `test-filter.cs:23-26` states that a tag miss is a Skipped node. The finding correctly stays an Opportunity.
- Disproof: none for the current code. If RR-x-01 omits tag misses, a filter that matches nothing publishes no node, and this Error-node fix is the fallback only when omission is rejected.
- Remedy: keep the Error node for today's Skipped behavior. Do not do both this and RR-x-01.

### RR-testing-platform-05

- Independence: different model
- Verdict: Uphold
- Checked: `EnableJaribuRunner` exists in the transitive targets (`timewarp.jaribu.testingplatform.targets:14-26`), the sandbox test, the readme, and task 056. No other use in this repository. The opt-in project staying a library is what task 056's review already recorded.
- Disproof: consumers outside this checkout were not re-searched. Inside this repository the finding holds.
- Remedy: delete the opt-in. The targets file keeps the direct-reference rule.

### RR-testing-platform-06

- Independence: different model
- Verdict: Uphold
- Checked: non-violation tautology lines are `TextOutputDeviceData` (`jaribu-test-framework.cs:331-333`). Violations are warnings.
- Disproof: MTP discarding `TextOutputDeviceData` was not re-decompiled here. The send type is what the finding says.
- Remedy: send the lines as session messages, or record in Design that `dotnet test` shows only violations. Moot for the lines if prove mode is deleted (RR-tautology-07); the send path remains for coverage lines.

### RR-testing-platform-07

- Independence: different model
- Verdict: Uphold
- Checked: `TreeNodeFilterCapability` implements only `ITestFrameworkCapability` (`jaribu-capabilities.cs:31-38`). The Design region says the host's tree interface is internal and that the registered option is what sends the filter. `EncodeSegment` runs on assembly, namespace, type, and method names (`mtp-tree-filter.cs:55-61`, `:102-109`). Those names do not contain `/`.
- Disproof: none. The capability is not the filter.
- Remedy: delete the four rows. The session stack goes away with the session object (RR-runner-06) if the adapter keeps one session per request.

### RR-testing-platform-08

- Independence: different model
- Verdict: Uphold
- Revised fix challenged: a shared reader only through public API (`synthesis.md` "Settled here"). The repeated open is a hypothesis, as the finding says.
- Checked: the adapter and core each open a PDB. Core's reader does not follow `MoveNext` (RR-tautology-01). The adapter may not take core internals.
- Disproof: none for the two readers or for the static caches.
- Remedy: an instance reader owned by the sink. If prove mode is deleted, core's reader goes and only the adapter's remains. Do not share it by `InternalsVisibleTo`.

### RR-testing-platform-09

- Independence: different model
- Verdict: Uphold
- Revised fix challenged: reduce the child processes first, measure, then decide which classes leave the second leg.
- Checked: `mtp-node-identity.cs:428-440` builds by invoking `dotnet test` with no `--no-build`. The three launchers are separate copies (this file, `mtp-tag-filter.cs`, `mtp-validation-harness.cs`).
- Disproof: the "30 per leg" count was not re-counted line by line. The duplicate launchers and the rebuild are in the source.
- Remedy: one launcher (RR-testing-platform-02), one build per leg, then `--no-build`. The one-leg move stays after that measurement.

### RR-testing-platform-10

- Independence: different model
- Verdict: Uphold
- Checked: the option constant is `filter-tag`, not a generic `--filter` (`jaribu-command-line-options.cs:25`). The loose Design lines at `jaribu-test-framework.cs:63-71` are the moved comments RR-x-03 covers. The pinned MTP version was not re-read from the package feed.
- Disproof: none on the option name.
- Remedy: correct the documents. One option table.

## Tautology

### RR-tautology-01

- Independence: different model
- Verdict: Uphold
- Revised fix challenged: follow `MoveNext`, and share a reader only through public API.
- Checked: `TrySpan` reads sequence points of the test method's own handle (`tautology-location.cs:85-114`). It never looks for a state machine. The fallback is `Type.Method:0` (`:49-50`).
- Disproof: none in the reader. The demo printout was not re-run. Async methods whose sequence points live on `MoveNext` hit this fallback.
- Remedy: when `StateMachineAttribute` is present, read `MoveNext`. If prove mode is deleted, this reader goes with it and the adapter's reader is the one that must follow `MoveNext`.

### RR-tautology-02

- Independence: different model
- Verdict: Uphold
- Checked: a failing break followed by a passing restore increments `proven` (`tautology-executor.cs:171-196`) and the empty-unproven path says "Proved" (`:215`). The analyzer treats a production call as enough to stay silent (`tautology-analyzer.cs:114-116`).
- Disproof: none for that scoring. The throw-only design is what the code does. What "proved" should mean is the contested choice the finding already names.
- Remedy: leave the meaning to disposition. The fact that a call with no assertion scores as proved holds either way.

### RR-tautology-03

- Independence: different model
- Verdict: Uphold
- Checked: `AnyInstrumented` looks only at assemblies already loaded (`tautology-probe.cs:147-164`). The executor treats `!instrumented && covered == 0` as the "needs JaribuInstrument" finding (`tautology-executor.cs:65-77`).
- Disproof: none. A test that has not loaded the production assembly gets the wrong reason. Order-dependent, as the finding says.
- Remedy: load referenced assemblies before that check. Moot if prove mode and the instrumenter are deleted.

### RR-tautology-04

- Independence: different model
- Verdict: Uphold
- Checked: a break that does not fail is added to `unproven` (`tautology-executor.cs:177-180`). An interface member has no body to weave, so the break cannot fail. `TautologyClaim` still builds a prefix from the interface method (`tautology-claim.cs:56-65`).
- Disproof: none for the classification. The ganda `[Proves]` site was not re-opened.
- Remedy: if the broken attempt never entered the member, say so and skip the restore. Moot if prove mode is deleted.

### RR-tautology-05

- Independence: different model
- Verdict: Revise
- Checked: `IsFailingState` includes `Cancelled` (`test-run-stats.cs:25-30`), so a cancelled break is treated as a kill and the restore runs (`tautology-executor.cs:177-192`). The node stored for a proved claim is the restore node; a failed restore leaves the baseline node (`:163`, `:196`). The loop breaks when the token is already cancelled (`:166-168`) and then does not look at the token again. "Proved N" is emitted only when `unproven` is empty (`:201-215`), which includes "Proved 0" when the cancel is before the first claim. If an earlier claim is already unproven, the report says "Unproven" (`:202-212`).
- Disproof: the "always Proved N between claims" sentence is too broad. The rest holds: the reported node is not Cancelled.
- Corrected claim: a cancel during a break or a restore is recorded as a kill or as "restore failed", and the node stays the baseline pass when the restore does not pass. A cancel between claims is omitted. The text is "Proved N claim(s)" when every finished claim was proved, and "Unproven" otherwise. Neither text says the run was cancelled.
- Remedy: unchanged. If any attempt is cancelled, or the loop stops because the token is cancelled, return the Cancelled node.

### RR-tautology-06

- Independence: different model
- Verdict: Uphold
- Revised fix challenged: the analyzer check belongs in the one packed-package consumer test.
- Checked: the analyzer walks methods that look like tests (`tautology-analyzer.cs:310` area, as cited) and the documented setup is a package reference. The trigger stays constructed.
- Disproof: none. No org production weave was shown.
- Remedy: `ExcludeAssets="analyzers"` on the documented reference, covered by the consumer check in "Settled here".

### RR-tautology-07

- Independence: different model
- Verdict: Uphold
- Checked: no workflow under `.github/` sets `JaribuInstrument` or prove mode. The feature is still a large body of code (executor, probe, instrumenter, targets).
- Disproof: none inside this repository. Other org checkouts were not re-searched.
- Remedy: this is the contested choice the finding names. Run once, then delete if the run finds nothing worth fixing. Deletion makes RR-tautology-01 through 05, 08, and 09 moot, and leaves the analyzer (RR-tautology-06).

### RR-tautology-08

- Independence: different model
- Verdict: Uphold
- Revised fix challenged: put the woven project in the one consumer check after pack.
- Checked: the finding's missing shapes are a gap in the fixture, not a broken weaver. The instrumenter file's Design list was not re-compared line by line with the fixture.
- Disproof: none for "no regression test of those shapes".
- Remedy: add the shapes only if prove mode stays. The consumer check still covers the analyzer if prove mode goes.

### RR-tautology-09

- Independence: different model
- Verdict: Uphold
- Checked: `missingClaim` skips inference (`tautology-executor.cs:135-136`), and `claims.Count == 0` returns at `:141-158`. The later `missingClaim` branches (`:204`, `:216`) are unreachable. `TautologyProbe.IsActive` is a getter with no caller in this repository (`tautology-probe.cs:85`).
- Disproof: none for those two. `Scope.Seen` and `TautologyFinding.Known` were not re-grepped past the finding's citations.
- Remedy: delete the unreachable branches and the unread members, then one outcome type. Moot for the executor if prove mode is deleted; delete the file instead.

### RR-tautology-10

- Independence: different model
- Verdict: Uphold
- Checked: a production call silences JARIBU1002 (`tautology-analyzer.cs:114-116`), so "no assertion is reachable" is not the whole rule. The analyzer runs as an analyzer reference of the core package (`timewarp-jaribu.csproj:18-21`), not only in an inner loop.
- Disproof: none on those two rows.
- Remedy: correct the documents. Move shipped rules to the shipped file if they are still listed as unshipped.

## Run artifacts

### RR-run-artifacts-01

- Independence: different model
- Verdict: Uphold
- Checked: `Number` matches the alias or the expression and returns 0 otherwise (`slow-tests-signoz.cs:443-449`). A group with `Count <= 0` is dropped (`:163-166`). The request writes aliases `count` and `p50` (`:305-306`). A response whose headers are `__result_N` therefore becomes "Showing 0 of 0 groups" and exits 0.
- Disproof: the SigNoz header comment was not re-fetched. The parser cannot read `columnType` or `aggregationIndex`, which is the defect if those are the names the server sends. The fixture using the parser's own names is a fact of the test the finding cites.
- Remedy: read the column type and index, and throw when an expected column is missing. Replace the fixture with a saved response.

### RR-run-artifacts-02

- Independence: different model
- Verdict: Uphold
- Checked: `BuildProvider` calls `AddOtlpExporter()` with no queue options (`jaribu-telemetry.export.cs:123-127`). Tag-miss nodes start a span (`test-runner.method-run.cs:154-159`). The default batch processor queue is 2048 and a batch is 512; 2048 + 512 = 2560, the count the finding's slow listener received.
- Disproof: the demo was not re-run. The defaults explain the number. A fast suite that also exports skipped nodes will drop spans with no message.
- Remedy: stop spanning tests a filter removed (RR-x-01), and raise the queue for suites that really do run that many tests. The queue raise is still needed after omission.

### RR-run-artifacts-03

- Independence: different model
- Verdict: Uphold
- Checked: the fake `dotnet` is always `Path.GetTempPath()/jaribu-fake-dotnet/dotnet` (`test-runner.runfile-coverage.fake-dotnet.cs:22-25`), deleted and recreated in place.
- Disproof: none. Two worktrees running this suite share that path. The leftover link on this machine was not re-checked.
- Remedy: one directory per process, deleted after the test.

### RR-run-artifacts-04

- Independence: different model
- Verdict: Uphold
- Revised fix challenged: the transitive-directives property is not needed, so delete it from `ci-test-suite.cs:77` now.
- Checked: the relaunch runs `dotnet` plus the entry-point file (`runfile-coverage.cs:86-89`). The static rebuild does not pass `-c` or the property (`runfile-coverage.static.cs:258-266`). `ci-test-suite.cs:77` still passes `ExperimentalFileBasedProgramEnableTransitiveDirectives`. The `-c Release` trigger stays constructed.
- Disproof: the macOS log was not re-read. The relaunch dropping the property is in the source, which is why a green macOS leg is evidence the property is unused.
- Remedy: delete the property from `ci-test-suite.cs:77`. State the Release limit, or pass the configuration, only for the constructed trigger. `benchmark-measure.cs:194` was not in the macOS evidence and stays unchecked.

### RR-run-artifacts-05

- Independence: different model
- Verdict: Uphold
- Revised fix challenged: write the file only when `JARIBU_DURATIONS_PATH` is set. That removes `JARIBU_DURATIONS` and the durations half of the on/off row in RR-run-artifacts-09.
- Checked: `EndOuter` writes unless `OptOut` (`jaribu-durations.cs:38-60`). `OptOut` is only the value `0` (`:147-150`), so `false` still writes.
- Disproof: none. Task 076 asked for a file on every run; the finding already says this reverses that. No reader of the default path was found in this repository.
- Remedy: write only when the path variable is set, and do not write rows for tests the filter removed. Benchmarks then need no opt-out (RR-benchmarks-03).

### RR-run-artifacts-06

- Independence: different model
- Verdict: Uphold
- Checked: the resource service name is `ActivitySourceName` unless `OTEL_SERVICE_NAME` is set (`jaribu-telemetry.export.cs:117-121`). The slow-test query groups by class, method, and case.
- Disproof: none for the default name. A launcher that sets `OTEL_SERVICE_NAME` would already split repositories; none in this repository does.
- Remedy: add the repository to the resource and filter on it. Do this with RR-run-artifacts-01, or the fixed query mixes repositories.

### RR-run-artifacts-07

- Independence: different model
- Verdict: Uphold
- Checked: the relaunch decision is a private block in `runfile-coverage.cs` (the cited `:170-200`). Callers cannot get "child exit code or null" from a public method. The nuru copies were not re-opened.
- Disproof: none for the missing public owner.
- Remedy: one public call. The copies go away.

### RR-run-artifacts-08

- Independence: different model
- Verdict: Uphold
- Checked: the core package references OpenTelemetry, the OTLP exporter, and Amuru (`timewarp-jaribu.csproj:12-16`). Export is used only by the telemetry file. No Design region in the project file says these must ship with core.
- Disproof: none. This is an evidence gap. The synthesis recommendation leaves the packages undecided, which matches that.
- Remedy: record the decision in the project file. A split package is the change only if the answer is no.

### RR-run-artifacts-09

- Independence: different model
- Verdict: Uphold
- Checked: durations opt-out accepts only `0` (`jaribu-durations.cs:147-150`). After RR-run-artifacts-05, that variable and this half of the on/off row go away. Coverage's own parser stays.
- Disproof: the second JSON reader and the ten leftover temp files were not re-counted.
- Remedy: delete the pass-throughs and the durations parser. Point the writer test at `SlowTestReport.Read`. Do not invent a shared on/off parser for a variable that is being deleted.

### RR-run-artifacts-10

- Independence: different model
- Verdict: Uphold
- Checked: `RunSingleTestAsync` starts and completes spans (`test-runner.single-test.cs:61-111`) and does not call `JaribuDurations.Record`. The durations sentence "one record per executed case" is false for that entry point. The telemetry "null StartActivity and nothing else" sentence is also false: a durations row is written on the class path.
- Disproof: none.
- Remedy: correct the two sentences and delete the old rollout note.

## Build and release

### RR-build-release-01

- Independence: different model
- Verdict: Uphold
- Checked: `workflow.yml:74-75` asks for `11.0.x` with `dotnet-quality: preview`. The benchmark workflow is cited the same way. The installed SDK on run 51262263842 was not re-read.
- Disproof: none for the workflow text. "11 GA has shipped" is the finding's external fact and was not re-checked against the release page.
- Remedy: delete the three `dotnet-quality` lines. A later audit check is the recurrence, and it is still only proposed.

### RR-build-release-02

- Independence: different model
- Verdict: Revise
- Checked: `dev build --clean` calls `DotNet.Clean()` with no configuration and then builds Release (`build-command.cs:53-66`). The workflow step does the same (`workflow-command.cs:137-147`). The pinned DevCli `4.0.0-beta.28` `clean` command deletes bin and obj directories (`clean-command.cs` in that package). `WorkflowCommand.Handler` stores `IRepoCleanService` and never reads it (`workflow-command.cs:74-90`; no other use under `tools/dev-cli`).
- Disproof: the Debug-only behavior of `dotnet clean` was not re-run. The calls pass no configuration, and the following build is Release.
- Corrected fix: delete both `dotnet clean` calls. Also delete the unused `RepoCleanService` field and its constructor parameter. Do not call the service from `dev workflow`. `dev clean` is already that call.

### RR-build-release-03

- Independence: different model
- Verdict: Uphold
- Revised fix challenged: one consumer check after pack, covering a woven project and the analyzer.
- Checked: pack copies the instrumenter with a wildcard (`timewarp-jaribu.csproj:42-44`). The finding's "checks are file names and internals grants" matches the cited gate. `NupkgLayoutCheck` was not re-opened in the package.
- Disproof: none for the gap. Beta.27 being complete does not close it.
- Remedy: `FindMissing` on both packages, then one consumer build against `artifacts/packages`. The `windows` tag on `ClassLibrary_Should_StayALibrary` stays a question before that test moves, as "Settled here" says.

### RR-build-release-04

- Independence: different model
- Verdict: Uphold
- Checked: publish waits on the matrix, and the macOS leg is one of the three (`workflow.yml:55-63`, `:123-130`, as cited). The five cancelled runs were not re-listed from GitHub.
- Disproof: none for the gate. The "8 of 267 tests" count was not re-counted.
- Remedy: this reverses task 074. Disposition routes it. The code fact that macOS is on the publish gate holds.

### RR-build-release-05

- Independence: different model
- Verdict: Uphold
- Checked: the root fallback walks four levels up from `AppContext.BaseDirectory` (`workflow-command.cs:99-104`). An api key forces the release path (`:97`). The other rows (pre-check, tag comparison, string decoding) were not re-compared with DevCli line by line.
- Disproof: none for the fallback or the api-key rule.
- Remedy: delete those copies and use `RepoRoot.TryFind`, `CiModeDetector`, and the shared tag and blob helpers.

### RR-build-release-06

- Independence: different model
- Verdict: Uphold
- Checked: this repository's promotion file says it is modeled on timewarp-nuru (`release-promotion.cs` header area). Sixteen copies were not re-counted.
- Disproof: none for "this copy is local". The cross-repo count is the finding's search.
- Remedy: move the shared steps to DevCli. This repository keeps its package ids and the internals check. That work is in timewarp-nuru, as the synthesis says.

### RR-build-release-07

- Independence: different model
- Verdict: Uphold
- Checked: `GeneratePackageOnBuild` is set. No task id is in the property comment the finding cites. The pack step rebuilding is the Design note the finding quotes.
- Disproof: none. Why the property is on is an evidence gap.
- Remedy: remove it and `dotnet pack` in the pack step, after checking the NU5026 note. If it stays, the reason goes next to the property.

### RR-build-release-08

- Independence: different model
- Verdict: Uphold
- Checked: `dotnet_diagnostic.IDE1006.severity = none` at `.editorconfig:443`, so the naming block above it does not report. `globalusingsanalyzer` keys are at `:432-434`.
- Disproof: the "72 settings" count and the four duplicate keys were not re-counted. The severity line is enough for the naming block to be inert.
- Remedy: turn IDE1006 on and fix the names, or delete the block. Delete the analyzer keys for a package this repository does not reference.

### RR-build-release-09

- Independence: different model
- Verdict: Uphold
- Checked: the workflow installs `dotnet-coverage` with no version (`workflow.yml:85`). `verify-samples` and the unused properties were not re-opened past the citations.
- Disproof: none for the unpinned tool.
- Remedy: delete the command's extra body if `samples/` is absent, delete the unused properties, and pin the tool to the library's version.

### RR-build-release-10

- Independence: different model
- Verdict: Uphold
- Checked: `release-gate.cs` is a gate, and the workflow downloads packages rather than packing on the release event (RR-build-release-03's pack step is the PR/merge path). The "before it packs or pushes" comment is then stale if the release no longer packs.
- Disproof: none on that row. The other document rows were not re-opened line by line.
- Remedy: correct the statements. They follow the code, including whatever RR-build-release-03 changes.

## Runner tests

### RR-runner-tests-01

- Independence: different model
- Verdict: Uphold
- Checked: the six methods in `test-runner.tag-filtering.cs:29-69` only write a line and complete. `MismatchedTag_Should_Skip` writes "Should not run" and returns. `FilterTag_Should_IncludeMatchingClasses` asserts that both classes produced stats and that the count is 2 (`test-runner.multi-class-registration.cs:186-188`). A tag miss still produces a class result (RR-x-01).
- Disproof: none. Those seven passes do not lock the filter.
- Remedy: delete the six. Assert which class was skipped in the seventh, unless RR-x-01 removes that node, in which case assert the omitted class is absent.

### RR-runner-tests-02

- Independence: different model
- Verdict: Uphold
- Checked: tests get the library by project reference. The analyzer rides the package as an analyzer (`timewarp-jaribu.csproj:18-21`) and is not in `tests/Directory.Build.props` as cited. JARIBU1002 ignores a bare `WriteLine` plus `CompletedTask` only when it sees an assertion, a production call, or a `new` (`tautology-analyzer.cs:114-116`). The six tests have none of those.
- Disproof: the analyzer was not run on the suite here. The reference shape would report those six, and would also report empty fixtures.
- Remedy: reference the analyzer from the test props, and suppress fixture classes. Limiting it to registered classes is the alternative if that is too noisy.

### RR-runner-tests-03

- Independence: different model
- Verdict: Uphold
- Revised fix challenged: reduce the children first (RR-testing-platform-09), then move the remaining child-process classes to one leg.
- Checked: both legs are one list (`ci-test-suite.cs` Design, as cited). A class tag cannot drop a class from only one leg without dropping it from the macOS filter too, because a tag miss skips the class.
- Disproof: the 200-second split was not re-measured.
- Remedy: keep both steps, in that order. The list check must then see both lists (RR-runner-tests-06).

### RR-runner-tests-04

- Independence: different model
- Verdict: Uphold
- Revised fix challenged: delete `run-tests.cs`, and delete `ExperimentalFileBasedProgramEnableTransitiveDirectives` from `ci-test-suite.cs:77` now.
- Checked: the property is still passed (`ci-test-suite.cs:77`). The relaunch build does not pass it (RR-run-artifacts-04). Nothing in `dev test` or the workflow names `run-tests.cs` in the lines that were searched.
- Disproof: none for "a second runner that CI does not call". The macOS pass without the property was not re-read.
- Remedy: delete the file, the friend grant, and the property on the CI runner. Leave `benchmark-measure.cs:194` until that call is shown the same way.

### RR-runner-tests-06

- Independence: different model
- Verdict: Uphold
- Revised fix challenged: the check compares the folder with both lists, so a class that leaves the shared list (RR-runner-tests-03) is still required.
- Checked: `ci-safe-tests.props` is a hand list, and `RegisteredSuites_Should_IncludeCiSafeMetaTests` checks six names (`test-runner.runner-guards.cs:261-272`, as cited).
- Disproof: none. A seventh file can be absent and those six names still pass.
- Remedy: one test, folder against both lists.

### RR-runner-tests-08

- Independence: different model
- Verdict: Uphold
- Checked: registration is generic (`test-runner.registration.cs:9` area). The seventh test restores the registry by reflection (`test-runner.multi-class-registration.cs:191-203`).
- Disproof: "22 collecting sinks" was not re-counted. The reflection restore is real.
- Remedy: `RegisterTests(Type)`, and one shared sink file that each runfile includes. This does not replace the session object (RR-runner-06).

### RR-runner-tests-09

- Independence: different model
- Verdict: Uphold
- Checked: the empty-class and open-generic pairs are named at real files. The `TestHelpers` pair is deleted with RR-runner-09 and RR-runner-10, so one of those rows goes away with them.
- Disproof: none for the duplication the table describes. Each pair was not re-run.
- Remedy: keep one assertion of each, including the exit code. Assert the full color code only.

### RR-runner-tests-10

- Independence: different model
- Verdict: Uphold
- Checked: the runner's token is an internal `AsyncLocal` (`test-runner.cancellation.cs:35-37`). A test method's allowed shape has no `CancellationToken` parameter (`DiscoverTests` requires `Task` and the hook validator rejects parameters). The skill's "prefer cooperative cancellation" line was not re-opened.
- Disproof: none. No Design region gives the token to the body. This is an evidence gap.
- Remedy: record the decision. The synthesis recommendation is to expose the token. That is the owner's call, and the gap stays until the Design region says so.

### RR-runner-tests-11

- Independence: different model
- Verdict: Uphold
- Checked: `async` is not required (`DiscoverTests` accepts any `Task`, `test-runner.discovery.cs:18`). The version in `source/Directory.Build.props` is the package version the finding contrasts with beta.17. The loose Design comments are RR-x-03.
- Disproof: none on those two. The test-plan inventory rows were not re-listed file by file.
- Remedy: correct the documents after the code decisions in groups 4, 5, and 7, as the synthesis orders.

## Benchmarks

### RR-benchmarks-01

- Independence: different model
- Verdict: Uphold
- Checked: six lambdas take a parameter named `bench` (`metric-sample.cs:72-77`). Benchmark `Directory.Build.props` keeps the repository analyzers on hand-written sources. The parameter is not the type stem of `JaribuRunnerBench`. The project pins `TimeWarp.SourceGenerators` beta.23 (`Directory.Packages.props:30`).
- Disproof: the project was not rebuilt here. The name is what TWA0023 rejects, and the nightly failure is the finding's log.
- Remedy: rename the parameter to `jaribuRunnerBench`. A pull-request build (RR-benchmarks-05) is what would have caught it.

### RR-benchmarks-02

- Independence: different model
- Verdict: Uphold
- Checked: `BenchmarkDotNet` is pinned at 0.15.8 (`Directory.Packages.props:35`). `BenchmarkReport.Write` runs only after `BenchmarkInProcess.RunAsync` returns (`benchmark-suite.cs:80-100`). A throw from that call discards the launch timings already collected.
- Disproof: the `GetRuntimeVersion` throw was not re-run. The report order is in the source. RR-benchmarks-01 already makes this call fail today.
- Remedy: delete the BenchmarkDotNet path. If RR-benchmarks-06 deletes the comparison, this goes with it. Until that decision, deleting this path is what lets the launch timings be written.

### RR-benchmarks-03

- Independence: different model
- Verdict: Uphold
- Revised fix challenged: if the durations file is written only on request, the benchmarks need no `JARIBU_DURATIONS` opt-out. They still clear the OTLP endpoint.
- Checked: each sample calls `RunTestsAsync`, and the outermost run writes durations (`jaribu-durations.cs:38-60`) and exports when the endpoint is set (`jaribu-telemetry.export.cs:102-106`). The in-process program does not clear either (`metric-sample.cs` has no such assignment).
- Disproof: the nanosecond table was not re-measured. The file write and the export are on the timed path.
- Remedy: clear `OTEL_EXPORTER_OTLP_ENDPOINT` for the in-process host and for launched hosts. Durations follow RR-run-artifacts-05, so do not add a second opt-out.

### RR-benchmarks-04

- Independence: different model
- Verdict: Uphold
- Checked: `started` is `UtcNow` minus `RunTime` after `StopAsync` returns (`benchmark-measure.cs:122-134`). `StopAsync` waits for the loop and then scans once more (`working-set-sampler.cs:43-52`). That scan happens after the process has exited and before the clock is read, so time-to-first-test is short by at least that scan. The delay between scans is 15 ms (`:72`), and the scan itself is extra, so the period is not 15 ms.
- Disproof: the 27-55 ms scan time was not re-measured. The order is in the source. A negative delta is forced to 0 (`benchmark-measure.cs:143-146`).
- Remedy: read the clock when the capture returns, before stopping the sampler, and delete the scan that runs after exit.

### RR-benchmarks-05

- Independence: different model
- Verdict: Uphold
- Checked: `timewarp-jaribu.slnx` does not include the benchmark projects (the finding's claim; the in-process project is outside the solution build). The nightly job is a separate workflow. RR-benchmarks-01 merged without a pull-request compile of that project.
- Disproof: "30 of 42 nightly runs failed" was not re-counted.
- Remedy: build the benchmark projects that stay on the pull request, then delete the nightly workflow. This changes tasks 040 and 063, which the finding already says.

### RR-benchmarks-06

- Independence: different model
- Verdict: Uphold
- Checked: `framework-compare` is a live command (`framework-compare-command.cs:16`) and the readme still tells people to run it. The Design line that the ranking is a separate question was not re-opened. No later gate reads a stored comparison.
- Disproof: none for "nothing in CI needs the command". Whether anyone still wants the ranking is the evidence gap.
- Remedy: disposition decides. Deletion removes RR-benchmarks-02, 04, 07, 08, and most of 10. RR-benchmarks-01 and RR-benchmarks-03 stay, because `dev benchmark run` stays.

### RR-benchmarks-07

- Independence: different model
- Verdict: Uphold
- Checked: a launch is accepted when it exits 0 and the first-test signal was seen (`benchmark-measure.cs:127-131`). The report then uses the planned case count. The in-process path checks the count in the bench type, as the finding says. TUnit is pinned at 1.95.10. The `void` and plain `Task` probe was not re-run.
- Disproof: none for the exit-code gate. A host that runs half its tests and exits 0 would be scored as a full run.
- Remedy: count in `BenchProbe.Touch` and fail the launch on a mismatch. Emit `void` for TUnit only if the comparison stays.

### RR-benchmarks-08

- Independence: different model
- Verdict: Uphold
- Checked: the finding's shape (a static field whose initializer does not run in `Init`) is the usual beforefieldinit rule. The probe was not re-run. The readme's "from probe type initialization" was not re-opened.
- Disproof: none for the language rule the finding uses.
- Remedy: assign the field inside `Init`, if the comparison stays.

### RR-benchmarks-09

- Independence: different model
- Verdict: Uphold
- Checked: workload names are switched in `metric-sample.cs:70-78` and again in the bench type and the dev CLI, as cited. `WorkloadInfo` being unused was not re-grepped.
- Disproof: none for the repeated names.
- Remedy: one `WorkloadSpec` list. The in-process table and the dev CLI read it. This stays even if the comparison is deleted, because `dev benchmark run` still needs the list.

### RR-benchmarks-10

- Independence: different model
- Verdict: Uphold
- Checked: the report is written from `git rev-parse HEAD` (`benchmark-suite.cs:87-88`), which does not mention a dirty tree. `--runs 0` was not re-read at `benchmark-suite.cs:137`.
- Disproof: none for the commit line.
- Remedy: name uncommitted changes, put the time in the file name, and delete the unreachable fallback. Reject `--runs 0`. Most of this goes away if the comparison is deleted; the commit line stays if `dev benchmark run` writes a report.

### RR-benchmarks-11

- Independence: different model
- Verdict: Uphold
- Checked: each in-process sample is a call that ends before the next (`metric-sample.cs:59-62`), so "both in one process" is false for samples. Fixie is pinned at 4.2.0 (`Directory.Packages.props:36`), not 4.1. The durations sentence is RR-benchmarks-03.
- Disproof: none on those two.
- Remedy: correct the text with the finding it belongs to, after the keep-or-delete decision.

## Cross-boundary

### RR-x-01

- Independence: different model
- Verdict: Uphold
- Checked: a tag miss becomes a Skipped node and a span (`test-runner.method-run.cs:48-51`, `:154-159`). A method-name filter omits (`test-filter.cs:27-28`). The Design region states the Skipped rule (`test-filter.cs:21-26`). The CI counts (267 run, 8 executed) and the ganda file were not re-counted.
- Disproof: none for the code rule. Reversing it is the contested choice the finding names.
- Remedy: omit tag misses in discovery and in the run. Keep `[Skip]` as Skipped. One line with the number removed. That also removes the span flood (RR-run-artifacts-02) and the durations flood (RR-run-artifacts-05). An exclude that removes every test then publishes nothing.

### RR-x-02

- Independence: different model
- Verdict: Uphold
- Checked: the solution build is the workflow's `dotnet` build of `timewarp-jaribu.slnx` (`workflow-command.cs:144-147`). The benchmark projects are outside that solution (RR-benchmarks-01). The two MTP files do not compile alone (RR-testing-platform-01). `run-tests.cs` is unused (RR-runner-tests-04).
- Disproof: none for the gap. "33 shebang files" was not re-counted.
- Remedy: delete what is unused first, then compile what remains on the ubuntu leg, with the step discovering the files itself.

### RR-x-03

- Independence: different model
- Verdict: Uphold
- Checked: `test-runner.class-run.cs:39-49` is a block of step comments ("Calculate stats", "Notify sink") after the Design prose, and one of them calls a method tag miss an Error, which the filter does not do (`test-filter.cs:21-26`). The same shape is at `jaribu-test-framework.cs` and `workflow-command.cs`, as cited. `git blame` was not re-run, so the 172-line count stays the synthesis figure.
- Disproof: none for the moved comments that were opened. They do not say which member they describe.
- Remedy: delete the lines that restate the code. Rewrite the ones that still say something, next to the member they mean. One pass, after the code decisions, as the synthesis orders.

### RR-x-04

- Independence: different model
- Verdict: Uphold
- Checked: `RunAllTests` takes named arguments only (`test-runner.summary.cs:85-95`). `filterTag` is one tag, including a comma; `JARIBU_FILTER_TAG` is a comma list (`test-filter.cs:12-16`). A copy that passes the variable through `filterTag` therefore treats `ci,smoke` as one tag. The 19 ganda `Program.cs` files were not re-counted.
- Disproof: none for the library side of that bug.
- Remedy: one entry point that parses the adapter's option names into the `TestRunOptions` of RR-runner-07. Replacing the copies is work in timewarp-ganda.

## Checked for a miss

These were the places a miss looked likely. They are already a finding, or they are not a defect.

- `WorkflowCommand`'s unused `IRepoCleanService` is the revision of RR-build-release-02, not a new id.
- `RunSingleTestAsync` does write spans. It does not write durations rows. That is RR-run-artifacts-10, not a second finding.
- The loose "method tag miss is an Error" line in `test-runner.class-run.cs:41` is one of the comments RR-x-03 already names.
- No forbidden edge, cycle, or public leak was seen in the files this round opened. That agrees with the synthesis.

Status: complete
