# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 69c738594acd6ed604a86581d30e17ffd49b10e4..8c673e114f982e3c328eb93d2387ba4f77bb07d2
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: benchmarks/jaribu/in-process/jaribu-runner-bench.cs:36

Violation. A current caller of the removed API was left behind, so the in-process benchmark no longer compiles. Trigger (produced): line 36 has `long epoch = TestRunner.BeginTestSession();` and line 49 has `TestRunner.EndTestSessionAsync(epoch)`. BeginTestSession now returns TestSession, and the only EndTestSessionAsync takes a TestSession. jaribu-in-process.csproj references source/timewarp-jaribu directly, so it picks up the new API. Impact: the pull request CI step 'Compile benchmarks and standalone tests' (.github/workflows/workflow.yml:88-95) builds this project first and will fail. `dev benchmark run` and the nightly benchmark job break too. `./bin/dev build` misses it because the benchmarks are not in the slnx. Found by reading the code; no build was run. Fix: use `await using TestSession testSession = TestRunner.BeginTestSession();` in Fixtures() and delete the try/finally and the epoch. Then build that one project and record the result under `### How to validate`. Recurrence: the existing CI compile step already catches this.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-jaribu-testing-platform/jaribu-test-framework.cs:167

Opportunity. No test covers the adapter's new session handling, which the synthesis names as a point to design for: keep the session and enter it for each request. The only direct JaribuTestFramework tests (mtp-review-cleanups.cs:149 and :163) send an unsupported request and never call CreateTestSessionAsync. No MTP test or the mtp-validation project uses a session fixture. Trigger (produced): if the Enter call is lost or the session is null, each class run silently gets its own standalone session. Fixtures are then created and disposed per class, and every current test still passes. Impact: an expensive shared fixture such as an Aspire host would boot once per class under `dotnet test` with no failure. Fix: add one adapter test that calls CreateTestSessionAsync, runs two registered classes that use the same session fixture through ExecuteRequestAsync, then calls CloseTestSessionAsync. Assert one create, no dispose before close, and one dispose after close. A `dotnet test` validation case with the same assertions also works. Recurrence: that test.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-jaribu/test-session.cs:123

Violation of the earlier diagnostic behavior, low impact. When cancellation arrives after a fixture has already failed to dispose, that failure is lost. Trigger (produced): the newest fixture's DisposeAsync faults and is added to `errors`, then Ctrl-C fires while an older fixture is still disposing. `cancelled` becomes true and line 126 throws a bare OperationCanceledException, so `errors` is discarded. A fixture whose dispose faults immediately after the token fired is lost the same way when another one is still pending. Before this change, ObserveSessionDisposes passed every returned dispose task to ObserveAbandoned, which wrote its fault to Trace. Impact: the reason a container or host was not cleaned up disappears, because callers swallow the OperationCanceledException. Fix: before throwing for cancellation, write each collected error with Trace.TraceError, or attach the errors as the inner exception and trace them where the cancellation is swallowed. Also state the cancellation rule in the test-session.cs Design region: a cancelled end still enters every DisposeAsync. That reason was deleted with session-fixture.end.cs. Recurrence: a cancellation test with one faulting fixture and one blocked fixture that asserts the fault is traced.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: tests/timewarp-jaribu/single-file-tests/core/test-runner.session-fixture.cs:10

Opportunity. Comments and one document line are stale or damaged after this change. (1) test-runner.session-fixture.cs:10 now reads 'nesting (outerCountingSessionFixture session share)'; a rename replaced the word 'outer'. (2) jaribu-test-framework.cs Design still says 'The outermost close clears MethodSourceLocation caches', but the nesting check is gone and every close clears them. (3) test-runner.class-run.cs:4 still says 'a run lease'. (4) test-runner.cs:64 says 'ownsSession teardown catches EndSessionAsync', a method that no longer exists. (5) `ownsSession` at test-runner.class-run.cs:83 now always starts true and only means 'not released yet', so its name misleads. (6) The readme.md contract table still says session end 'Starts disposal in reverse creation order', while the lifetime text says each dispose is awaited. Impact: a reader is told about leases, nesting and methods that were deleted. Fix: correct the five texts and rename the flag to something like `sessionReleased` with the logic inverted. Recurrence: none proposed.

## Reviewer summary

I reviewed commit 8c673e1 against task 112. The core change does what the card asks:
- A `TestSession` object owns its fixtures and its count of active runs.
- `SessionFixture.GetAsync` finds the session through an `AsyncLocal`.
- The adapter keeps its session and enters it for each request.
- Fixtures are disposed one at a time, newest first. When the token fires, the rest are started without waiting.
- The clear method, the epoch, the extra end overload and both 512-attempt loops are gone.

The implementer's restatement matches the task, so there is no misread to record.

A fix pass is needed for four open findings:
- **M1 (bug):** the in-process benchmark still calls the deleted `long` epoch API. It cannot compile, and the pull request CI step that builds the benchmarks will fail.
- **M2 (suggestion):** no test covers the adapter sharing its session across requests.
- **M3 (suggestion):** a dispose failure that happens before a cancel is now dropped without a trace.
- **M4 (nit):** several comments still describe the old design, and one was damaged by a rename.

I ran no build, tests or audit. M1 comes from reading the call site, its project reference and the new method signatures. The recorded results add up to 71 passing tests across five files, but they do not cover the benchmark build. I added a round 1 note under Results in `work.md` and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
