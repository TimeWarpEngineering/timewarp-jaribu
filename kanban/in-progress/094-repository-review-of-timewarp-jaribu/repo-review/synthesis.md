# Synthesis

- Snapshot: b64f65aa9 (identity in `scope.md`)
- Written by: claude-opus-5-6 / ce2a951a-e724-4689-a024-0f44e6fcea0d
- Input: all seven boundary files, 76 findings
- Method: read each boundary file in full, then read the source wherever two boundaries met or disagreed. Also
  read the macOS and ubuntu logs of CI run 51262263842, `git blame` for RR-x-03, and timewarp-ganda at
  8cc46e5e8. Nothing was built or run.
- Independence: every boundary was reviewed by claude-opus-5-6, and so was this synthesis. Agreement between
  the files is one model agreeing with itself. A finding not mentioned under "Settled here" was not re-verified.

Paths are relative to the source checkout. Files with no folder are in `source/timewarp-jaribu/`.

## Result

| | Count |
|---|---:|
| Findings from the boundaries | 76 |
| Merged into another finding | 2 |
| New findings that span boundaries | 4 |
| Open findings for challenge round 1 | 78 |

Of the 78, 23 are Violations, and four of those rest on a constructed trigger.

The four points that matter most:

1. **Some results are wrong or missing.** A slow synchronous test passes its own `[Timeout]`, and a run cancelled
   during `SetupOnce` reports success (RR-runner-01, RR-runner-02).
2. **Two dev commands do not work at all:** `dev benchmark run` and `dev slow-tests --signoz` (RR-benchmarks-01,
   RR-run-artifacts-01).
3. **Broken code merges unnoticed**, because CI does not compile the benchmarks or any test file on its own
   (RR-x-02).
4. **Three owner decisions could remove much of the code:** prove mode, the framework comparison, and how tests
   removed by a tag filter are reported (RR-tautology-07, RR-benchmarks-06, RR-x-01). They should come first,
   because about twenty other findings depend on them.

## Merged

| Merged | Into | Why |
|--------|------|-----|
| RR-runner-tests-05 | RR-runner-01 | It lists the missing tests for RR-runner-01 and RR-runner-02. Those tests belong to the fixes. Its evidence on `SetupOnce_Should_SkipBodiesAndStillCleanUpOnce` carries over to RR-runner-02 |
| RR-runner-tests-07 | RR-runner-06 | Same cause: session state is static and process-wide. The merge changes the fix; see "Session object" below |

## New findings

### RR-x-01

**Opportunity. Tests removed by a tag filter are reported as skipped tests. Leave them out, as the other filters do.**

- **Location:** `test-filter.cs:21-29`; `test-runner.class-run.cs:131-184`; `test-runner.method-run.cs:49-53`,
  `:132-163`
- **Trigger (produced):** any run with a tag filter. Name, class, uid, and tree filters omit what they do not match.
  A tag filter creates one Skipped node for each method it removes.
- **Evidence:** each such node becomes a span, a durations record, printed lines, a table row, and a message to the
  test platform.

  | Run | Tests | Ran | Reported as skipped |
  |-----|------:|----:|--------------------:|
  | macOS CI leg, run 51262263842, each of two passes | 267 | 8 | 259 |
  | Newest timewarp-ganda durations file | 4,912 | 15 | 4,897 |

  This one choice is behind three findings from two boundaries:
  - RR-run-artifacts-02: the removed tests fill the span queue, so real spans are lost.
  - RR-run-artifacts-05: 99.7% of the durations rows are these tests.
  - RR-testing-platform-04: `dotnet test` passes when a filter matches nothing, because something was "skipped".
- **Impact:** a reader cannot tell "the author skipped this" from "you did not ask for this".
- **Intent:** the `test-filter.cs` Design states the current rule. Task 030 kept it as existing behavior. Task 043
  required the class and method levels to agree, and discovery and the run to list the same nodes. Omitting on both
  sides meets both requirements. No source gives a reason to prefer Skipped over omitted.
- **Fix:** omit tests that a tag filter removes, in discovery and in the run. Keep Skipped for `[Skip]`. Print one
  line with the number removed. A method with a rejected attribute stays an Error, as task 053 decided. The class
  branch in `test-runner.class-run.cs` and the tag messages go away.
- **What changes for users:** an exclude filter that removes every test would then fail under `dotnet test`, because
  nothing ran. Searches of the org's checkouts found no consumer code that reads the tag-miss text or counts skipped
  Jaribu tests.
- **For disposition:** this reverses a stated rule, so it may be a contested choice.
- **Recurrence:** `test-runner.filter-parity.cs`, changed to expect the same omitted set on both sides.

### RR-x-02

**Opportunity. CI does not compile much of the repository's code, and that code has broken three times.**

- **Location:** `tools/dev-cli/endpoints/workflow-command.cs:137-154`; `timewarp-jaribu.slnx`;
  `tools/dev-cli/endpoints/ci-test-suite.cs:58-87`
- **Evidence:** CI builds the eight projects in the solution, the dev CLI, `run-ci-tests.cs`, and the MTP project.
  The tests also build a few fixtures. Nothing builds these:

  | Not compiled | What broke |
  |--------------|------------|
  | The five benchmark projects | RR-benchmarks-01: a package update broke `dev benchmark run`. Only the nightly job showed it |
  | The 33 test files as standalone programs | RR-testing-platform-01: two do not compile alone |
  | `run-tests.cs` | RR-runner-tests-04: task 036-003 had to repair it |

- **Checked for more:** a text comparison of the types each test file uses against its own `#:include` lines found one
  missing include, `ReleaseGate` in `mtp-review-cleanups.cs`. That confirms the second cause in
  RR-testing-platform-01. The comparison cannot find other kinds of compile error.
- **Impact:** `test-plan.md` promises that a single file runs alone, and the benchmark command is the only accepted
  proof of a performance gain. Both can break without a red check.
- **Fix:** delete what is not needed first (RR-runner-tests-04, RR-benchmarks-06). Then compile the rest on the ubuntu
  leg: the benchmark projects that stay, and each test file that carries a shebang.
- **Cost:** the in-process benchmark build took 13 seconds. Building 33 files was not measured. If it is slow, build
  only the changed files on a pull request and all of them on a schedule.
- **Recurrence:** the build step. It should find the files itself, so that a new one cannot be left out.

### RR-x-03

**Opportunity. One commit moved 172 comment lines into Design regions, away from the code they describe.**

- **Location:** 43 files, for example `test-runner.class-run.cs:39-49`,
  `tools/dev-cli/endpoints/workflow-command.cs:41-55`, and
  `source/timewarp-jaribu-testing-platform/jaribu-test-framework.cs:63-71`
- **Evidence:** commit 7ff6e98 (task 084, 2026-12-09) satisfied rule TWA0053, which allows comments only in regions.
  It added each file's inline comments as a block at the end of the Design region. `git blame` assigns all 172 lines
  to that commit. Examples: "Calculate stats", "Step 1: Clean", "Same as IOException: the collect already finished."
- **Impact:** Design regions are this repository's main record of intent. These lines no longer say which code they
  mean, and some only repeat the code. Three boundary reviews each found a few of them.
- **Fix:** go through the 43 files by hand. Delete lines that restate the code. Rewrite the useful ones to name the
  member they describe, such as the NU5026 note in `workflow-command.cs:52-55`.
- **Covers:** the loose-comment parts of RR-testing-platform-10, RR-runner-tests-11, and RR-benchmarks-11.
- **Recurrence:** none proposed. A tool cannot judge whether a comment still makes sense.

### RR-x-04

**Opportunity. The standalone runner cannot read command-line options, so timewarp-ganda parses them in 19 places.**

- **Location:** `test-runner.summary.cs:85-95`; in timewarp-ganda, `tests/*/Program.cs`
- **Evidence:** the MTP adapter reads `--filter-tag`. `RunAllTests` takes only named arguments. In timewarp-ganda, 19
  `Program.cs` files each read `JARIBU_FILTER_TAG`, search the arguments for `--filter-tag`, and call `RunAllTests`.
  Seventeen of the `Main` methods are identical.
- **Trigger (produced by the copies):** `JARIBU_FILTER_TAG=ci,smoke`. The library treats the variable as a list. The
  copies pass the whole text as `filterTag`, which means one tag named `ci,smoke`
  (`FilterTag_Should_KeepACommaInsideOneTag`). A repeated `--filter-tag` keeps only the last value, and
  `--exclude-tag` is ignored.
- **Impact:** a filter that works under `dotnet test` selects the wrong tests in those projects.
- **Fix:** add an entry point that takes the program's arguments and builds the `TestRunOptions` of RR-runner-07. Use
  the adapter's option names. Then replace the 19 copies with that call (work in timewarp-ganda).
- **Recurrence:** one parser, in the library.

## Settled here

Each row is a place where boundary files disagreed, left a question open, or proposed fixes that do not fit together.

| Question | Files | Answer |
|----------|-------|--------|
| Is the `ExperimentalFileBasedProgramEnableTransitiveDirectives` property still needed? | RR-runner-tests-04 had not tried it on the CI SDK. RR-run-artifacts-04 noted that the relaunch drops it | **Not needed.** The macOS leg runs on arm64, so the relaunch builds `run-ci-tests.cs` into a new folder without the property (`runfile-coverage.static.cs:258-266`). That build passed on 11.0.100-rc.3. Delete it from `ci-test-suite.cs:77` now. `benchmark-measure.cs:194` was not tested |
| Can one PDB reader serve both packages? | RR-tautology-01, RR-testing-platform-08 | **Only through public API.** The adapter may not use core internals (rule I1). Either core exposes a reader that the adapter's sink owns, or core's reader learns to follow `MoveNext`. If prove mode is deleted, core's reader goes too, and only the adapter's remains |
| Where should the packed packages be tested? | RR-build-release-03, RR-tautology-08, RR-tautology-06 | **In one consumer check** against the files that ship, after the pack step. It should cover a woven project and the analyzer. `ClassLibrary_Should_StayALibrary` could move there too, but it is also tagged `windows`, and only ubuntu packs. Check why before moving it |
| How should the benchmarks avoid the durations file? | RR-benchmarks-03, RR-run-artifacts-05 | If the file is written only on request, the benchmarks need no opt-out. The `JARIBU_DURATIONS` variable then goes away, and so does the on/off parsing row of RR-run-artifacts-09 |
| Reduce the child processes, or run them in one leg only? | RR-testing-platform-09, RR-runner-tests-03 | Both. Reduce first, measure again, then decide which classes leave the second leg |
| Does the check for a complete test list still work if some tests leave the shared list? | RR-runner-tests-06, RR-runner-tests-03 | Yes, if it compares the folder with both lists |

### Session object

RR-runner-06 proposed a handle over the existing static counters. RR-runner-tests-07 assumed that a test could then
have its own session. The first does not give the second:

- `RunAllTests` holds a session open for the whole suite, so a test that opens another handle never sees the count
  reach zero. It cannot observe a dispose. That is why the tests reset the global state today.
- `ConcurrentRuns_Should_KeepTheFixtureUntilEveryRunEnds` even needs the reset to make its inner runs count as
  separate from the suite.

**Combined fix:** make the session an object that owns its fixture instances and its count of active runs. The
registered fixture types stay process-wide. `SessionFixture.GetAsync` finds the current session through an
`AsyncLocal`, as the runner already does for the cancellation token. This removes the clear method, the epoch, one end
overload, and both 512-attempt loops.

Two points to design for:

- The test platform creates the session in one call and runs tests in another. The adapter must keep the session and
  enter it for each request. It cannot rely on the `AsyncLocal` value surviving between calls.
- Two separate `RunTestsAsync` calls that overlap share one fixture today. They would share it only inside a common
  session. No org repository was seen to depend on this.

## Root causes and order of work

Groups are in rank order. Within a group, IDs are in the order the work should happen.

| # | Root cause | Findings | Notes |
|---|------------|----------|-------|
| 1 | The runner has no single step that invokes, waits, and names the outcome | RR-runner-01, RR-runner-02, RR-runner-04, RR-runner-08, RR-runner-09, RR-runner-03 | One invoke helper that returns a closed outcome fixes the first four. RR-runner-09 adds a runtime skip to it. RR-runner-03 is a separate small fix |
| 2 | Tools that report nothing instead of failing | RR-run-artifacts-01, RR-run-artifacts-06 | Fix the second with the first, or the report will mix repositories |
| 3 | Code that CI does not compile | RR-benchmarks-01, RR-testing-platform-01, RR-runner-tests-04, RR-x-02, RR-benchmarks-05 | Fix the broken code, then add the check |
| 4 | Tests removed by a filter are treated as results | RR-x-01, RR-run-artifacts-02, RR-testing-platform-04, RR-run-artifacts-05, RR-runner-05 | RR-run-artifacts-02 still needs a larger queue for suites with many fast tests |
| 5 | Prove mode has known faults, and nothing runs it | RR-tautology-07, then RR-tautology-01 to 06, RR-tautology-08, RR-tautology-09, RR-testing-platform-06 | Decide RR-tautology-07 first. Deletion makes the others moot, except RR-tautology-06, which concerns the analyzer and changes with the documented setup |
| 6 | Release and CI settings that have drifted | RR-build-release-01, RR-build-release-03, RR-build-release-04, RR-build-release-02, RR-build-release-05, RR-build-release-07, RR-build-release-06 | RR-build-release-06 is work in timewarp-nuru |
| 7 | The benchmark tools do more than anyone uses | RR-benchmarks-06, then RR-benchmarks-03, RR-benchmarks-09, RR-benchmarks-02, RR-benchmarks-04, RR-benchmarks-07, RR-benchmarks-08, RR-benchmarks-10 | Decide RR-benchmarks-06 first. RR-benchmarks-03 and part of RR-benchmarks-09 remain either way |
| 8 | Tests that check nothing, or check the same thing repeatedly | RR-runner-tests-01, RR-runner-tests-02, RR-testing-platform-02, RR-testing-platform-09, RR-runner-tests-03, RR-run-artifacts-03, RR-runner-tests-06, RR-runner-tests-09 | One shared child launcher serves RR-testing-platform-02 and RR-testing-platform-09 |
| 9 | Entry points and session state that callers must work around | RR-runner-07, RR-x-04, RR-runner-06, RR-runner-tests-08, RR-run-artifacts-07, RR-run-artifacts-04 | The options record comes first, because the argument parser builds it |
| 10 | Code with no effect or no caller | RR-testing-platform-03, RR-testing-platform-05, RR-testing-platform-07, RR-runner-10, RR-runner-12, RR-testing-platform-08, RR-run-artifacts-09, RR-build-release-08, RR-build-release-09 | RR-runner-12 needs its measurement first. RR-runner-09 and RR-runner-10 delete the `TestHelpers` lines that one row of RR-runner-tests-09 would merge |
| 11 | Questions no intent source answers | RR-runner-11, RR-run-artifacts-08, RR-runner-tests-10, RR-runner-13 | See the next section |
| 12 | Documents that copy facts from the code | RR-x-03, RR-runner-14, RR-testing-platform-10, RR-tautology-10, RR-run-artifacts-10, RR-build-release-10, RR-runner-tests-11, RR-benchmarks-11 | One documentation task, last, because groups 4, 5, and 7 change what the text should say |

## Decisions for the owner

These cannot be settled by reading code. Disposition decides how to route each one.

| Decision | Finding | Recommendation so far |
|----------|---------|-----------------------|
| Run prove mode in a gate, or delete it | RR-tautology-07 | Run it once on this repository. Delete it if it finds nothing worth fixing |
| Keep or delete the comparison with other frameworks | RR-benchmarks-06 | Delete |
| Omit tests that a tag filter removes | RR-x-01 | Omit |
| What "proved" means | RR-tautology-02 | Only if prove mode stays |
| Publish without waiting for macOS | RR-build-release-04 | Yes; report that leg separately |
| Write the durations file only on request | RR-run-artifacts-05 | Yes |
| Run child-process tests in one leg | RR-runner-tests-03 | Yes, after reducing them |
| Replace the nightly benchmark with a pull-request build | RR-benchmarks-05 | Yes |
| Keep Shouldly, the exporter, and Amuru as dependencies of the core package | RR-runner-11, RR-run-artifacts-08 | Drop Shouldly. No recommendation on the others |
| Give a test body the run's cancellation token | RR-runner-tests-10 | Yes |
| Discover tests inherited from a base class | RR-runner-13 | None |

Two evidence gaps in `architecture.md` have no finding. G1 asks whether core may ever reference
Microsoft.Testing.Platform. It does not today, so there is nothing to fix. G4 asks whether tests may compile dev CLI
sources. No harm from that was found.

## Architecture

The boundary reviews found no forbidden edge, compiled cycle, or transitive leak, which agrees with
`architecture.md`. The proposals that would change the diagram are deleting the instrumenter (RR-tautology-07), the
benchmark hosts (RR-benchmarks-06), and the Shouldly reference (RR-runner-11), and possibly a separate package for
export and coverage (RR-run-artifacts-08).

Status: complete
