# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: bf8608f16849bd9df76e25e4a67fe23440caee59..288a4c40b0e5f417375cd9b05b99fbd123be0f50
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tools/dev-cli/endpoints/workflow-command.cs:229

Opportunity (deletion). The forced DotNet.Build(...).WithNoIncremental() before DotNet.Pack is obsolete, and the Design text at lines 42-43 that justifies it ("An incremental pack can reuse the Release test assembly with its grants") is no longer true. Trigger (produced): every `dev workflow --pack` run. Pack used to skip compiling because GeneratePackageOnBuild disabled its build. With the setting gone, pack builds, and the SDK hashes the InternalsVisibleTo attributes into AssemblyInfoInputs.cache (Microsoft.NET.GenerateAssemblyInfo.targets:171-203), so changing JaribuExposeInternals recompiles the assembly. Targeted check, run to test this one claim in a temporary copy: `dotnet build` of the testing platform project in Release (grants present in the DLL), then `dotnet pack -c Release -p:JaribuExposeInternals=false -o out`. The packed DLL had 0 grants. Impact: each packable project gets an extra forced rebuild in CI, and the Design region records a false reason. Fix: delete the DotNet.Build block and its exit-code check, keep the DotNet.Pack call, and rewrite Design lines 25-27 and 42-45 to say that pack compiles with grants off. Recurrence: ReleaseGate.RequirePackageGrantsNoInternals already fails the pack step if a grant ever ships.

### M2 — Severity: suggestion — Status: open

- Location: tests/timewarp-jaribu/single-file-tests/mtp/testing-platform-props.transitive-consumer.cs:18

Violation of the file's own Design region, comment only, so rated a suggestion. Lines 18-22 still say GeneratePackageOnBuild writes the TimeWarp.Jaribu package to the repo package output, and that dotnet pack does not compile, so the test builds Release first. Trigger (produced): this change removed that setting. Impact: the next reader gets a false reason for the test's steps, and the separate `dotnet build` at lines 81-88 is no longer needed because both packs now build. Fix: rewrite the note to say that pack does not emit the referenced project's package, so the test packs the core project too. Remove the NU5026 sentence and the preliminary Release build with its assertion. Keep both pack calls and every package and consumer assertion. Recurrence: none practical beyond searching for a setting's name when removing it.

### M3 — Severity: nit — Status: open

- Location: documentation/developer/guides/releasing.md:28

Opportunity (documentation drift). The guide says pack "rebuilds each packable project with `--no-incremental` and `JaribuExposeInternals=false`" and never mentions the `dotnet pack` call that now creates the packages. Trigger (produced): this change moved package creation out of the build. Impact: the guide describes the old mechanism. Fix: say that pack deletes `artifacts/packages`, then runs `dotnet pack` for each packable project with `JaribuExposeInternals=false`. Drop `--no-incremental` if M1 removes the rebuild. Recurrence: none needed.

### M4 — Severity: nit — Status: open

- Location: source/timewarp-jaribu-analyzers/timewarp-jaribu-analyzers.csproj:5

Opportunity (deletion). `<GeneratePackageOnBuild>false</GeneratePackageOnBuild>` here and in source/timewarp-jaribu-instrument/timewarp-jaribu-instrument.csproj:5 existed only to override the `true` in source/Directory.Build.props that this change removed. The SDK default is already false (Microsoft.NET.Sdk.props:121). Trigger (produced): the removed setting. Impact: two dead opt-outs suggest that a repo-wide switch still exists. Fix: delete both lines and keep `<IsPackable>false</IsPackable>`. The same line in the tests and benchmarks projects was redundant before this change and is out of scope. Recurrence: none needed.

## Reviewer notes

Reviewed the two product files in the diff, the four source projects and their pack targets, the release gate callers, the transitive-consumer test, the releasing guide, the workflow's artifact paths and the SDK targets behind the NU5026 and grants notes. The pack step is correct: the output directory is cleared first, the grants property is passed to both the build and the pack, exit codes are checked, and VerifyPackages plus the consumer check still guard the result. Nothing found in the repo depends on packages written by an ordinary build. The recorded results cover the build, the affected tests, the pack workflow and the audit. The restatement matches the card, so there is no misread. No bugs found. The remaining work is finishing the removal: an unnecessary forced rebuild with a false justification (M1), a stale test Design note and build step (M2), guide drift (M3) and two dead opt-outs (M4).
