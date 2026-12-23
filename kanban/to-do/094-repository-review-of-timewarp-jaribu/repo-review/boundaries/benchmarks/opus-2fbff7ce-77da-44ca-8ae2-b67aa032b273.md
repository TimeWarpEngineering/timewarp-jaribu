# Boundary review: `benchmarks`

- Snapshot: b64f65aa9 (identity in `scope.md`)
- Reviewer: claude-opus-5-6 / 2fbff7ce-77da-44ca-8ae2-b67aa032b273
- Scope: the files of the `benchmarks` row in `scope.md`
- Method: reading, plus targeted checks in temporary folders outside every repository:
  - one project build, `jaribu-in-process.csproj`, in a throwaway clone of the snapshot (RR-benchmarks-01)
  - that project's `--metric` samples, one at a time, with span export unset or sent to a local stub
    (RR-benchmarks-03)
  - three small probes: BenchmarkDotNet 0.15.8 on .NET 11, TUnit 1.95.10 with tests that are not `async`, and
    the probe's static initializer together with the time of one `/proc` scan
  - the logs and verdict files of the nightly `benchmark.yml` runs, read with `gh`
- Not done: no full build, test run, or audit. `dev framework-compare` was not run
- Machine for local numbers: SDK 11.0.101, about 1,355 processes running
- Independence: earlier boundaries were reviewed by the same model in other sessions. Their findings were
  visible to this session before this review, so agreement with them is not independent.

Paths are relative to the source checkout. `endpoints/` is `tools/dev-cli/endpoints/`, and `in-process/` is
`benchmarks/jaribu/in-process/`. Findings are ordered by rank within each section.

## Violations

### RR-benchmarks-01

**Violation. `dev benchmark run` fails for all six names, because its project does not compile.**

- **Location:** `in-process/metric-sample.cs:72-77`
- **Trigger (produced):** any `dev benchmark run <name>`, and the nightly job. Analyzer rule TWA0023 rejects the
  lambda parameter `bench` on six lines.
  - Nightly run 51086899342 (2026-12-22) failed this way. Its commit, 286b71bc8, moved
    `TimeWarp.SourceGenerators` from beta.22 to beta.23. The previous run passed.
  - The snapshot still pins beta.23 (`Directory.Packages.props:30`). A build of the project from a clone of the
    snapshot gave the same six errors. With TWA0023 turned off it compiled.
- **Impact:** the repository cannot measure a change to the runner. The `tw-perf-sweep` skill lets only this
  command decide whether a change is a win.
- **Fix:** rename the parameter to `jaribuRunnerBench`. A `--base` commit from 286b71bc8 up to the fix will still
  fail, because the base side is built from its own files.
- **Recurrence:** the pull-request build in RR-benchmarks-05.

### RR-benchmarks-02

**Violation. `dev framework-compare` cannot finish on .NET 11, and it discards the results it already has.**

- **Location:** `endpoints/benchmark-suite.cs:80-100`; `endpoints/benchmark-in-process.cs:65-79`;
  `Directory.Packages.props:35`
- **Trigger (produced):** the command without `--skip-in-process`.
  - After every host is measured, it starts the BenchmarkDotNet project. That fails today because of
    RR-benchmarks-01.
  - With that fixed, it still fails. BenchmarkDotNet 0.15.8 does not know .NET 11 and throws
    `GetRuntimeVersion not implemented for NotRecognized`. A minimal project on SDK 11.0.101 throws it, and so did
    the nightly runs read from 2026-11-10, 2026-11-28, and 2026-12-09.
  - The report is written only after this step, so all launch timings are lost.
- **Impact:** the default command does a full measurement and writes nothing.
- **Fix:** delete the BenchmarkDotNet part. `dev benchmark run` already times the same six workloads without it.
  - Remove `benchmark-in-process.cs`, `InProcessFilters`, `AppendInProcess`, the `BenchmarkSwitcher` half of
    `in-process/program.cs`, the attributes on `JaribuRunnerBench`, and the package.
  - The only thing lost is allocated bytes per workload. If that is wanted, let `--metric` print it as well.
  - Version 0.16.0-preview.2 does contain a .NET 11 entry, but moving to it keeps two ways to time the same code.
- **Recurrence:** with one in-process path, the build in RR-benchmarks-05 covers it.

### RR-benchmarks-03

**Violation. The `startup` and `fixtures` benchmarks mostly measure file writes and span export, not the runner.**

- **Location:** `in-process/metric-sample.cs:59-62`, `:72`, `:77`; `in-process/jaribu-runner-bench.cs:40-45`, `:60`;
  `endpoints/benchmark-measure.cs:275-295`
- **Trigger (produced):** every sample. Each `RunTestsAsync` call from the benchmark is its own outermost run. At the
  end of each one the runner writes a durations file (`jaribu-durations.cs:38-60`) and, when an OTLP endpoint is
  set, sends its spans and waits (`jaribu-telemetry.export.cs:45-59`). `~/.bashrc` on this machine sets that
  endpoint for agent shells too.
- **Evidence (measured):** nanoseconds per test. The first two rows are three samples each.

  | Setting | `startup` | `fixtures` | Files left per sample |
  |---------|-----------|------------|-----------------------|
  | Default, no export | 81,398 to 130,941 | 21,074 to 22,298 | about 1,200 (`startup`); 10,200 (`fixtures`) |
  | `JARIBU_DURATIONS=0`, no export | 20,529 to 23,753 | 11,997 to 12,638 | 0 |
  | `JARIBU_DURATIONS=0`, export to a stub on the same machine | 315,617 and 367,199 | 122,946 (one sample) | 0 |

  A real endpoint over the network was not measured.
- **Impact:**
  - About three quarters of `startup` is the file write, so a real change in the runner is hard to see.
  - Nothing deletes the files. `dev benchmark run fixtures` with its default 33 rounds would leave about 673,000
    files, roughly 2.7 GB at 4 KB each (calculated).
  - `dev framework-compare` passes the same variables to its hosts. Only the two Jaribu hosts contain Jaribu's
    exporter, so they pay for an export that the others do not, and benchmark spans go to the shared SigNoz.
- **Fix:** at the start of `in-process/program.cs`, set `JARIBU_DURATIONS=0` and clear `OTEL_EXPORTER_OTLP_ENDPOINT`.
  Clear the endpoint for launched hosts in `benchmark-measure.cs` as well. RR-run-artifacts-05 (write the file only
  when asked) removes the durations half at its source.
- **Recurrence:** have `--metric` fail when the run left a durations file.

### RR-benchmarks-04

**Violation. Time-to-first-test is reported too low.**

- **Location:** `endpoints/benchmark-measure.cs:122-134`; `endpoints/working-set-sampler.cs:36-57`
- **Trigger (produced):** every launch. The start time is calculated as "now minus the process's run time". "Now" is
  read only after the memory sampler has stopped. Stopping waits for any scan in progress and then does one more
  full scan of `/proc`.
- **Evidence:** one scan took 27 to 55 ms on this machine. The calculated start is late by at least that much, so
  time-to-first-test is short by the same amount. The rule "a negative delta is 0" would hide the worst cases.
- **Impact:** the report and `benchmarks/readme.md:52` say the time is measured from process start, and it is not.
  The error depends on how many processes are running.
- **Also:** the sampler waits 15 ms between scans, so with a 27 to 55 ms scan it samples every 42 to 70 ms, not
  every 15 ms as the report says.
- **Fix:** delete the final scan, which runs after the process has exited. Read the clock as soon as the capture
  returns, before stopping the sampler.
- **Recurrence:** none proposed. The better fix is for Amuru's `CommandOutput` to carry the start time.

## Opportunities

### RR-benchmarks-05

**Opportunity. Replace the nightly benchmark job with a build of the benchmark projects on pull requests.**

- **Location:** `.github/workflows/benchmark.yml:6-9`, `:82-89`; `timewarp-jaribu.slnx`; `benchmarks/readme.md:43`
- **Evidence:**
  - The nightly job failed in 30 of its 42 runs, including every run listed from 2026-11-10 to 2026-12-09.
  - It compares a commit with itself. Two of the 12 completed runs still reported `win` (ratios 0.8955 and 0.9298),
    and the job accepts every verdict.
  - No pull-request check compiles any benchmark project. RR-benchmarks-01 was merged that way. Tasks 087 and 093
    each ran the TUnit host by hand to check a package update.
- **Fix:** build the in-process project, and any host project that stays, in the pull-request workflow. The
  in-process build took 13 seconds here. Then delete `benchmark.yml` with its SDK pinning script.
- **For disposition:**
  - Task 040 asked for a job outside pull requests, and task 063 kept it. This changes that decision.
  - The false `win` results used 5 samples; the command's default is 30. The verdict rule belongs to
    `TimeWarp.Nuru.DevCli`. Check it again after RR-benchmarks-03, which removes much of the noise.
- **Recurrence:** the pull-request build.

### RR-benchmarks-06

**Opportunity (evidence gap). Is the comparison with other frameworks still needed? If not, delete about 2,000 of
the 2,998 lines.**

- **Location:** `endpoints/framework-compare-command.cs`; `endpoints/benchmark-*.cs`; `endpoints/working-set-sampler.cs`;
  `benchmarks/fixie/`; `benchmarks/tunit/`; `benchmarks/xunit/`; `benchmarks/jaribu/mtp/`;
  `benchmarks/generator/emit-fixie.cs`, `emit-tunit.cs`, `emit-xunit.cs`
- **Evidence:**
  - Task 040 built it as the baseline for the optimization in task 054. Both are done.
  - Task 063 deleted the stored results. The Design region says "nothing reads a stored number".
  - Later tasks used it only to check that a package update still runs.
  - It keeps five packages in the repository (Fixie, Fixie.TestAdapter, TimeWarp.Fixie, TUnit, xunit), and the
    refresh tasks update them.
- **Evidence gap:** the Design region says the ranking "is a different question, so it stays a separate command". No
  source says who uses the answer or when.
- **Fix:** decide. Recommended: delete it. That also removes RR-benchmarks-02, RR-benchmarks-04, RR-benchmarks-07,
  RR-benchmarks-08, and most of RR-benchmarks-10. If it stays, record in the Design region who uses it.
- **Recurrence:** the recorded decision.

### RR-benchmarks-07

**Opportunity. The comparison does not check that each host ran all of its tests, or give each host equal work.**

- **Location:** `endpoints/benchmark-measure.cs:127`; `endpoints/benchmark-report.cs:81`;
  `benchmarks/generator/emit-tunit.cs:6-7`, `:121-124`, `:130-139`; `benchmarks/readme.md:20`
- **Evidence:**
  - A launch counts as good when it exits 0 and one test has started. The report then divides by the planned number
    of tests. A host that found only half of them would look twice as fast. The in-process path does check the
    count (`jaribu-runner-bench.cs:61`).
  - The generator writes every TUnit test as `async`, and its Design region says TUnit requires that. A probe with
    TUnit 1.95.10 ran a `void` test and a plain `Task` test, and both passed. TUnit therefore does extra work per
    test that the other hosts do not.
  - The readme does not say which hosts run tests in parallel. That affects wall-clock time directly.
- **Fix:** count tests in `BenchProbe.Touch`, write the count with the allocated bytes, and fail the launch when it
  differs. Emit `void` tests for TUnit. State each host's parallelism in the readme.
- **Recurrence:** the count check.

### RR-benchmarks-08

**Opportunity. Allocated bytes are counted from the first test, not from process load.**

- **Location:** `benchmarks/generator/emit-text.cs:42`, `:47-52`, `:73`; `benchmarks/readme.md:56`
- **Evidence:** the starting value is a static field, and `Init` runs at load but does not read it. .NET sets such a
  field on first use, which is the first `Touch` call. A probe with the same shape showed the field still unset
  after load and set after the first test. The readme's wording, "from probe type initialization", is correct but
  does not say that this is so late.
- **Impact:** what a host allocates to find and prepare its tests before the first one runs is missing from the
  report.
- **Fix:** assign the field inside `Init`.
- **Recurrence:** none proposed.

### RR-benchmarks-09

**Opportunity. The six workloads are described in many places. Keep one list.**

- **Location:** `benchmarks/generator/workload-spec.cs:31-39`; `endpoints/benchmark-model.cs:14`, `:46-54`, `:65-73`;
  `in-process/jaribu-runner-bench.cs:18-51`; `in-process/metric-sample.cs:41`, `:70-79`;
  `tools/dev-cli/benchmarks/jaribu-benchmarks.cs:29-34`; `ClassName` in the four `emit-*.cs` files
- **Evidence:** the workload names are written out in seven C# files besides the catalog. Test counts are in three.
  The same `ClassName` switch is copied four times. `manifest.txt` exists only to pass the catalog to the dev CLI,
  which then reads it as text. `WorkloadInfo` is not used.
- **Fix:** put the class name on `WorkloadSpec`. Let the generator write the in-process table, since it already runs
  before that build. Let the dev CLI include `workload-spec.cs` and loop over it. Then delete the copies, the
  manifest, and its two readers.
- **Recurrence:** the single list.

### RR-benchmarks-10

**Opportunity. Small faults in the report and leftover code.**

| Item | Where | Detail |
|------|-------|--------|
| The report names a commit that may not be what ran | `benchmark-report.cs:37-39` | Uncommitted changes are not mentioned |
| A second run on the same day and commit replaces the first | `benchmark-report.cs:64-65` | Also when the second run covers only one host |
| Unreachable fallback | `benchmark-in-process.cs:82` | `--artifacts` is always passed, so the root folder is never used |
| `--runs 0` runs three times | `benchmark-suite.cs:137` | Reject it, as other bad input is rejected |
| Two searches for the repository root | `generate-workloads.cs:92-112` | Both callers pass `--repo` |

- **Fix:** add "uncommitted changes" to the header and the time to the file name. Delete or correct the rest.
- **Recurrence:** none proposed.

### RR-benchmarks-11

**Opportunity (documentation drift). Statements that do not match the code.**

| Statement | Where | Fact |
|-----------|-------|------|
| `dev benchmark run` "runs both in one process" | `benchmarks/readme.md:81` | Each sample is its own process |
| The local pin uses `11.0.100-rc.3.26522.148` | `benchmarks/readme.md:63-75` | SDK 11.0.101 is released and is what this machine selects |
| "Fixie 4.1" | `benchmarks/readme.md:39` | The pin is 4.2.0 |
| TUnit "requires `async Task`" | `benchmarks/readme.md:20`; `emit-tunit.cs:6` | It does not (RR-benchmarks-07) |
| One trivial run is slow "on this runtime" | `in-process/metric-sample.cs:18-19` | Most of the time is the durations file (RR-benchmarks-03) |

`endpoints/working-set-sampler.cs:10-12` and `endpoints/benchmark-measure.cs:14-15` end their Design regions with
loose comments that were moved out of the code.

- **Fix:** correct the text with the finding it belongs to. Remove the release-candidate section.
- **Recurrence:** none proposed.

## Checked, no finding

- **Intended rule I8** (the generator is the only writer of workloads): it holds. The output is ignored by git and
  rewritten before each use, so no further check is worth adding.
- **`dotnet test` with a project path:** works with the Microsoft.Testing.Platform runner. Task 093 ran the TUnit
  host this way.
- **Workload size:** the counts in `JaribuRunnerBench` and `MetricSample` match the catalog today.
- **Probe output and sample parsing:** the `BENCH` lines do not start with `ns=`, so they cannot be read as a sample.
- **Fixture workloads:** in each framework, a test fails if its setup did not run.
- **Child processes:** all start through Amuru, as rule I6 requires.
- **Preview SDK in `benchmark.yml`:** already RR-build-release-01.

## Coverage

| Area | Status | Reason |
|------|--------|--------|
| 32 benchmark files | examined | Read in full |
| Emitted workloads | sampled | Read through the generator's templates; the Jaribu output was also compiled |
| Runner telemetry and durations code | sampled | Read the parts a finding depends on |
| `TimeWarp.Nuru.DevCli` benchmark runner | sampled | Read its `master` checkout, not the pinned package |
| Nightly runs | sampled | Results of all 42 runs, all 12 verdict files, and 5 failure logs |

Status: complete
