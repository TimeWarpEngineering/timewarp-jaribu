# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 69c738594acd6ed604a86581d30e17ffd49b10e4..8c673e114f982e3c328eb93d2387ba4f77bb07d2
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: benchmarks/jaribu/in-process/jaribu-runner-bench.cs:36

Violation. A current caller of the removed API was left behind, so the in-process benchmark no longer compiles. Trigger (produced): line 36 has `long epoch = TestRunner.BeginTestSession();` and line 49 has `TestRunner.EndTestSessionAsync(epoch)`. BeginTestSession now returns TestSession, and the only EndTestSessionAsync takes a TestSession. jaribu-in-process.csproj references source/timewarp-jaribu directly, so it picks up the new API. Impact: the pull request CI step 'Compile benchmarks and standalone tests' (.github/workflows/workflow.yml:88-95) builds this project first and will fail. `dev benchmark run` and the nightly benchmark job break too. `./bin/dev build` misses it because the benchmarks are not in the slnx. Found by reading the code; no build was run. Fix: use `await using TestSession testSession = TestRunner.BeginTestSession();` in Fixtures() and delete the try/finally and the epoch. Then build that one project and record the result under `### How to validate`. Recurrence: the existing CI compile step already catches this.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-jaribu-testing-platform/jaribu-test-framework.cs:167

Opportunity. No test covers the adapter's new session handling, which the synthesis names as a point to design for: keep the session and enter it for each request. The only direct JaribuTestFramework tests (mtp-review-cleanups.cs:149 and :163) send an unsupported request and never call CreateTestSessionAsync. No MTP test or the mtp-validation project uses a session fixture. Trigger (produced): if the Enter call is lost or the session is null, each class run silently gets its own standalone session. Fixtures are then created and disposed per class, and every current test still passes. Impact: an expensive shared fixture such as an Aspire host would boot once per class under `dotnet test` with no failure. Fix: add one adapter test that calls CreateTestSessionAsync, runs two registered classes that use the same session fixture through ExecuteRequestAsync, then calls CloseTestSessionAsync. Assert one create, no dispose before close, and one dispose after close. A `dotnet test` validation case with the same assertions also works. Recurrence: that test.

### M3 — Severity: suggestion — Status: open

- Location: source/timewarp-jaribu/test-session.cs:123

Violation of the earlier diagnostic behavior, low impact. When cancellation arrives after a fixture has already failed to dispose, that failure is lost. Trigger (produced): the newest fixture's DisposeAsync faults and is added to `errors`, then Ctrl-C fires while an older fixture is still disposing. `cancelled` becomes true and line 126 throws a bare OperationCanceledException, so `errors` is discarded. A fixture whose dispose faults immediately after the token fired is lost the same way when another one is still pending. Before this change, ObserveSessionDisposes passed every returned dispose task to ObserveAbandoned, which wrote its fault to Trace. Impact: the reason a container or host was not cleaned up disappears, because callers swallow the OperationCanceledException. Fix: before throwing for cancellation, write each collected error with Trace.TraceError, or attach the errors as the inner exception and trace them where the cancellation is swallowed. Also state the cancellation rule in the test-session.cs Design region: a cancelled end still enters every DisposeAsync. That reason was deleted with session-fixture.end.cs. Recurrence: a cancellation test with one faulting fixture and one blocked fixture that asserts the fault is traced.

### M4 — Severity: nit — Status: open

- Location: tests/timewarp-jaribu/single-file-tests/core/test-runner.session-fixture.cs:10

Opportunity. Comments and one document line are stale or damaged after this change. (1) test-runner.session-fixture.cs:10 now reads 'nesting (outerCountingSessionFixture session share)'; a rename replaced the word 'outer'. (2) jaribu-test-framework.cs Design still says 'The outermost close clears MethodSourceLocation caches', but the nesting check is gone and every close clears them. (3) test-runner.class-run.cs:4 still says 'a run lease'. (4) test-runner.cs:64 says 'ownsSession teardown catches EndSessionAsync', a method that no longer exists. (5) `ownsSession` at test-runner.class-run.cs:83 now always starts true and only means 'not released yet', so its name misleads. (6) The readme.md contract table still says session end 'Starts disposal in reverse creation order', while the lifetime text says each dispose is awaited. Impact: a reader is told about leases, nesting and methods that were deleted. Fix: correct the five texts and rename the flag to something like `sessionReleased` with the logic inverted. Recurrence: none proposed.

## Reviewer notes

Reviewed the full diff from 69c7385 to 8c673e1: the new TestSession files, SessionFixture, the class-run, summary, hooks and registration callers, the MTP adapter, all changed tests, the readme and skill, and every remaining caller of the session API in the repository. I also read the Session object section of the task 094 synthesis and task 113.

The session logic holds up. The reference count and the once-only host end are guarded by one lock. The ambient session is restored synchronously, so it flows back to the caller. A standalone run's session does not leak out of its async method. Nested creation orders dependencies correctly for reverse disposal. A create that outlives its session disposes the orphan. Sequential disposal and the cancelled path match the card, and the yielding fixture test proves the wait. Leaving TreeNodeFilterCapability and the slash escaping in place is correct, because task 113 names them.

The tests that were removed covered deleted API (clear, epoch, unbalanced end), so they are not weakened checks. SessionEndDuringCreate now expects success because a run keeps its session alive, and the work.md notes say so.

Problems found: a benchmark caller that no longer compiles (M1), no adapter session test (M2), dispose errors lost on cancellation (M3), and stale comments (M4). The recorded results cover the changed tests but not the benchmark project. No targeted command was needed, and no gates were run.
