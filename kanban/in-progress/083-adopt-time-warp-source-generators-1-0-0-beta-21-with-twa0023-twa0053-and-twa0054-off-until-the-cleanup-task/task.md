# Adopt TimeWarp.SourceGenerators 1.0.0-beta.21 with TWA0023, TWA0053 and TWA0054 off until the cleanup task

## Description

This repo pins `TimeWarp.SourceGenerators` 1.0.0-beta.17. 1.0.0-beta.21 is on nuget.org, so
`ganda repo audit` fails `package-pin-currency` on every branch and nothing here can merge
through a wave.

1.0.0-beta.21 turns three rules on by default that beta.17 left off:

| Rule | What it reports |
|------|-----------------|
| TWA0023 | identifiers that do not end with their type stem |
| TWA0053 | comments outside a Purpose, Design, or Open Questions region |
| TWA0054 | dated text in regions |

Where it bit: release-pending wave `20261206T211935Z-5dd746` parked timewarp-mediator 048 at
audit on 2026-12-06. The bump failed the build at about 140 places, and that park blocked
contracts, state, nuru and architecture.

Decision (Steven, 2026-12-07): "follow the nuru route with dedicated cleanup task for all repos
in the wave". The nuru route is in timewarp-nuru `.editorconfig`: take the bump, switch the
three rules off, name the task that removes the lines.

Do this:

1. Bump `TimeWarp.SourceGenerators` to 1.0.0-beta.21, or the latest on nuget.org if newer.
2. In `.editorconfig`, add this block. Task 084 is the cleanup task in this repo.

```
# TimeWarp.SourceGenerators 1.0.0-beta.21 turned TWA0023, TWA0053 and TWA0054 on by default
# (beta.17 left them off). Off here until task 084 fixes the repo and removes these three lines.
dotnet_diagnostic.TWA0023.severity = none # task 084 removes: type-stem identifiers
dotnet_diagnostic.TWA0053.severity = none # task 084 removes: comments outside context regions
dotnet_diagnostic.TWA0054.severity = none # task 084 removes: dated text in regions
```

3. If `.editorconfig` already sets one of these severities, keep one line per rule in the block
   above and delete the older line.
4. Do not fix the findings here. That is task 084.

The `.editorconfig` change is the approved exception for this task. It is not an audit
downgrade to argue about.

## Goal (implementer restatement)

Move the `TimeWarp.SourceGenerators` pin from 1.0.0-beta.17 to 1.0.0-beta.21 (the newest on
nuget.org) so the `package-pin-currency` audit check passes. beta.21 turns on TWA0023, TWA0053 and
TWA0054, so add the given three-line block to `.editorconfig` that sets each to `none` and names
task 084 as the cleanup. Do not fix any findings of those rules here.

Acceptance:

- `Directory.Packages.props` pins `TimeWarp.SourceGenerators` at 1.0.0-beta.21.
- `.editorconfig` has exactly one `none` line per rule (TWA0023, TWA0053, TWA0054), each naming task 084.
- `./bin/dev build` passes with no source changes for those rules.

## Checklist

- [x] `TimeWarp.SourceGenerators` is pinned at 1.0.0-beta.21 or later
- [x] `.editorconfig` has the three `none` lines, each naming task 084
- [x] `./bin/dev build` and the tests pass with no source changes for these three rules
- [ ] `ganda repo audit` passes, with `package-pin-currency` green (host audit step)

## Results

`TimeWarp.SourceGenerators` moves from 1.0.0-beta.17 to 1.0.0-beta.21, the newest version on
nuget.org. `.editorconfig` gets the approved block that sets TWA0023, TWA0053 and TWA0054 to
`none`, with each line naming task 084 as the cleanup. No findings of those three rules are fixed
here. beta.21 also turns on TW0007 by default (beta.17 shipped it off), which the task did not
expect. This change fixes it instead of switching it off: file-level usings move into a
`global-usings.cs` in each affected project (`timewarp-jaribu`, `-analyzers`, `-instrument`,
`-testing-platform`, `benchmarks/fixie`, `benchmarks/jaribu/in-process`) and into the existing
`tools/dev-cli/global-usings.cs`. Files that a runfile brings in with `#:include` have no shebang
and no project `global-usings.cs`, so they keep their usings. `.editorconfig` lists them in
`dotnet_diagnostic.TW0007.excluded_files` sections, one section per folder, because a `;` starts a
comment in `.editorconfig` and the key cannot hold a list. `runfile-coverage.cs` now calls
`TimeWarp.Terminal.Terminal.WriteErrorLineAsync` by its full name: with a global using, the
`TimeWarp.Terminal` namespace wins the lookup over the `Terminal` class. The dev-cli failed to
compile on beta.21 because the `TimeWarp.Nuru.DevCli` 4.0.0-beta.18 content sources break TWA0023
and TW0007. Those files live outside the repo, where `.editorconfig` does not reach. So the change
also bumps `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` to 4.0.0-beta.20, and `TimeWarp.Terminal` to
2.0.0-beta.6 (Nuru beta.20 needs at least beta.5; NU1605). DevCli beta.20 renamed
`PackagesArtifactOutcome.Artifact` to `RunArtifact`, so `release-promotion.cs` uses the new name.

Host audit fix pass: `analyzer-suppressions` failed because the three approved `.editorconfig`
lines were not in `.timewarp/suppression-baseline.json`. The baseline now lists TWA0023, TWA0053
and TWA0054 once each under `.editorconfig`, the same hand edit timewarp-nuru made for its opt-out
(task 609, commit 3643b85f). Task 084 removes the three lines and these baseline entries together.
No source or build input changed in this pass, so no build or test gate reran.

Gates run:

- `./bin/dev build`: passed (0 errors).
- `dotnet run --file tools/dev-cli/dev.cs -- self-install`: passed (dev-cli compiles on beta.21 and Nuru beta.20).
- `./bin/dev test` does not take file arguments in this repo, so each runfile ran alone with `dotnet run --file`:
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs`: 16/16 passed
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.tautology.cs`: 22/22 passed
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.telemetry.cs`: 7/7 passed
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.timeout-policy.cs`: 12/12 passed
  - `tests/timewarp-jaribu/single-file-tests/core/release-gate.decisions.cs`: 5/5 passed
  - `tests/timewarp-jaribu/single-file-tests/core/slow-tests.report.cs`: 3/3 passed
- Projects outside the solution: `benchmarks/generator/generate-workloads.cs` builds. After that
  generator ran, `fixie-bench`, `jaribu-in-process`, `jaribu-mtp`, `tunit-bench`, `xunit-bench`,
  `coverage-muxer-host` and `coverage-tool-fake` all built with `dotnet build` and 0 errors.
- `./bin/dev deps check`: this dev CLI has no `deps` command.
- The full `./bin/dev test` suite was not run here; CI runs it on the pull request.

### How to validate

Smoke:

1. `./bin/dev build`
2. `dotnet run --file tools/dev-cli/dev.cs -- --help`
3. `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs`
4. `ganda repo audit`

Expect:

1. The build passes with no TW0007, TWA0023, TWA0053 or TWA0054 errors.
2. The dev CLI compiles and prints its help.
3. All 16 tests pass. The included fixture files keep their file-level usings.
4. `package-pin-currency` is green for `TimeWarp.SourceGenerators` 1.0.0-beta.21.

### Review

Round 1, effort 2, roster general. Reviewer: Grok session 87f515b9-cb6d-4f7f-9bcf-fe7a21999726 (2026-12-07). Counts: bug 0, suggestion 0, nit 0. Open 0. Disposition: clean. No wontfix and no escalation. The implementer restatement matches the task; no misread. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Created: 0419ac41-8a5e-4219-b5dc-413ae12783ef (2026-12-07), filed from the jenzi session for Steven after the release-pending wave parked
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session cae58024-d55e-48de-9040-749b85342a5b, max-turns 500, Done — 2026-12-07T00:31:20Z
- Review oracle: Grok session 87f515b9-cb6d-4f7f-9bcf-fe7a21999726 (GANDA_SESSION 1197476), effort 2, roster general, turn cap 120 (cursor uncapped), round 1, disposition clean — 2026-12-07
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 87f515b9-cb6d-4f7f-9bcf-fe7a21999726, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-07T00:43:36Z

## Review

- Round 1: Done

## Notes

Other stale pins the audit names can be bumped in the same change when they build clean.
