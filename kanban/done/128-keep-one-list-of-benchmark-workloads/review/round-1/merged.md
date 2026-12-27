# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7ae1456b772865ec56b40f9aeeb16c535bb516ce..b189acb92e5b42214a8d3c533f4c5a4b11fcbf8f
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: benchmarks/generator/workload-spec.cs:2

Opportunity. The Purpose region says the file names the workloads and their case counts, but the record now also holds class names, iterations and the warmup mode. The reasons for those run settings stay in the Design region of metric-sample.cs. Trigger (produced): someone edits an iteration count in the catalog and does not see why startup uses 300 runs or volume-10k uses one. Impact: readability only. Fix: extend the Purpose line and point to the metric-sample.cs Design region. Recurrence: none worth automating. Wontfix rationale: the comment is incomplete, not wrong, the reasons are still recorded, and no behavior depends on it, so it does not justify a fix pass.

## Reviewer summary

Round 1 review of task 128 at b189acb found no bugs and one nit, recorded as wontfix. Nothing is open.

WorkloadCatalog in workload-spec.cs is now the only code list of the six workloads. The generator writes the in-process dispatch table from it, and the dev CLI loops over it. I compared the generated workloads.g.cs with the deleted switch: case counts, iterations, warmup flags and class names all match for the six rows. I ran the installed `./bin/dev benchmark list`, and its names, descriptions and order match the strings on master. The manifest, its readers and the other emitters were already removed by task 127.

The implementer's restatement matches the task, so there is no misread to record. The recorded results cover the dev build, a smoke run of all six metrics, the unknown-name path and the audit. I did not re-run the build, tests or audit.

The benchmarks readme still has its own table of the six workloads. It is documentation, the card does not name it, and it agrees with the code today. I wrote review/disposition.md and added the disposition to Results in work.md; both are unstaged for the host.
