# Conform dev benchmark to the shared contract

## Description

Implement, size M. Make Jaribu's `dev benchmark` conform to the shared dev-cli benchmark contract from nuru 578: `dev benchmark list`, `dev benchmark run <name> --base <git-ref>`, and a machine-readable verdict (ratio, noise band, win / noise / regression).

Jaribu has a different shape today: `tools/dev-cli/endpoints/benchmark-*.cs` and a nightly `.github/workflows/benchmark.yml` (done task 054). Move its benchmarks onto the shared plumbing so a perf sweep can run them as same-run base-vs-head comparisons. This is also the second manual perf-sweep run (step 4 in the umbrella order).

Part of the cross-repo perf sweep, umbrella timewarp-ganda 599.

## Related

- nuru 578 (defines the shared contract and plumbing)
- mediator 038 and 035 (first conformer and first manual run)
- ganda 599 (umbrella)

nuru 578, mediator 038 and mediator 035 are done (checked 2026-12-10). This repo pins TimeWarp.Nuru.DevCli 4.0.0-beta.22.

## Goal (implementer restatement)

`TimeWarp.Nuru.DevCli` 4.0.0-beta.22 already owns `benchmark list` and `benchmark run <name> --base <git-ref>`. It checks the base ref out in a temporary worktree, prepares both trees, interleaves samples, and prints one `dev-benchmark/v1` JSON object (ratio, noise band, verdict `win` / `noise` / `regression`). This repo still owns a top-level `benchmark` route that times Jaribu against Fixie, TUnit, and xUnit and writes markdown under `benchmarks/results/`. That route collides with the shared group, and the committed markdown is a stored number a later run is told to compare against.

Done means:

- `dev benchmark list` prints six in-process runner costs, one line each (`name`, unit `ns`, description). `--json` prints the same set. The names are `startup`, `volume-1k`, `volume-10k`, `parameterized`, `async-1k`, and `fixtures`. Each sample is nanoseconds per test from `benchmarks/jaribu/in-process`, printed as `ns=`.
- `dev benchmark run <name> --base <git-ref>` is the shared command. Stdout is one JSON verdict. Exit 0 when that object was printed. The in-process project generates workloads during its build, so a fresh base worktree can compile. A base commit from before this change has no `--metric` switch and fails the first sample.
- The old `benchmark` route is gone. The cross-framework ranking stays as `dev framework-compare`. It still writes a local markdown snapshot. It does not read a stored number, and the committed files under `benchmarks/results/` are deleted.
- `.github/workflows/benchmark.yml` stays off pull requests. It runs `benchmark run startup --base HEAD` (a commit compared with itself), uploads the JSON, and does not fail when the verdict is `regression`.
- `benchmarks/readme.md`, `agent.md`, and the repository readme describe list, run, and `framework-compare`.
- The second manual run is one measurement with this contract after the command exists. A runner edit ships only when that verdict is `win`. A `noise` or `regression` verdict is recorded and the runner edit is not kept. This walk does not launch child tasks.

## Checklist

- [ ] Re-read the contract and shared plumbing from nuru 578
- [ ] Name Jaribu's benchmarks and expose them through `dev benchmark list`
- [ ] Implement `dev benchmark run <name> --base <git-ref>` on the shared plumbing
- [ ] Keep the nightly `benchmark.yml` working off the PR path; delete any old stored-number comparison it uses
- [ ] Update docs
- [ ] Second manual perf-sweep run once the first (mediator 035) has worked

## Session

- Created: 64677b22-d705-4b25-b537-4b53732bcb92 (2026-11-13)

## Notes

- Eval: https://github.com/TimeWarpEngineering/timewarp-intel/blob/master/evaluations/2026-11-11-agent-perf-sweep.md
- why: Steven 2026-11-13, perf-sweep split across repos
