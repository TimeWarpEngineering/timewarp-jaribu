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

- [x] Re-read the contract and shared plumbing from nuru 578
- [x] Name Jaribu's benchmarks and expose them through `dev benchmark list`
- [x] Implement `dev benchmark run <name> --base <git-ref>` on the shared plumbing
- [x] Keep the nightly `benchmark.yml` working off the PR path; delete any old stored-number comparison it uses
- [x] Update docs
- [x] Second manual perf-sweep run once the first (mediator 035) has worked

## Session

- Created: 64677b22-d705-4b25-b537-4b53732bcb92 (2026-11-13)
- Implementation: 2026-12-10. Six in-process workloads are the named benchmarks. The cross-framework table is `framework-compare`. The second manual run cached overloaded names on `TestCaseIdentity` and `volume-10k` returned `win`.
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a26059-0663-7f80-a983-2ec23d8c84d6, max-turns 500, Done — 2026-12-10T14:51:12Z
- Audit fix: `readme.md` stays at 688 lines. The benchmark commands share the Documentation sentence. The line-cap baseline is unchanged. 2026-12-10
- Review oracle: claude (model claude-opus-5-5), effort 2, roster general, turn cap 120, round 1, disposition clean — 2026-12-10
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session adcb6374-6571-40af-8cae-8ff63c56a066, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-10T14:52:59Z

## Review

- Round 1: Done

## Notes

- Eval: https://github.com/TimeWarpEngineering/timewarp-intel/blob/master/evaluations/2026-11-11-agent-perf-sweep.md
- why: Steven 2026-11-13, perf-sweep split across repos

## Results

`dev benchmark list` names six in-process workloads (`startup`, `volume-1k`, `volume-10k`, `parameterized`, `async-1k`, `fixtures`), each in nanoseconds per test. `dev benchmark run <name> --base <git-ref>` is the shared command and prints one `dev-benchmark/v1` verdict. The old `benchmark` route is now `framework-compare`, which still writes a local cross-framework snapshot and does not read a stored number. The committed files under `benchmarks/results/` are deleted. The nightly workflow stays off pull requests and runs `benchmark run startup --base HEAD`; it uploads the JSON and does not fail when the verdict is `regression`.

The second manual run changed one component: `TestCaseIdentity` computes the set of overloaded names once per type instead of scanning the method table from `MethodUid` and the display name on every test. `./bin/dev benchmark run volume-10k --base HEAD --samples 3 --warmup 1` against commit `3cac37aa41f6e4672209c23750dacab4556d9669` (the conformance commit, before this cache) printed verdict `win` (ratio 0.0741, noise band 0.0458, base median 823311.8838 ns, head median 61022.8562 ns). Head was the uncommitted cache. No other runner change shipped.

A same-commit smoke, `./bin/dev benchmark run startup --base HEAD --samples 3 --warmup 1` on `3cac37aa41f6e4672209c23750dacab4556d9669`, printed verdict `noise` (ratio 0.9488, noise band 0.2134).

`readme.md` describes `benchmark list`, `benchmark run <name> --base <git-ref>`, and `framework-compare` in the Documentation section. That file is 688 logical lines, the same count `.timewarp/line-cap-baseline.json` records. The recorded count was not raised. This pass edited no production code, so build and test were not re-run.

### How to validate

Smoke: `./bin/dev benchmark list`, then `./bin/dev benchmark run startup --base HEAD --samples 3 --warmup 1`.

Expect: the list starts with `startup` and `[ns]` and names all six workloads. The run exits 0 and prints one JSON object whose `schema` is `dev-benchmark/v1` and whose `verdict` is `win`, `noise`, or `regression`.

Gates:

- `./bin/dev build` — pass.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.case-display.cs` — pass, 6 passed, 0 failed. Standalone runfile (`#if !JARIBU_MULTI`).
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.filter-parity.cs` — pass, 5 passed, 0 failed. Standalone runfile (`#if !JARIBU_MULTI`).
- `./bin/dev deps check` — not a command in this CLI. The in-process project references `TimeWarp.Terminal`, which was already pinned at `2.0.0-beta.8`.
- `./bin/dev benchmark list` — six lines, `startup` first, unit `ns`.
- `./bin/dev benchmark run startup --base HEAD --samples 3 --warmup 1` — exit 0, `dev-benchmark/v1`, verdict `noise`.
- `./bin/dev benchmark run volume-10k --base HEAD --samples 3 --warmup 1` — exit 0, `dev-benchmark/v1`, verdict `win` (ratio 0.0741, noise band 0.0458).
- `readme.md` logical line count — 688, equal to `.timewarp/line-cap-baseline.json`. No production code changed in the line-cap pass, so `./bin/dev build` and `./bin/dev test` were not re-run.

### Review disposition

- Rounds: 1. Roster: general. Effort: 2 (by-diff, 698 lines).
- Final counts: bug 0, suggestion 0, nit 0 (0 open, 0 fixed, 0 wontfix).
- Disposition: **clean**. No wontfix and no escalation.
- The full `./bin/dev test` suite is not in the record above. The changed identity logic is covered by the recorded case-display and filter-parity runfiles. CI runs the full suite before merge.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.
