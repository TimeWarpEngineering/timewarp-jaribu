# Recommendations

- Snapshot: b64f65aa9 (identity in `scope.md`)
- Written by: claude-opus-5-6 / 7115fc6c-8287-4739-af59-0498cd23b47b (2026-12-26)
- Built from the 63 `Accept`, 3 `Revise`, and 12 `Escalate` rows of `disposition.md`, with its **Revised findings**
  text for the three revised ones.
- This list is a proposal. Nothing has been filed or changed.
- **Not double-checked:** 0. **Correction not confirmed:** 0 by the host's count. The final wording of RR-runner-02 (T3)
  and RR-tautology-05 (T35) was compared with the source, but no second challenger checked it.
- **Coverage:** partial. `assets/` was skipped, and two files were sampled (`coverage.md`).

T1 to T30 can start now. T31 to T50 depend on an answer from the owner.

**Start with T1, T2, T3, T4, and T7.** T1 and T7 repair two commands that do not work. T2 makes CI use the released SDK.
T3 and T4 correct wrong test results.

**Answer Q1, Q2, and Q4 first.** They decide the most other work.

## Tasks that can start now

"Released" means that a package with the change is published, because the task is in another repository.

| # | Repo | Task | Depends on | Findings |
|---|------|------|------------|----------|
| T1 | timewarp-jaribu | Make `dev benchmark run` compile, and stop it exporting spans | none | RR-benchmarks-01, RR-benchmarks-03 |
| T2 | timewarp-jaribu | Use the released .NET 11 SDK in CI | none | RR-build-release-01 |
| T3 | timewarp-jaribu | Report tests as Cancelled when the run is cancelled during `SetupOnce` | none | RR-runner-02 |
| T4 | timewarp-jaribu | Start, time, and judge every test and hook in one helper | T3 | RR-runner-01, RR-runner-04, RR-runner-08 |
| T5 | timewarp-jaribu | Let a test skip itself while it runs | T4 | RR-runner-09 |
| T6 | timewarp-amuru | Replace the seven `TestSkipped` calls with the new skip | T5 released | RR-runner-09 |
| T7 | timewarp-jaribu | Repair `dev slow-tests --signoz`, and record the repository on each span | none | RR-run-artifacts-01, RR-run-artifacts-06 |
| T8 | timewarp-jaribu | Stop large runs from losing test spans | none | RR-run-artifacts-02 |
| T9 | timewarp-jaribu | Isolate the coverage tests' temp folder, and delete duplicates near them | none | RR-run-artifacts-03, RR-run-artifacts-09 |
| T10 | timewarp-jaribu | Make every test file compile on its own, and delete `run-tests.cs` | none | RR-testing-platform-01, RR-runner-tests-04 |
| T11 | timewarp-jaribu | Compile the benchmarks and standalone test files on every pull request | T1, T10 | RR-x-02 |
| T12 | timewarp-jaribu | Start child `dotnet test` processes from one launcher, and start fewer | T10 | RR-testing-platform-02, RR-testing-platform-09 |
| T13 | timewarp-jaribu | Delete tests that check nothing or repeat another test | none | RR-runner-tests-01, RR-runner-tests-09 |
| T14 | timewarp-jaribu | Run Jaribu's analyzer on its own tests, and detect a missing test file | T13 | RR-runner-tests-02, RR-runner-tests-06 |
| T15 | timewarp-jaribu | Delete runner members that nothing calls | none | RR-runner-10 |
| T16 | timewarp-jaribu | Pass run settings as one options record | T15 | RR-runner-07 |
| T17 | timewarp-jaribu | Let the standalone runner read command-line options | T16 | RR-x-04 |
| T18 | timewarp-jaribu | Add `RegisterTests(Type)` and one shared collecting sink | none | RR-runner-tests-08 |
| T19 | timewarp-ganda | Delete 19 option parsers and the reflection-based test registration | T17 and T18 released | RR-x-04, RR-runner-tests-08 |
| T20 | timewarp-jaribu | Make the test session an object, and dispose its fixtures in order | T4 | RR-runner-06, RR-runner-03, RR-testing-platform-07 |
| T21 | timewarp-jaribu | Delete test-platform adapter code that has no effect or no user | none | RR-testing-platform-03, RR-testing-platform-05, RR-testing-platform-07 |
| T22 | timewarp-jaribu | Make the coverage relaunch a public call | none | RR-run-artifacts-07, RR-run-artifacts-04 |
| T23 | timewarp-nuru | Replace two copied relaunch checks with that call | T22 released | RR-run-artifacts-07 |
| T24 | timewarp-jaribu | Delete build, release, and style settings that are redundant or do nothing | none | RR-build-release-02, RR-build-release-05, RR-build-release-08, RR-build-release-09 |
| T25 | timewarp-jaribu | Check the contents of the packages that ship | none | RR-build-release-03, RR-tautology-06 |
| T26 | timewarp-jaribu | Stop making packages in every build | T25 | RR-build-release-07 |
| T27 | timewarp-nuru | Move the shared release steps into `TimeWarp.Nuru.DevCli` | none | RR-build-release-06 |
| T28 | timewarp-jaribu | Use the shared release steps | T24, T27 released | RR-build-release-06 |
| T29 | timewarp-jaribu | Measure whether the `[Input]` order decoder changes anything | none | RR-runner-12 |
| T30 | timewarp-jaribu | Correct the documents that no open question affects | T25 | RR-runner-14, RR-testing-platform-10, RR-build-release-10 |

Each task updates the documents that describe what it changes. T30 and T49 cover only statements that are wrong today.

## Questions for the owner

| # | Question | Recommended | Tasks that depend on it |
|---|----------|-------------|-------------------------|
| Q1 | When a tag filter removes a test, should Jaribu leave it out of the results, as its other filters do, instead of reporting it as skipped? In one macOS CI pass, 259 of 267 results were such tests. | Yes | T31, T32 |
| Q2 | Should Jaribu keep prove mode, which breaks the method a test claims to check and expects the test to fail? No script or workflow turns it on. | Run it once on this repository. Delete it if it finds no weak test worth fixing | T33, T34, T35, T36, T37, T49 |
| Q3 | If prove mode stays, must a test fail on a wrong returned value to count as proved? Today a test that only calls the method, and asserts nothing, also counts. | None. The cheap choice is to keep the check and rename its result | T36 |
| Q4 | Does anyone still need `dev framework-compare`, which times Jaribu against Fixie, TUnit, and xunit, or should it be deleted? | Delete it: about 2,000 lines and five packages | T38, T39, T40, T49 |
| Q5 | Should Jaribu write its file of test durations only when `JARIBU_DURATIONS_PATH` is set? Today every run writes one, and nothing deletes them. | Yes | T41, T49 |
| Q6 | Should packages be published without waiting for the macOS tests? GitHub supplied no macOS runner in 5 of 52 runs, and each time that blocked the run. | Yes. Report the macOS result separately | T42 |
| Q7 | Should the tests that start child processes run once in each `dev test` instead of twice? `dotnet test` on its own would then no longer run them. | Yes | T43 |
| Q8 | Should the nightly benchmark job be deleted once pull requests build the benchmark projects? It failed in 30 of its 42 runs. | Yes | T44, T49 |
| Q9 | Should the core package drop its reference to Shouldly, which it never uses? | Yes. Every org repository found to use Shouldly references it directly | T45 |
| Q10 | Should the telemetry exporter and Amuru move out of the core package, so that not every consumer receives them? | None. No one was found to have complained about them | T46 |
| Q11 | Should a test be able to read the run's cancellation token, so that it can stop early? | Yes | T47, T49 |
| Q12 | Should tests declared on a base class run in the classes that inherit from it? Today they are ignored without a warning, and no org repository has any. | None | T48 |

## Tasks that depend on an answer

"If yes" and "if no" refer to the question in the third column.

| # | Repo | Question | Task | Depends on | Findings |
|---|------|----------|------|------------|----------|
| T31 | timewarp-jaribu | Q1 | If yes: leave out tests that a tag filter removes. If no: fail a `dotnet test` run whose tag matches nothing | none | RR-x-01, RR-testing-platform-04, RR-run-artifacts-02 |
| T32 | timewarp-jaribu | Q1, either answer | Decide once whether each test runs, is skipped, or is rejected | T16, T31 | RR-runner-05 |
| T33 | timewarp-jaribu | Q2, unless the answer is to delete it now | Run prove mode once on this repository and record what it finds | none | RR-tautology-07 |
| T34 | timewarp-jaribu | Q2, if deleted | Delete prove mode, per-test coverage, the instrumenter, and `[Proves]` | T33, unless skipped | RR-tautology-07 |
| T35 | timewarp-jaribu | Q2, if kept | Fix prove mode and run it in a scheduled job | T33 | RR-tautology-01, RR-tautology-03, RR-tautology-04, RR-tautology-05, RR-tautology-07, RR-tautology-08, RR-tautology-09, RR-testing-platform-06 |
| T36 | timewarp-jaribu | Q3, only if Q2 keeps prove mode | Make "proved" mean what the owner decides | T35 | RR-tautology-02 |
| T37 | timewarp-jaribu | Q2, either answer | Give source locations one owner | T34 or T35 | RR-testing-platform-08 |
| T38 | timewarp-jaribu | Q4, if deleted | Delete the comparison with other test frameworks | T1 | RR-benchmarks-06, RR-benchmarks-02, RR-benchmarks-10 |
| T39 | timewarp-jaribu | Q4, if kept | Make the comparison finish and report correct numbers | T1 | RR-benchmarks-02, RR-benchmarks-03, RR-benchmarks-04, RR-benchmarks-06, RR-benchmarks-07, RR-benchmarks-08, RR-benchmarks-10 |
| T40 | timewarp-jaribu | Q4, either answer | Keep one list of benchmark workloads | T38 or T39 | RR-benchmarks-09 |
| T41 | timewarp-jaribu | Q5 | If yes: write the durations file only on request. If no: limit what it keeps | none | RR-run-artifacts-05, RR-run-artifacts-09, RR-benchmarks-03 |
| T42 | timewarp-jaribu | Q6, if yes | Publish without waiting for macOS | none | RR-build-release-04 |
| T43 | timewarp-jaribu | Q7, if yes | Run the child-process tests in one test leg only | T12, T14 | RR-runner-tests-03 |
| T44 | timewarp-jaribu | Q8, if yes | Delete the nightly benchmark job | T11 | RR-benchmarks-05 |
| T45 | timewarp-jaribu | Q9 | If yes: delete the Shouldly reference. If no: record why it stays | none | RR-runner-11 |
| T46 | timewarp-jaribu | Q10 | If yes: move telemetry export and the coverage relaunch to their own package. If no: record why they stay | T22 | RR-run-artifacts-08 |
| T47 | timewarp-jaribu | Q11 | If yes: let a test read the cancellation token. If no: remove the advice that needs it | T4 | RR-runner-tests-10 |
| T48 | timewarp-jaribu | Q12 | Run inherited tests, or warn about them | none | RR-runner-13 |
| T49 | timewarp-jaribu | Q2, Q4, Q5, Q8, Q11 | Correct the documents that the answers affect | the chosen tasks for those questions | RR-tautology-10, RR-run-artifacts-10, RR-runner-tests-11, RR-benchmarks-11 |
| T50 | timewarp-jaribu | none, but it comes last | Tidy the comments that were moved into Design regions | every other chosen task in this repository | RR-x-03 |

## Decisions that come with a task

Approving these tasks also approves a change to something recorded earlier:

- **T13** deletes six tests that pass today. Other tests cover each behavior.
- **T31** (yes) reverses the rule in the Design region of `test-filter.cs`. An exclude filter that removes every test
  would then fail under `dotnet test`, because nothing ran.
- **T41** (yes) reverses task 076, which asked for a durations file on every run.
- **T42** reverses task 074: publish only after every leg passes.
- **T43** changes the Design region of `ci-test-suite.cs`, which says both legs run one set.
- **T44** reverses tasks 040 and 063, which asked for the nightly job and kept it.
- **T5, T15, T16, T20, T21, T34, and T41** change or remove public API or settings. The packages are beta, so this is
  allowed.

## Details: tasks that can start now

Each finding's evidence is linked from its row in `findings.md`. Library files with no folder are in
`source/timewarp-jaribu/`, and dev CLI files with no folder are in `tools/dev-cli/endpoints/`.

### T1. Make `dev benchmark run` compile, and stop it exporting spans

- Rename the lambda parameter `bench` to `jaribuRunnerBench` in
  `benchmarks/jaribu/in-process/metric-sample.cs:72-77`.
- At the start of `benchmarks/jaribu/in-process/program.cs`, clear `OTEL_EXPORTER_OTLP_ENDPOINT`.
- The benchmarks also time the durations file. If Q5 is yes, T41 removes that. Until then, set
  `JARIBU_DURATIONS=0` in the same place.
- **Done when** `dev benchmark run` completes for all six names. A `--base` commit from 286b71bc8 up to this fix still
  fails, because the base side is built from its own files.

### T2. Use the released .NET 11 SDK in CI

- Delete `dotnet-quality: 'preview'` at `.github/workflows/workflow.yml:75` and `:218`, and at
  `.github/workflows/benchmark.yml:34`.
- **Done when** the CI log shows a released 11.0 SDK.

### T3. Report tests as Cancelled when the run is cancelled during `SetupOnce`

- At `test-runner.method-run.cs:69-73`, report the method's selected cases as Cancelled through
  `ReportCasesFailedDueToHookAsync`. `Success` then becomes false by itself. Do not add a `Cancelled` field.
- Keep the separate token checks. They cover a cancel before any case is selected, or between methods.
- **Done when** `SetupOnce_Should_SkipBodiesAndStillCleanUpOnce` also asserts the Cancelled results and
  `Success == false`, using a collecting sink.

### T4. Start, time, and judge every test and hook in one helper

- The helper takes a timestamp before `Invoke` and gives the wait only the time that is left. Use it for the test body,
  the hooks, and fixture creation (`CreateAsync`).
- A body that finishes after its limit is Timeout. A method that returns no task is Error.
- The helper returns a closed outcome: Completed, Failed, FixtureFailed, TimedOut, or Cancelled. Map it to a result state
  once. Delete `FailureMark` and the lookup of a hook by its name.
- The runner still cannot interrupt a blocked thread. Keep that sentence in the Design region.
- **Done when** tests cover a synchronous body that exceeds its `[Timeout]`, and a body that returns null.

### T5. Let a test skip itself while it runs

- Add `TestRunner.Skip(reason)`, which ends the test as Skipped through the outcome from T4.
- Delete `TestHelpers.TestSkipped`. It prints SKIPPED while the test passes.
- **Done when** a test that skips itself counts as Skipped in the node, the totals, and the durations record.

### T6. Replace the seven `TestSkipped` calls (timewarp-amuru)

- Move the calls to the new skip in the same change that updates the Jaribu package, because the old method is gone.
- The challenger did not reopen these seven sites. Search for them again first.

### T7. Repair `dev slow-tests --signoz`, and record the repository on each span

1. Save a live SigNoz response and make it the test fixture. This confirms the finding, which rests on SigNoz's public
   source and not on a query.
2. Read columns by `columnType` and `aggregationIndex` instead of by name (`slow-tests-signoz.cs:390-399`,
   `:443-450`). Throw when an expected column is missing.
3. Add the repository name to the exported resource (`jaribu-telemetry.export.cs:117-121`), and filter on it. Without
   this, the repaired report mixes every repository's tests.

### T8. Stop large runs from losing test spans

- Raise the exporter's queue limit (`jaribu-telemetry.export.cs:123-127`), which is 2,048 spans today.
- T31 can later remove most of the spans. The larger queue is still needed for suites with many fast tests.
- **Done when** a test sends more than 2,048 cases to `TelemetryListener` and all of them arrive.

### T9. Isolate the coverage tests' temp folder, and delete duplicates near them

- Give each process its own folder in `test-runner.runfile-coverage.fake-dotnet.cs:22-39`, and delete it afterwards. Two
  worktrees that test at the same time share one folder today.
- Read the durations file in tests with `SlowTestReport.Read`, and delete the second reader in
  `test-runner.durations.cs`. Delete the temp files that those tests leave behind.
- Delete the two pass-through methods at `jaribu-telemetry.cs:275-283`.
- The on/off parsing in RR-run-artifacts-09 belongs to T41.

### T10. Make every test file compile on its own, and delete `run-tests.cs`

- Build `mtp-node-identity.cs` and `mtp-review-cleanups.cs` alone first, to confirm the errors.
- Set the four opt-out properties once, in a `Directory.Build.props` under `single-file-tests/`. Delete the copy in
  `test-runner.tautology.cs`. Add the missing `#:include` for `ReleaseGate` to `mtp-review-cleanups.cs`.
- Delete `multi-file-runners/run-tests.cs`, its `InternalsVisibleTo` line, and its mentions in `agent.md` and
  `test-plan.md`. Point `agent.md` at `dev test`.
- Delete the property at `ci-test-suite.cs:77`. Leave `benchmark-measure.cs:194`, which nobody has checked.

### T11. Compile the benchmarks and standalone test files on every pull request

- On the ubuntu leg, build the benchmark projects and each test file that has a shebang line. Let the step find the files
  itself, so that a new one cannot be left out.
- If Q4 deletes the comparison, only the in-process benchmark project remains.
- Measure the time for the test files, which is not known. If it is too slow, build only the changed files on a pull
  request and all of them on a schedule.

### T12. Start child `dotnet test` processes from one launcher, and start fewer

- Use one launcher for the three MTP test files. It clears `JARIBU_FILTER_TAG` and `JARIBU_EXCLUDE_TAG` unless the call
  sets them, and gives each child a deadline.
- Build the validation project once per leg, then pass `--no-build`.
- Keep the harness's exact node tables. Delete the looser duplicates in `mtp-node-identity.cs`.
- **Done when** `dev test --filter-tag Jaribu` passes. Record the time before and after, because T43 needs it.

### T13. Delete tests that check nothing or repeat another test

- Delete the six tests at `test-runner.tag-filtering.cs:29-69`, which only print a line. RR-runner-tests-01 names the test
  that covers each behavior. Correct the file's Purpose.
- Repair `FilterTag_Should_IncludeMatchingClasses`. Neither of its two classes is removed by the filter:
  `SampleTestClassA` has no tag, and a class with no tag matches every filter (`test-filter.cs:313-317`). Add a class with
  a different tag and assert that none of its tests ran. That holds for either answer to Q1. This detail was found while
  writing this file, and nobody has challenged it.
- Merge the duplicate pairs listed in RR-runner-tests-09, and keep the exit-code check. T15 deletes the `TestHelpers`
  pair.

### T14. Run Jaribu's analyzer on its own tests, and detect a missing test file

- Add the analyzer project to `tests/Directory.Build.props` as an analyzer reference. Suppress its rules on fixture
  classes that are empty on purpose. The number of reports is unknown until the first build.
- Replace the six names in `test-runner.runner-guards.cs:261-272` with a test that compares the files under
  `single-file-tests/` with the CI lists. Compare with both lists, so that it still works after T43.

### T15. Delete runner members that nothing calls

- Delete the members in the RR-runner-10 table, including the old five-argument `RunAllTests`,
  `TestHelpers.TestPassed`, and `TestHelpers.TestFailed`, with the tests that only cover them.
- Call `IsHookName` in `DiscoverTests` instead of repeating its list.

### T16. Pass run settings as one options record

- Add `TestRunOptions` with one include list and one exclude list. Resolve the tags once, at the outermost call.
- Callers found by the review: timewarp-ganda (`filterTag`, `allowEmpty`), timewarp-nuru (`allowEmpty`), and this
  repository. They change when they update the package.

### T17. Let the standalone runner read command-line options

- Add an entry point that takes the program's arguments and builds `TestRunOptions`. Use the option names of the MTP
  adapter, including `--exclude-tag` and repeated options.
- **Done when** `JARIBU_FILTER_TAG=ci,smoke` selects both tags through the new entry point.

### T18. Add `RegisterTests(Type)` and one shared collecting sink

- Let the generic form call the new overload.
- Put one collecting sink and one "run with an isolated registry" helper in a shared test file. Each test file that uses
  them must include that file, so that it still runs alone (T10).

### T19. Delete 19 option parsers and the reflection-based test registration (timewarp-ganda)

- Call the entry point from T17 in each `tests/*/Program.cs`.
- Replace the reflection in `tests/timewarp-ganda-tests/jaribu-registration.cs` with `RegisterTests(Type)` from T18.

### T20. Make the test session an object, and dispose its fixtures in order

- Follow **Session object** in `synthesis.md`, not the handle proposed in the boundary file. A session owns its fixture
  instances and its count of active runs. `SessionFixture.GetAsync` finds the current one through an `AsyncLocal`.
- The adapter must keep the session and enter it for each request. This replaces its stack of session numbers.
- Delete the clear method, `ClearEpoch`, one `EndTestSessionAsync` overload, and both 512-attempt loops in the tests.
- Wait for each fixture's dispose before starting the next. When the token fires, start the rest without waiting.
- **Done when** a test creates and disposes its own session, and a fixture that yields during dispose finishes before the
  next one starts.

### T21. Delete test-platform adapter code that has no effect or no user

- The fallback for SDK 10, with its harness filter. Change the test to expect one warning and no skipped nodes.
- `EnableJaribuRunner`, its part of the sandbox test, and its readme section.
- `TreeNodeFilterCapability`, the escaping of `/` in `mtp-tree-filter.cs:102-110`, and the second copy of the case
  predicate. The session stack belongs to T20.

### T22. Make the coverage relaunch a public call

- It returns the child's exit code, or null when the caller should carry on.
- Pass the current build configuration to the child, or state the limit in the readme. Only a runner started with
  `-c Release` needs this, and no org runner was found that does so.

### T23. Replace two copied relaunch checks (timewarp-nuru)

- They are in `tests/ci-tests/run-ci-tests.cs:54-59` and `tests/ci-standalone/run-standalone-tests.cs:39-44`. The
  challenger did not reopen them, so check them first.

### T24. Delete build, release, and style settings that are redundant or do nothing

- Delete the `--clean` option and its helper from `build-command.cs`. Delete the clean step, its step numbering, and the
  unused `RepoCleanService` field and constructor parameter from `workflow-command.cs`. Keep the service registration at
  `tools/dev-cli/dev.cs:42`, because `dev clean` uses it.
- Replace the code in the RR-build-release-05 table with the shared DevCli or .NET versions. The challenger checked only
  the root fallback and the API key rule, so compare each of the others before deleting it.
- Pin `dotnet-coverage` at the version of the matching library (`workflow.yml:85`). Delete three unused properties from
  `msbuild/repository.props`. Shorten `verify-samples`; the audit requires the command to exist.
- In `.editorconfig`, delete the naming block that IDE1006 turns off, the unused analyzer keys, and the repeated keys. To
  enforce naming instead, turn IDE1006 on and fix what it reports.

### T25. Check the contents of the packages that ship

- Call DevCli's `NupkgLayoutCheck.FindMissing` for both packages in `VerifyPackages`.
- After the pack step, build one small consumer against `artifacts/packages`. It checks that the analyzer runs. It also
  covers an instrumented project unless T34 deletes that feature.
- Add `ExcludeAssets="analyzers"` to the package reference shown in `documentation/tautology.md:9-11` and in the skill.
- `ClassLibrary_Should_StayALibrary` could move here. Find out first why it is tagged `windows`, because only ubuntu packs.

### T26. Stop making packages in every build

- Remove `GeneratePackageOnBuild` (`source/Directory.Build.props:9`), and use `dotnet pack` in the pack step. Read the
  NU5026 note in the `workflow-command.cs` Design region first.
- If the setting must stay, write the reason beside it. The time saved has not been measured.

### T27. Move the shared release steps into `TimeWarp.Nuru.DevCli` (timewarp-nuru)

- Move three things: finding the CI run, downloading and pushing its packages, and `incoming-trace-context.cs`.
- The review counted 16 repositories with their own copy. That count was not repeated.

### T28. Use the shared release steps

- Delete the local copies. Keep this repository's own checks: its two package ids, and that no released library exposes
  its internals.

### T29. Measure whether the `[Input]` order decoder changes anything

- For every method with two or more `[Input]` rows, in this repository and in timewarp-ganda, compare the order from
  reflection with the decoded order.
- If they never differ, delete `input-row-order.cs` and `input-attribute-blob.cs`, and keep a test of the source order. If
  they do differ, keep the decoder and share one metadata reader per module.

### T30. Correct the documents that no open question affects

- Correct the statements listed in RR-runner-14, RR-testing-platform-10, and RR-build-release-10. The most misleading is
  `dotnet run -- --filter "Name~Addition"` at `readme.md:392`, because no such option exists.
- Link to the source instead of copying record declarations.
- Leave the loose comments for T50.
- Open task 088 also edits `documentation/developer/guides/releasing.md`. Do that one first, or combine them.

## Details: tasks that depend on an answer

### T31. Tests that a tag filter removes

- **If yes:** leave them out of both discovery and the run. Keep Skipped for `[Skip]`, and keep a rejected attribute as an
  Error. Print one line with the number removed. A tag that matches nothing then fails under `dotnet test` without
  further work. Change `test-runner.filter-parity.cs` to expect the same set on both sides.
- **If no:** publish one Error node that names the tags when an include filter is set and no test ran. Stop sending a span
  for each removed test, and put the number skipped on the class span.

### T32. Decide once whether each test runs, is skipped, or is rejected

- One function returns the plan for a class: `Execute`, `Skip`, or `Reject` for each case. Discovery lists the plan, and
  the run switches over it. This replaces the separate decisions in RR-runner-05.
- If Q1 is yes, T31 removes one of those decisions first.

### T33. Run prove mode once on this repository and record what it finds

- Read the results with its known faults in mind. The first tests may be told to instrument a project that already is
  (RR-tautology-03). A claim on an interface member always looks unproven (RR-tautology-04). A test that asserts nothing
  counts as proved (RR-tautology-02). Task 039 also listed six tests that fail only in prove mode.
- **Done when** each unproven test is sorted into a weak test worth fixing or a fault of the tool. That list settles Q2.

### T34. Delete prove mode, per-test coverage, the instrumenter, and `[Proves]`

- Per-test coverage goes too, because it needs the instrumenter. Remove the four command-line options, the packed targets
  and instrumenter files, and the `tautology-fixture` project.
- Keep the analyzer and `[KnownTautology]`, which it reads.
- The review counted 974 `[Proves]` lines in five repositories. Each of those repositories deletes its own when it updates
  the package.
- This makes RR-tautology-01 to 05, RR-tautology-08, RR-tautology-09, and RR-testing-platform-06 moot.

### T35. Fix prove mode and run it in a scheduled job

1. Delete the code that cannot run, and give the executor one closed outcome type (RR-tautology-09).
2. Return Cancelled as soon as an attempt is cancelled, or when the loop stops because of the token (RR-tautology-05).
   Test a cancel during a break, during a restore, and between claims. Include an earlier successful restore and an
   unresolved claim.
3. Report "the test never entered this member" for a claim that cannot be broken (RR-tautology-04).
4. Load the referenced assemblies before the first check, and delete the four warm-up calls (RR-tautology-03).
5. Read an async test's location from its `MoveNext` method (RR-tautology-01).
6. Add the missing method shapes to the fixture (RR-tautology-08).
7. Send the per-test lines in a form that `dotnet test` shows (RR-testing-platform-06).
8. Add the scheduled job, for this repository first and then for timewarp-ganda.

### T36. Make "proved" mean what the owner decides

- **If a wrong value must be caught:** add a second break that returns the default value, and count a claim as proved only
  when the test catches it. Members that return nothing, or whose expected value is the default, need their own label.
- **If calling the method is enough:** keep the check, and rename its result to say so.

### T37. Give source locations one owner

- Let the adapter's sink own one reader that keeps each PDB open, and dispose it with the request. This removes the static
  caches.
- If prove mode stays, core also needs a reader. Share it only through public API, never with `InternalsVisibleTo`.
- The time saved has not been measured.

### T38. Delete the comparison with other test frameworks

- Delete the files listed in RR-benchmarks-06, the BenchmarkDotNet half of the in-process project, and the packages that
  only they use. Keep `dev benchmark run`.
- Delete the generator's own search for the repository root (`generate-workloads.cs:92-112`).
- This makes RR-benchmarks-04, RR-benchmarks-07, and RR-benchmarks-08 moot.

### T39. Make the comparison finish and report correct numbers

- Delete the BenchmarkDotNet step, which fails on .NET 11 and discards the finished results.
- Clear the span export endpoint for each launched host.
- Read the clock as soon as a launch returns, and delete the final process scan.
- Fail a launch that ran the wrong number of tests. Give TUnit the same kind of tests as the others.
- Set the starting byte count at load. Fix the report faults in RR-benchmarks-10.
- Record in the Design region who uses the comparison.

### T40. Keep one list of benchmark workloads

- Put the class name on `WorkloadSpec`, and let the generator and the dev CLI read that list. Delete the copies and
  `manifest.txt`. The task is smaller after T38.

### T41. Durations file

- **If yes:** write it only when `JARIBU_DURATIONS_PATH` is set. Delete `JARIBU_DURATIONS`, the default path, and
  `OptOut`. The benchmarks then need no opt-out, so delete the one from T1.
- **If no:** keep only the newest few files, and leave out rows for tests that a filter removed. Keep the opt-out from T1 in
  the benchmarks. Use one on/off parser for durations and coverage, so that `JARIBU_DURATIONS=false` works.

### T42. Publish without waiting for macOS

- Run the macOS leg after publishing or on a schedule, with its own result. The ubuntu and Windows legs still block
  publishing.

### T43. Run the child-process tests in one test leg only

- Use the timings from T12 to choose the classes. The review measured six, about 200 seconds in one CI pass.
- Move them from the shared list to the ci-runner's own list. Do not use a tag for this, because that would drop the
  coverage tests from the macOS and Windows legs.

### T44. Delete the nightly benchmark job

- Delete `.github/workflows/benchmark.yml` and its SDK script, after T11 builds the benchmarks on pull requests.

### T45. Shouldly reference

- **If yes:** delete `timewarp-jaribu.csproj:14`, and correct `readme.md:19` and `documentation/architecture.md:76`.
- **If no:** write the reason in the project file.

### T46. Telemetry export and coverage relaunch

- **If yes:** move them to a separate package. The release gate allows exactly two packages today, so it changes too.
- **If no:** write the reason in the project file.

### T47. Cancellation token

- **If yes:** expose it as a public property that also reflects the method's timeout.
- **If no:** remove the advice at `skills/tw-jaribu/SKILL.md:205`.
- Either way, record the answer in the Design region of `test-runner.cancellation.cs`, and rename the fixture
  `CancellationToken_Should_BeSupported`, which shows an error.

### T48. Inherited tests

- **If yes:** discover them. **If no:** report them as near-misses. Record the answer in `test-runner.discovery.cs`.
- Also warn about a class that has `CleanUpOnce` but no `SetupOnce`, because its cleanup never runs. This part needs no
  answer and can be filed alone.

### T49. Correct the documents that the answers affect

- Each document waits only for its own question:

| Document | Waits for | Finding |
|----------|-----------|---------|
| `documentation/tautology.md` and the analyzer's release notes | Q2 | RR-tautology-10 |
| `documentation/telemetry.md` | Q5 | RR-run-artifacts-10 |
| `benchmarks/readme.md` | Q4, Q8 | RR-benchmarks-11 |
| `test-plan.md`, `readme.md`, `documentation/architecture.md`, and the skill | Q2, Q4, Q11 | RR-runner-tests-11 |

### T50. Tidy the comments that were moved into Design regions

- Go through the 43 files by hand. Delete lines that repeat the code, and rewrite the useful ones to name the member they
  describe. It comes last because the other tasks delete or rewrite many of these files.

## Not listed as tasks

- **Two proposed `ganda repo audit` checks:** one for `dotnet-quality: preview` after an SDK is released, and one for a key
  set twice in `.editorconfig`. The review saw the first line in seven other org repositories, so that check is worth
  considering in timewarp-ganda.
- **Rules that hold today** (`architecture.md`, gaps G1 and G4). No harm was found, so there is nothing to fix.

Status: complete
