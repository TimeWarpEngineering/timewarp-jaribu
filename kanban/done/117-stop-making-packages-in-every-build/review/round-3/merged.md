# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: bf8608f16849bd9df76e25e4a67fe23440caee59..14a042ac601ec5e0034e8081d2b846cb7ad1c54e
- Round: 3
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

Opportunity (deletion). The forced DotNet.Build(...).WithNoIncremental() before DotNet.Pack was obsolete, and the Design text justifying it was no longer true. Trigger (produced): every `dev workflow --pack` run. Impact: an extra forced rebuild per packable project and a false recorded reason. Fix: delete the build block and correct the Design region. Resolved in f5d4430 and unchanged by d3d6742: PackAsync makes one DotNet.Pack call per project with JaribuExposeInternals=false. Recurrence: the release gate rejects any packed assembly that grants internals.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-jaribu/single-file-tests/mtp/testing-platform-props.transitive-consumer.cs:17

Violation of the file's own Design region, comment only, so rated a suggestion. The note described GeneratePackageOnBuild and NU5026 behaviour that this change removed, and the preliminary Release build was no longer needed. Trigger (produced): removal of the setting. Impact: a false reason for the test's steps. Fix: rewrite the note and remove the build. Resolved in f5d4430 and unchanged by d3d6742. Recurrence: none practical.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: documentation/developer/guides/releasing.md:28

Opportunity (documentation drift). The guide described a `--no-incremental` rebuild and did not mention `dotnet pack`. Trigger (produced): this change moved package creation out of the build. Impact: the guide described the old mechanism. Fix: describe the `dotnet pack` call. Resolved in f5d4430 and unchanged by d3d6742. Recurrence: none needed.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-jaribu-analyzers/timewarp-jaribu-analyzers.csproj:4

Opportunity (deletion). The GeneratePackageOnBuild=false lines in the analyzers and instrument projects only overrode the removed repo setting. Trigger (produced): the removed setting. Impact: dead opt-outs suggested a repo-wide switch still existed. Fix: delete both lines and keep IsPackable=false. Resolved in f5d4430 and unchanged by d3d6742. Recurrence: none needed.

## Reviewer summary

Round 3 review of task 117, covering the CI fix since round 2 (commit d3d6742, branch tip 14a042a). The fix is correct, I found nothing new, and M1 to M4 stay fixed. The disposition is clean.

CI went red on Ubuntu and macOS with NETSDK1004. Packing in every build had also been restoring the instrumenter project as a side effect, and removing it exposed that. The fix makes the instrumenter a private project reference of any instrumented project in this repo, so it is restored with the fixture. The targets file then uses the instrumenter's real output path, which also works for isolated coverage builds. Package consumers still use the tool shipped inside the package.

The recorded results covered the macOS failure (isolated artifacts) but not the Ubuntu one. I ran one targeted check for it: the exact runfile build that failed in CI, `dotnet build tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs -c Release`, in a clean temporary copy. It restored and built the instrumenter, passed, and made no packages. I did not run the full build, the test suite, the audit or the pack step.

Still to watch:
- CI has not run on the fix yet. The only run on the branch is the earlier red one.
- GitHub shows PR 113 as conflicting with master. The conflict is only in this task's work.md, at the older commit the PR points to (d3d6742). The current tip merges cleanly with master in a local preview, so pushing it should clear the conflict and let CI start.
- The changed targets file ships in the TimeWarp.Jaribu package, and the pack and consumer check was not rerun after this fix. The package path reads as unchanged, and the Ubuntu CI job runs that check.

I added the round 3 result to work.md and left it unstaged. I deleted my temporary copy. A hook blocked deleting its build cache folder, so `~/.local/share/dotnet/runfile/run-ci-tests-f2f6586405ee05db4867879310a4893c0e42f3d2065977341e5bb7b58cf3ea6b` remains and is safe to remove.
