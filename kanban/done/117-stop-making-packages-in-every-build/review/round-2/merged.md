# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 288a4c40b0e5f417375cd9b05b99fbd123be0f50..1793c27999abeaa576849ee48266405bd268c9c5
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tools/dev-cli/endpoints/workflow-command.cs:225

Opportunity (deletion). The forced DotNet.Build(...).WithNoIncremental() before DotNet.Pack was obsolete, and the Design text justifying it was no longer true. Trigger (produced): every `dev workflow --pack` run. Impact: an extra forced rebuild per packable project and a false recorded reason. Fix: delete the build block and correct the Design region. Resolved in f5d4430: the build and its exit-code check are gone, DotNet.Pack keeps JaribuExposeInternals=false and its own exit-code check, and Design lines 25-27 say pack compiles without the grants. The recorded pack workflow passed the package gate with no grants. Recurrence: the release gate rejects any packed assembly that grants internals.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-jaribu/single-file-tests/mtp/testing-platform-props.transitive-consumer.cs:17

Violation of the file's own Design region, comment only, so rated a suggestion. The note described GeneratePackageOnBuild and NU5026 behaviour that this change removed, and the preliminary Release build was no longer needed. Trigger (produced): removal of the setting. Impact: a false reason for the test's steps. Fix: rewrite the note and remove the build. Resolved in f5d4430: lines 17-19 say pack does not emit the referenced project's package, the build and its assertion are gone, and both pack calls and all package and consumer assertions remain. The recorded test run passed without the preliminary build. Recurrence: none practical.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: documentation/developer/guides/releasing.md:28

Opportunity (documentation drift). The guide described a `--no-incremental` rebuild and did not mention `dotnet pack`. Trigger (produced): this change moved package creation out of the build. Impact: the guide described the old mechanism. Fix: describe the `dotnet pack` call. Resolved in f5d4430: the guide says pack deletes artifacts/packages, then runs `dotnet pack` for each packable project with JaribuExposeInternals=false. Recurrence: none needed.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-jaribu-analyzers/timewarp-jaribu-analyzers.csproj:4

Opportunity (deletion). The GeneratePackageOnBuild=false lines in the analyzers and instrument projects only overrode the removed repo setting. Trigger (produced): the removed setting. Impact: dead opt-outs suggested a repo-wide switch still existed. Fix: delete both lines and keep IsPackable=false. Resolved in f5d4430: both lines are gone and IsPackable=false remains in each project. The same line in the tests and benchmarks projects predates this change and stays out of scope. Recurrence: none needed.

## Reviewer summary

Round 2 review of task 117, covering the changes since round 1 (fix commit f5d4430, branch tip 1793c27). All four round 1 findings are fixed and I found nothing new, so the disposition is clean.

The pack step now makes one `dotnet pack` call per project with JaribuExposeInternals=false, and the forced rebuild in front of it is gone. The consumer test no longer builds Release first, and it keeps both pack calls and all its package and consumer assertions. The release guide and Design comments describe the new behaviour. The two leftover opt-out settings in the source projects are removed.

I ran no build, test or audit this round. I read the diff, the surrounding code and the implementer's recorded results. Those results cover the fix: the build left existing packages untouched, the consumer test passed without a preliminary build, the pack workflow passed its package gate with no test grants, and the audit had 0 failures and 1 warning.

I added the round 2 result and final counts to work.md and left it unstaged. The local branch is 13 commits behind master according to `ganda context`, which did not fetch.
