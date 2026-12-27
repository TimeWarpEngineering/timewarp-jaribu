# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 288a4c40b0e5f417375cd9b05b99fbd123be0f50..1793c27999abeaa576849ee48266405bd268c9c5
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/endpoints/workflow-command.cs:225

Opportunity (deletion). The forced DotNet.Build(...).WithNoIncremental() before DotNet.Pack was obsolete, and the Design text justifying it was no longer true. Trigger (produced): every `dev workflow --pack` run. Impact: an extra forced rebuild per packable project and a false recorded reason. Fix: delete the build block and correct the Design region. Resolved in f5d4430: the build and its exit-code check are gone, DotNet.Pack keeps JaribuExposeInternals=false and its own exit-code check, and Design lines 25-27 say pack compiles without the grants. The recorded pack workflow passed the package gate with no grants. Recurrence: the release gate rejects any packed assembly that grants internals.

### M2 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-jaribu/single-file-tests/mtp/testing-platform-props.transitive-consumer.cs:17

Violation of the file's own Design region, comment only, so rated a suggestion. The note described GeneratePackageOnBuild and NU5026 behaviour that this change removed, and the preliminary Release build was no longer needed. Trigger (produced): removal of the setting. Impact: a false reason for the test's steps. Fix: rewrite the note and remove the build. Resolved in f5d4430: lines 17-19 say pack does not emit the referenced project's package, the build and its assertion are gone, and both pack calls and all package and consumer assertions remain. The recorded test run passed without the preliminary build. Recurrence: none practical.

### M3 — Severity: nit — Status: fixed

- Location: documentation/developer/guides/releasing.md:28

Opportunity (documentation drift). The guide described a `--no-incremental` rebuild and did not mention `dotnet pack`. Trigger (produced): this change moved package creation out of the build. Impact: the guide described the old mechanism. Fix: describe the `dotnet pack` call. Resolved in f5d4430: the guide says pack deletes artifacts/packages, then runs `dotnet pack` for each packable project with JaribuExposeInternals=false. Recurrence: none needed.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-jaribu-analyzers/timewarp-jaribu-analyzers.csproj:4

Opportunity (deletion). The GeneratePackageOnBuild=false lines in the analyzers and instrument projects only overrode the removed repo setting. Trigger (produced): the removed setting. Impact: dead opt-outs suggested a repo-wide switch still existed. Fix: delete both lines and keep IsPackable=false. Resolved in f5d4430: both lines are gone and IsPackable=false remains in each project. The same line in the tests and benchmarks projects predates this change and stays out of scope. Recurrence: none needed.

## Reviewer notes

Reviewed fix commit f5d4430 against M1 to M4, and read the resulting pack step, the start of the transitive consumer test through its assertions, the packable project files, source/Directory.Build.props and the release guide. A repo search found no remaining reference to the removed rebuild or to NU5026 outside the kanban folder. The remaining GeneratePackageOnBuild=false lines are in tests and benchmarks and were ruled out of scope in round 1. The pack step still clears the output directory first, passes the grants property, checks the exit code, and runs the package gate and consumer check. No assertion was weakened: the only one removed belonged to the deleted preliminary build. The recorded fix pass results cover the change. The restatement matches the task, so there is no misread. All four findings are fixed and there are no new ones.
