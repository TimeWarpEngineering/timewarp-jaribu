# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7ae1456b772865ec56b40f9aeeb16c535bb516ce..b189acb92e5b42214a8d3c533f4c5a4b11fcbf8f
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: benchmarks/generator/workload-spec.cs:2

Opportunity. The Purpose region says the file names the workloads and their case counts, but the record now also holds class names, iterations and the warmup mode. The reasons for those run settings stay in the Design region of metric-sample.cs. Trigger (produced): someone edits an iteration count in the catalog and does not see why startup uses 300 runs or volume-10k uses one. Impact: readability only. Fix: extend the Purpose line and point to the metric-sample.cs Design region. Recurrence: none worth automating. Wontfix rationale: the comment is incomplete, not wrong, the reasons are still recorded, and no behavior depends on it, so it does not justify a fix pass.

## Reviewer notes

Reviewed the full product diff against the task, the implementer restatement and the recorded results. Correctness: read the generated workloads.g.cs and compared each row with the deleted Resolve switch and the deleted JaribuRunnerBench methods; the values are the same, including 5,000 parameterized cases and 100 classes of 10 for fixtures. The fixture class prefix and three-digit padding agree between the generator and the reflection lookup. The table is written after the generated folder is cleared and is picked up by the existing glob in the project file. The unknown-name message now takes its names from the table. Dev CLI: `./bin/dev benchmark list` prints the same six rows as the strings on master. CI: the pull request job builds the in-process project, and the pipeline step compiles the dev CLI from source on every pull request, so a catalog change that breaks either consumer is caught. Deletions: a search found no leftover copy of the list in code and no manifest reference. The recorded validation covers the change. Conclusion: approve, with one wontfix nit about an incomplete Purpose region.
