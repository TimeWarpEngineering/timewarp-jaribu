# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: bf8608f16849bd9df76e25e4a67fe23440caee59..14a042ac601ec5e0034e8081d2b846cb7ad1c54e
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/endpoints/workflow-command.cs:225

Opportunity (deletion). The forced DotNet.Build(...).WithNoIncremental() before DotNet.Pack was obsolete, and the Design text justifying it was no longer true. Trigger (produced): every `dev workflow --pack` run. Impact: an extra forced rebuild per packable project and a false recorded reason. Fix: delete the build block and correct the Design region. Resolved in f5d4430 and unchanged by d3d6742: PackAsync makes one DotNet.Pack call per project with JaribuExposeInternals=false. Recurrence: the release gate rejects any packed assembly that grants internals.

### M2 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-jaribu/single-file-tests/mtp/testing-platform-props.transitive-consumer.cs:17

Violation of the file's own Design region, comment only, so rated a suggestion. The note described GeneratePackageOnBuild and NU5026 behaviour that this change removed, and the preliminary Release build was no longer needed. Trigger (produced): removal of the setting. Impact: a false reason for the test's steps. Fix: rewrite the note and remove the build. Resolved in f5d4430 and unchanged by d3d6742. Recurrence: none practical.

### M3 — Severity: nit — Status: fixed

- Location: documentation/developer/guides/releasing.md:28

Opportunity (documentation drift). The guide described a `--no-incremental` rebuild and did not mention `dotnet pack`. Trigger (produced): this change moved package creation out of the build. Impact: the guide described the old mechanism. Fix: describe the `dotnet pack` call. Resolved in f5d4430 and unchanged by d3d6742. Recurrence: none needed.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-jaribu-analyzers/timewarp-jaribu-analyzers.csproj:4

Opportunity (deletion). The GeneratePackageOnBuild=false lines in the analyzers and instrument projects only overrode the removed repo setting. Trigger (produced): the removed setting. Impact: dead opt-outs suggested a repo-wide switch still existed. Fix: delete both lines and keep IsPackable=false. Resolved in f5d4430 and unchanged by d3d6742. Recurrence: none needed.

## Reviewer notes

Reviewed the delta since round 2: d3d6742 in source/timewarp-jaribu/build/timewarp.jaribu.targets, the updated work.md record, the red CI run 52077214360, and the code the change reaches (tautology-fixture, the CI and MTP runners, timewarp-jaribu.csproj, the pack step and the package layout gate).

Root cause: the instrumenter was built by an MSBuild task call that never restored it. The Restore;Publish call in PackJaribuInstrumenter had been restoring it whenever a build also packed. Removing GeneratePackageOnBuild exposed that as NETSDK1004, in the Ubuntu standalone compile step and in the macOS isolated coverage build.

The fix is sound. A ProjectReference puts the instrumenter in the restore graph. ReferenceOutputAssembly=false and PrivateAssets=all keep it out of references and package dependencies. OutputItemType supplies the real output path, which replaces the hard-coded bin path that was wrong under ArtifactsPath. In the shipped package the tool DLL exists, so the reference is skipped and the instrumenter is found as before. No check was silenced or weakened.

Targeted check, because the record covered only the isolated case: `dotnet build tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs -c Release` in a clean temporary copy. It restored and built the instrumenter, passed, and produced no nupkg.

The goal restatement matches the task, with no misread. M1 to M4 remain fixed. No new findings.
