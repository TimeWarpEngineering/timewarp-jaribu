# Refresh outdated NuGet packages and bump version to 1.0.0-beta.21

## Description

Take every package `ganda nuget outdated` reported on 2026-12-10 and set the next prerelease
version, so one release carries them. Edit `Directory.Packages.props` in this repo only.

| Package | From | To | Use |
|---------|------|----|-----|
| TimeWarp.Amuru | 3.0.0-beta.13 | 3.0.0-beta.14 | library: `source/timewarp-jaribu/timewarp-jaribu.csproj` |
| TimeWarp.Amuru.Tools | 3.0.0-beta.13 | 3.0.0-beta.14 | library: `source/timewarp-jaribu/timewarp-jaribu.csproj` |
| Microsoft.CodeAnalysis.NetAnalyzers | 11.0.100 | 11.0.101 | dev-only: `Directory.Build.props` |
| TUnit | 1.87.12 | 1.90.6 | dev-only: `benchmarks/tunit/tunit-bench.csproj` |
| xunit.v3.mtp-v2 | 4.0.3 | 4.0.4 | dev-only: `benchmarks/xunit/xunit-bench.csproj` |

Version: set `<Version>` in `source/Directory.Build.props` from 1.0.0-beta.20 to 1.0.0-beta.21
in this pull request. The last GitHub release is `v1.0.0-beta.20`. The prerelease suffix is
`-beta.N`, never `+beta.N`. This task does not cut the release.

If `ganda nuget outdated` lists a newer version of one of these, or another package, when the
work starts, take that too and list it in `## Results`.

## Checklist

- [ ] `Directory.Packages.props` pins the five packages at the `To` versions above
- [ ] `<Version>` in `source/Directory.Build.props` is 1.0.0-beta.21
- [ ] `./bin/dev build` is clean, and the tests that cover the types calling TimeWarp.Amuru pass
- [ ] The TUnit and xunit benchmark projects still build
- [ ] `ganda nuget outdated` reports nothing outdated
- [ ] `ganda repo audit` passes, including `package-pin-currency`

## Session

- Created: a46fc965-ddd2-4a3d-85b1-a6bdc71a1516 (2026-12-10), filed for Steven after `ganda nuget outdated`
