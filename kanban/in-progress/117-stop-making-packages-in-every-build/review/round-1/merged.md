# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: bf8608f16849bd9df76e25e4a67fe23440caee59..288a4c40b0e5f417375cd9b05b99fbd123be0f50
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: tools/dev-cli/endpoints/workflow-command.cs:229

Opportunity (deletion). The forced DotNet.Build(...).WithNoIncremental() before DotNet.Pack is obsolete, and the Design text at lines 42-43 that justifies it ("An incremental pack can reuse the Release test assembly with its grants") is no longer true. Trigger (produced): every `dev workflow --pack` run. Pack used to skip compiling because GeneratePackageOnBuild disabled its build. With the setting gone, pack builds, and the SDK hashes the InternalsVisibleTo attributes into AssemblyInfoInputs.cache (Microsoft.NET.GenerateAssemblyInfo.targets:171-203), so changing JaribuExposeInternals recompiles the assembly. Targeted check, run to test this one claim in a temporary copy: `dotnet build` of the testing platform project in Release (grants present in the DLL), then `dotnet pack -c Release -p:JaribuExposeInternals=false -o out`. The packed DLL had 0 grants. Impact: each packable project gets an extra forced rebuild in CI, and the Design region records a false reason. Fix: delete the DotNet.Build block and its exit-code check, keep the DotNet.Pack call, and rewrite Design lines 25-27 and 42-45 to say that pack compiles with grants off. Recurrence: ReleaseGate.RequirePackageGrantsNoInternals already fails the pack step if a grant ever ships.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-jaribu/single-file-tests/mtp/testing-platform-props.transitive-consumer.cs:18

Violation of the file's own Design region, comment only, so rated a suggestion. Lines 18-22 still say GeneratePackageOnBuild writes the TimeWarp.Jaribu package to the repo package output, and that dotnet pack does not compile, so the test builds Release first. Trigger (produced): this change removed that setting. Impact: the next reader gets a false reason for the test's steps, and the separate `dotnet build` at lines 81-88 is no longer needed because both packs now build. Fix: rewrite the note to say that pack does not emit the referenced project's package, so the test packs the core project too. Remove the NU5026 sentence and the preliminary Release build with its assertion. Keep both pack calls and every package and consumer assertion. Recurrence: none practical beyond searching for a setting's name when removing it.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: documentation/developer/guides/releasing.md:28

Opportunity (documentation drift). The guide says pack "rebuilds each packable project with `--no-incremental` and `JaribuExposeInternals=false`" and never mentions the `dotnet pack` call that now creates the packages. Trigger (produced): this change moved package creation out of the build. Impact: the guide describes the old mechanism. Fix: say that pack deletes `artifacts/packages`, then runs `dotnet pack` for each packable project with `JaribuExposeInternals=false`. Drop `--no-incremental` if M1 removes the rebuild. Recurrence: none needed.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-jaribu-analyzers/timewarp-jaribu-analyzers.csproj:5

Opportunity (deletion). `<GeneratePackageOnBuild>false</GeneratePackageOnBuild>` here and in source/timewarp-jaribu-instrument/timewarp-jaribu-instrument.csproj:5 existed only to override the `true` in source/Directory.Build.props that this change removed. The SDK default is already false (Microsoft.NET.Sdk.props:121). Trigger (produced): the removed setting. Impact: two dead opt-outs suggest that a repo-wide switch still exists. Fix: delete both lines and keep `<IsPackable>false</IsPackable>`. The same line in the tests and benchmarks projects was redundant before this change and is out of scope. Recurrence: none needed.

## Reviewer summary

Round 1 review of task 117 at 288a4c40. The change does what the card asks. GeneratePackageOnBuild is gone from source/Directory.Build.props, ordinary builds write no nupkg, and the pack step now calls dotnet pack with JaribuExposeInternals=false. I found no bugs, and the restatement matches the task.

Four follow-ups are open: two suggestions and two nits. The main one is M1. The forced rebuild kept in front of pack only existed because the removed setting stopped pack from compiling, so the Design comment that justifies it is no longer true. M2 to M4 are comments, a guide and opt-out settings that this change left stale.

I ran one targeted check for M1 in a temporary copy outside the repo, since deleted. I built the testing platform project in Release and its assembly carried the test grants. An incremental dotnet pack with JaribuExposeInternals=false then produced an assembly with none. The same check showed no nupkg after the build. I did not run the full build, the test suite or the audit; for those I relied on the recorded results, which cover the change. I added a review note to work.md. The disposition waits for the fix pass.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
