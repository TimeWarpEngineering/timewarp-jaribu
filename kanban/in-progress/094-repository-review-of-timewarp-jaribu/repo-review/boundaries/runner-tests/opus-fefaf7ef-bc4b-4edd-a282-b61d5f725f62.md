# Boundary review: `runner-tests`

- Snapshot: b64f65aa9 (identity in `scope.md`)
- Reviewer: claude-opus-5-6 / fefaf7ef-bc4b-4edd-a282-b61d5f725f62
- Scope: the files of the `runner-tests` row in `scope.md`
- Method: reading, plus:
  - the log of the CI run that built beta.27 (51262263842, ubuntu leg), read with `gh`
  - one throwaway runfile in a temporary folder, to see whether SDK 11.0.101 follows `#:include` inside a
    compiled file (RR-runner-tests-04). The folder is deleted
- Not done: no build, test, or audit of this repository
- Independence: earlier boundaries were reviewed by the same model in other sessions. Their findings were
  visible to this session before this review, so agreement with them is not independent.

Paths are relative to the source checkout. In the findings, `core/`, `api/`, `output/`, and `mtp/` are folders
under `tests/timewarp-jaribu/single-file-tests/`, and `multi-file-runners/` is under `tests/timewarp-jaribu/`.
Findings are ordered by rank.

## Violations

### RR-runner-tests-01

**Violation. Six tag-filter tests assert nothing, and a seventh passes when the filter is ignored.**

- **Location:** `core/test-runner.tag-filtering.cs:29-69`; `api/test-runner.multi-class-registration.cs:177-189`
- **Trigger (produced):** every suite run.
  - `MatchingTag_Should_Run`, `MismatchedTag_Should_Skip`, `UntaggedMethod_Should_RunImplicitly`,
    `CaseInsensitiveTag_Should_Match`, `MultipleTags_Should_MatchAny`, and `EnvVarFilter_Should_Match` only print
    a line. In an unfiltered run, `MismatchedTag_Should_Skip` prints "Should not run" and passes.
  - `FilterTag_Should_IncludeMatchingClasses` checks that both classes reported stats. A class whose tag misses
    also reports stats (`test-runner.class-run.cs:131-184`), so the test passes with or without a filter.
- **Impact:** seven of the 267 reported passes say nothing about the behavior they name. The file's Purpose
  claims coverage of matching, mismatching, untagged, case-insensitive, multi-tag, and environment filtering.
- **Fix:** delete the six. Other tests assert the same behavior:

  | Behavior | Test that covers it |
  |----------|---------------------|
  | Match, miss, untagged, any of several | `core/test-runner.tag-filter.cs:33` |
  | Different letter case | `core/test-runner.tag-filter.cs:125` (tag `ci`, filter `CI`) |
  | A method with several tags | `core/test-runner.edges.cs:115` |
  | Environment variable | `core/test-runner.tag-filter.cs:173`; `core/test-runner.filter-parity.cs` |

  Keep the three method-name tests in that file and correct its Purpose. In the seventh test, also assert which
  class was skipped.
- **Recurrence:** RR-runner-tests-02 for the six. No analyzer catches the seventh.

## Opportunities

### RR-runner-tests-02

**Opportunity. The suite does not run Jaribu's own analyzer.**

- **Location:** `tests/Directory.Build.props:31`; `source/timewarp-jaribu/timewarp-jaribu.csproj:18-21`
- **Evidence:** the tests use a project reference to the library. That does not pass on the analyzer, which
  consumers get from the package. Only `tautology-analyzer-fixture` adds it. JARIBU1002 ("reaches no assertion")
  ignores `WriteLine` and `CompletedTask` (`tautology-analyzer.cs:47-58`), so it should report all six tests of
  RR-runner-tests-01. This was not run.
- **Cost:** the analyzer treats every `public static Task` method as a test (`tautology-analyzer.cs:310`). It would
  also report fixtures that are empty on purpose, and those need a suppression each. The number was not measured.
- **Fix:** add the analyzer project to `tests/Directory.Build.props` as an analyzer reference, and suppress the
  rules on fixture classes. If that is too noisy, limit the analyzer to classes that are registered or are not
  nested fixtures. That also helps consumers.
- **Recurrence:** the analyzer itself.

### RR-runner-tests-03

**Opportunity. Tests that start child processes run twice in each `dev test`. One pass takes about 200 seconds in CI.**

- **Location:** `multi-file-runners/ci-safe-tests.props`; `tools/dev-cli/endpoints/ci-test-suite.cs:6`, `:51-52`
- **Evidence (measured):** both legs run all 267 tests. On ubuntu the first leg spent 216 seconds in tests from
  `NodeIdentity_Given_` onward, and about 200 of them in six classes. The times are the gaps between class headers
  in the log.

  | Class | Seconds |
  |-------|---------|
  | `RunfileCoverage_Given_` | 87 |
  | `NodeIdentity_Given_` | 43 |
  | `TransitiveConsumer_Given_` | 20 |
  | `Detector_Given_` (tautology) | 18 |
  | `ValidationHarness_Given_` | 17 |
  | `Durations_Given_` | 15 |

  The second leg took 3 min 42 s. Its time per class was not read.
- **Reasoning:** these tests mostly check the output of a child process, and the child does not depend on which
  host started it. A second run adds little.
- **Fix:** move these six entries out of the shared list and into the ci-runner's own list. The second leg still
  runs every in-process test through the adapter. A class tag would not work, because a class whose tag misses is
  skipped, and that would drop the coverage tests from the macOS and Windows legs.
- **For disposition:** the Design region of `ci-test-suite.cs` says the two targets are one set, so this changes a
  stated rule. `dotnet test` on its own would no longer run the six classes, and its coverage report would lose
  what they cover in process. Reducing the number of child processes is RR-testing-platform-09.
- **Recurrence:** none proposed. `dev slow-tests` already shows the cost.

### RR-runner-tests-04

**Opportunity. `run-tests.cs` is a second CI runner that nothing runs. Delete it.**

- **Location:** `multi-file-runners/run-tests.cs`; `timewarp-jaribu-testing-platform.csproj:30-31`;
  `agent.md:19-22`; `tests/timewarp-jaribu/test-plan.md:13`, `:18`; `mtp/mtp-node-identity.cs:12`
- **Evidence:** it compiles the same list as `run-ci-tests.cs` and calls the same method, without coverage.
  `dev test`, CI, and the hooks do not call it. It still needs four MSBuild properties, a friend-assembly grant,
  and a documentation entry. Task 036-003 had to repair it once because nothing had noticed that it did not
  compile.
- **Also:** `ci-test-suite.cs:77` passes `ExperimentalFileBasedProgramEnableTransitiveDirectives`. With SDK 11.0.101
  a small runfile followed `#:include` inside a compiled file with and without that property. It is probably no
  longer needed here and in `benchmark-measure.cs:194`. This was not tried on the release candidate that CI
  installs (RR-build-release-01).
- **Fix:** delete the file, the grant, and the mentions. Point `agent.md` at `dev test`. Drop the property once CI
  uses the released SDK.
- **Recurrence:** none proposed.

### RR-runner-tests-05

**Opportunity. Two known runner defects have no test, and one existing test passes over one of them.**

- **Location:** `core/test-runner.cancellation.cs:175-194`; `core/test-runner.timeout-policy.cs`;
  `core/test-runner.edges.cs:127`
- **Evidence:**
  - **RR-runner-02** (cancel during `SetupOnce` reports no node, and the stats say success):
    `SetupOnce_Should_SkipBodiesAndStillCleanUpOnce` sets up this case, but reads only the exit code from
    `RunTests`. That is 1 because the token fired, so the test passes.
  - **RR-runner-01** (`[Timeout]` does not count synchronous work): every timeout test waits on a task. None
    blocks before its first `await`.
- **Fix:** with the fix for each defect, call `RunTestsAsync` in the first test and assert the stats and the nodes.
  Add one timeout fixture that blocks synchronously for a short, bounded time.
- **Recurrence:** those two tests.

### RR-runner-tests-06

**Opportunity. A test file missing from the CI list is not noticed.**

- **Location:** `core/test-runner.runner-guards.cs:261-272`; `multi-file-runners/ci-safe-tests.props`;
  `multi-file-runners/mtp-runner/timewarp-jaribu-tests-mtp.csproj:14-35`
- **Evidence:** the list names 33 files by hand. `RegisteredSuites_Should_IncludeCiSafeMetaTests` checks six class
  names. Any other file can be left out or dropped, and the run stays green with fewer tests. All registered files
  are in the list today. Files that a test includes are also listed twice: once in its `#:include` lines and once
  in the MTP project. A miss there fails the build, so it is only extra work.
- **Fix:** replace the six names with one test. It reads the files under `single-file-tests/` that call
  `RegisterTests<`, and compares them with the list.
- **Recurrence:** that test.

### RR-runner-tests-07

**Opportunity. The session tests reset global state, and the library carries public API for it.**

- **Location:** `core/test-runner.cancellation.cs:296-320`; `core/test-runner.session-fixture.concurrency.cs:246-270`;
  `source/timewarp-jaribu/test-runner.registration.cs:34-54`; `source/timewarp-jaribu/session-fixture.cs:216-242`
- **Evidence:**
  - The tests call `ClearRegisteredSessionFixtures` inside the run that is executing them. That sets the outer
    run's own session depth to zero.
  - The clear method, `ClearEpoch`, and one `EndTestSessionAsync` overload exist to survive this. No other org
    repository calls them.
  - Two copies of `ClearLiveSessionFixturesAsync` retry up to 512 times and ignore exceptions. If an earlier test
    leaks a session, they hide it.
- **Fix:** do this together with RR-runner-06. When a session is an object, a test can create its own and dispose
  it. Then delete the clear method, the epoch, the overload, and both loops.
- **Recurrence:** the type. A test with its own session cannot reach the outer one.

### RR-runner-tests-08

**Opportunity. Add `RegisterTests(Type)` and one shared collecting sink.**

- **Location:** `source/timewarp-jaribu/test-runner.registration.cs:9`; `core/test-runner.cancellation.cs:260-265`;
  `core/test-runner.runner-guards.cs:90`; `core/test-runner.silent-no-ops.cs:308`;
  `output/test-runner.diagnostic-terminal.cs:139`; `api/test-runner.multi-class-registration.cs:191-208`
- **Evidence:**
  - Registration has only a generic form. Five tests save and restore the registry through reflection. So does
    timewarp-ganda (`tests/timewarp-ganda-tests/jaribu-registration.cs`), and its Design region gives the missing
    overload as the reason.
  - 22 test files declare their own sink that collects results.
- **Fix:** add `RegisterTests(Type)` and let the generic form call it. Put one collecting sink and one "run with an
  isolated registry" helper in a shared test file. That file must also be included by each runfile that uses it,
  so that single files still run alone.
- **Recurrence:** the overload removes the need for reflection.

### RR-runner-tests-09

**Opportunity. Several tests check the same behavior twice. Keep one of each.**

| Behavior | Copies |
|----------|--------|
| An empty class fails unless `allowEmpty` is set | `core/test-runner.edges.cs:213`; `output/test-runner.reporting-cleanup.cs:109`; `core/test-runner.exit-and-helpers.cs:85-86` (exit code) |
| Open generic methods are not discovered | `core/test-runner.edges.cs:52`; `core/test-runner.runner-guards.cs:48` |
| `[Input(null)]` passes one null argument | `core/test-runner.case-display.cs:138`; `core/test-runner.exit-and-helpers.cs:96` |
| `TestHelpers` status lines | `core/test-runner.exit-and-helpers.cs:37`; `output/test-runner.diagnostic-terminal.cs:64` |
| `FormatTestName` | `core/test-runner.case-display.cs:121`; `core/test-runner.exit-and-helpers.cs:28` |

- **Fix:** merge any assertion that only one copy has into the other, then delete the first. Keep the exit-code
  check. `output/terminal-sink.tabular-output.cs:148-150` also has three assertions of the form "contains the full
  color code, or contains its ending". The second half makes the first pointless, so assert only the full code.
- **Recurrence:** none proposed.

### RR-runner-tests-10

**Opportunity (evidence gap). A test body cannot see the run's cancellation token.**

- **Location:** `core/test-runner.edges.cs:146`, `:308-315`;
  `source/timewarp-jaribu/test-runner.cancellation.cs:37`; `skills/tw-jaribu/SKILL.md:205`
- **Evidence:** a test with a `CancellationToken` parameter ends in Error. The Design region of
  `test-runner.edges.cs` records this as a limit of `Invoke`. The runner's token is internal. The skill tells
  authors to "prefer cooperative cancellation when the body must stop", but gives no way to do it. The fixture
  that shows the error is named `CancellationToken_Should_BeSupported`.
- **Evidence gap:** task 041 covers what the runner does with the token. Neither its Results nor a Design region
  says whether a test body should receive it.
- **Fix:** decide, and record the answer in the Design region of `test-runner.cancellation.cs`. Recommended: expose
  the token as a public property, linked to the method's timeout. The value already flows with the test. Otherwise
  remove the advice from the skill. Rename the fixture either way.
- **Recurrence:** the recorded decision.

### RR-runner-tests-11

**Opportunity (documentation drift). Statements that do not match the code.**

| Statement | Where | Fact |
|-----------|-------|------|
| `dev test` runs `run-ci-tests.cs` | `test-plan.md:29` | It also runs the MTP project (`ci-test-suite.cs:51-52`) |
| `dev test` "does not run" the validation project | `test-plan.md:16` | The harness in the CI list runs it in a child process |
| The contents of `core/` and `mtp/` | `test-plan.md:9`, `:12` | Tautology, telemetry, durations, slow-test, and release-gate tests are missing, and so are three MTP files |
| Tautology detection and performance comparison are out of scope | `test-plan.md:52` | Both exist, with tests under `core/` and a benchmark project |
| Package version `1.0.0-beta.17` | `readme.md:83`, `:332` | The version is `1.0.0-beta.27` (`source/Directory.Build.props:15`) |
| Amuru is there "for runfiles that shell out" | `readme.md:19`; `documentation/architecture.md:76` | The library itself uses it for the coverage relaunch |
| The dependency list | `readme.md:19` | OpenTelemetry is missing |
| What the package contains | `documentation/architecture.md` | The analyzer and the instrumenter are not mentioned |
| A test must be `public static async Task` | `readme.md:9`, `:13`; `skills/tw-jaribu/SKILL.md:87` | `async` is not required |
| Shebang `#!/usr/bin/dotnet --` | `skills/tw-jaribu/SKILL.md:33` | Every runfile here uses `#!/usr/bin/env -S dotnet --` |

Five Design regions also end in loose comments that were moved out of the code they describe:
`output/terminal-sink.tabular-output.cs:18-27`, `api/test-runner.structured-results.cs:19-21`,
`core/test-runner.session-fixture.cs:27`, `core/test-runner.cancellation.cs:17-24`, and
`api/test-runner.multi-class-registration.cs:20-21`. `core/test-runner.filter-parity.cs:13` and `:15` say the same
thing twice.

- **Fix:** correct the documents and delete the loose comments. In `test-plan.md`, replace the file lists with a
  link to the folder.
- **Recurrence:** the release step could write the version into the readme. Otherwise leave the version out of the
  examples.

## Checked, no finding

- **Test registration:** every test file that registers a class is in the CI list. The exceptions are the
  validation project and the durations probe, which are meant to be outside it.
- **Intentional failures:** they live in unregistered fixtures, so a green run exits 0.
- **Registry swaps:** each test that clears the class registry restores it in a `finally` block.
- **Environment variables:** the tests in this boundary that set `JARIBU_FILTER_TAG` restore it.
- **Child-process tag tests:** `core/test-runner.tag-filter.cs` sets both filter variables for its child, so it does
  not have the problem in RR-testing-platform-02.

## Answer to `build-release`

The question was whether the second run needs every test. It does not need the six classes in RR-runner-tests-03.

## Coverage

| Area | Status | Reason |
|------|--------|--------|
| 45 runner test, runner, and shared documentation files | examined | Read in full |
| Runner source, the analyzer, `ci-test-suite.cs` | sampled | Read the parts a finding depends on |
| CI run 51262263842, ubuntu leg | sampled | Read the class headers and totals |
| Consumer repositories | sampled | Text searches of the checkouts on this machine, plus the cited file |

Status: complete
