# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: cec10d5dcb1e696a40a5de361734052a21e98df7..7dcead1eb0be7005cf148a4c00842b60dca1ef78
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: .github/workflows/benchmark.yml:31

Opportunity (documentation drift caused by this change). Trigger (produced): the benchmark.yml comment and three passages in benchmarks/readme.md still described the preview channel or an RC SDK. Impact: a reader would pin an RC SDK and compare its numbers with a nightly on a released SDK. Fix: describe the released SDK instead. Fixed in 6c28be7: the comment and readme now say the newest released 11.0.x SDK, the example pins 11.0.101, and the reader is told to use the version from the `Selected SDK` log line, which the workflow prints.

### M2 — Severity: nit — Status: fixed

- Location: kanban/in-progress/096-use-the-released-net-11-sdk-in-ci/work.md:29

Opportunity. Trigger (produced): `## Results` did not mention the version bump in source/Directory.Build.props or the skill name change in BannedSymbols.txt. Impact: the record read as if only workflow lines changed. Fix: name both edits and why each was made. Fixed: work.md line 29 now names both edits with their reasons.

## Reviewer notes

Reviewed the delta from cec10d5 to 7dcead1: the benchmark.yml comment, the benchmarks/readme.md edits and the updated work.md record. The workflow delta is one comment line, so behavior is unchanged from round 1. The readme now matches what the workflow does: it installs 11.0.x, pins global.json with roll-forward disabled, keeps test.runner, and prints `Selected SDK`. The example JSON keeps the Microsoft.Testing.Platform runner. No RC version or preview quality setting remains outside the kanban folder. The recorded results cover the fix pass and list every changed product file. M1 and M2 are fixed and there are no new findings. The hosted CI log that proves the done condition is still pending until the pull request's CI runs.
