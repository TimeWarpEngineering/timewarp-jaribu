# Benchmarks

The in-process project builds all six Jaribu workloads. Its build passes the repository root to `benchmarks/generator/generate-workloads.cs`, which replaces the generated sources under `benchmarks/generated/jaribu/`. Edit the generator to change a workload.

## Workloads

| Id | Cases | Body |
| --- | ---: | --- |
| `startup` | 1 | One trivial test. |
| `volume-1k` | 1,000 | Trivial tests in one class. |
| `volume-10k` | 10,000 | Trivial tests in one class. |
| `parameterized` | 5,000 | 100 methods, 50 integer inputs each. The body reads the integer. |
| `async-1k` | 1,000 | Each test `await Task.Yield()`. |
| `fixtures` | 1,000 | 100 classes, 10 tests each. One session-scoped fixture and one once-per-class hook. Each test fails if those hooks did not run. |

Each sample times `TestRunner.RunTestsAsync` with `NullSink` after warmup. Process startup is outside the timed loop. The runner checks the number of passing tests before reporting nanoseconds per test.

## Same-run comparison (`dev benchmark`)

`dev benchmark list` names six in-process costs. `dev benchmark run <name> --base <git-ref>` builds `benchmarks/jaribu/in-process` at that ref and at the working tree, starts a fresh process for each sample, and prints one JSON verdict on stdout (`dev-benchmark/v1`: ratio, noise band, `win` / `noise` / `regression`). Progress goes to stderr. The sample is `ns=`, nanoseconds per test, and lower is better. `--base` is not fetched. It has to be the commit that added `--metric`, or a later commit.

```bash
./bin/dev benchmark list
./bin/dev benchmark run startup --base HEAD --samples 3 --warmup 1
./bin/dev benchmark run volume-1k --base origin/master
```

`startup` and `fixtures` are short. `volume-10k` times one full run per sample (seconds, and a multi-gigabyte allocation). Pass a small `--samples` when you only need a reading.

## CI

On every pull request, the Ubuntu job in [workflow.yml](../.github/workflows/workflow.yml) builds the in-process project in Release to generate and compile all six workloads. Run the commands above locally to measure performance.
