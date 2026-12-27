## Session

- Implementation by Codex on 2026-12-27 after task 127 merged.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T12:01:08Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 131a64e3-a171-4953-9316-55bd6f5863dc, max-turns 80, artifacts verdict.json, disposition.md — 2026-12-27T12:02:53Z

## Goal (implementer restatement)

- Keep one list of benchmark workloads.
- RR-benchmarks-09. The six workloads are described in many places. Keep one list.
- Put the class name on `WorkloadSpec`.
- Let the generator write the in-process table, since it already runs before that build.
- Let the dev CLI include `workload-spec.cs` and loop over it.
- Delete the copies, `manifest.txt`, and its two readers.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Done

## Notes

Task 127 removed the comparison endpoint, manifest and readers, and the other framework emitters. The remaining copies were in JaribuEmit, JaribuRunnerBench, MetricSample and the dev CLI. The fixture class name is a prefix for the numbered classes. They still share one session per invocation.

## Results

The generator and dev CLI now share one workload catalog. It supplies class names, case counts, iterations and warmup settings for the generated in-process table. The runner uses that table for dispatch and unknown-name diagnostics. The CLI preserves all six names, descriptions and their order.

### How to validate

- `dotnet run --file tools/dev-cli/dev.cs -- self-install` installed the updated CLI after correcting TWA0023.
- `./bin/dev build` passed.
- No test files under `tests/` reference the changed types. Smoke checks exercised the Release host directly.
- Smoke with `./bin/dev benchmark list`. Expect six rows identical to the pre-change output. Byte comparison passed.
- Smoke with `dotnet run --project benchmarks/jaribu/in-process -c Release -- --metric startup`, then `dotnet benchmarks/jaribu/in-process/bin/Release/net11.0/jaribu-in-process.dll --metric <id>` for each remaining CLI row. Expect a positive `ns=` sample after case-count checks. All six passed.
- Run the same DLL with `--metric unknown`. Expect exit 1 and the six CLI names in order. Both checks passed.
- `ganda repo audit --fix` passed with 50 checks, zero failures and one advisory for existing `.editorconfig` patterns `_Imports.cs` and `*.g.cs`.

### Review disposition

- Round 1, effort 1, roster `general`, reviewed at b189acb.
- Counts: bug 0, suggestion 0, nit 1 (`wontfix`). Open: 0.
- Disposition: `accepted-exceptions`. M1: the `workload-spec.cs` Purpose region does not mention the iteration and warmup settings it now holds. The reasons for those settings remain in `metric-sample.cs`.
- Files: `review/review-framework.md`, `review/round-1/merged.md`, `review/disposition.md`.
