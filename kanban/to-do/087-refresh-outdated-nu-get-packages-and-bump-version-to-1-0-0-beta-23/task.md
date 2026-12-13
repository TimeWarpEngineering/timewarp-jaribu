# Refresh outdated NuGet packages and bump version to 1.0.0-beta.23

## Description

Take every package `ganda nuget outdated` reported on 2026-12-13 and set the next prerelease
version, so one release carries them. Edit `Directory.Packages.props` in this repo only.

| Package | From | To | Use |
|---------|------|----|-----|
| TimeWarp.Amuru | 3.0.0-beta.14 | 3.0.0-beta.15 | library: `source/timewarp-jaribu/timewarp-jaribu.csproj` |
| TimeWarp.Amuru.Tools | 3.0.0-beta.14 | 3.0.0-beta.15 | library: `source/timewarp-jaribu/timewarp-jaribu.csproj` |
| TimeWarp.Nuru | 4.0.0-beta.22 | 4.0.0-beta.23 | dev-only: `tools/dev-cli/Directory.Build.props` |
| TimeWarp.Nuru.DevCli | 4.0.0-beta.22 | 4.0.0-beta.23 | dev-only: `tools/dev-cli/Directory.Build.props` |
| TUnit | 1.90.6 | 1.92.1 | dev-only: `benchmarks/tunit/tunit-bench.csproj` |

Version: set `<Version>` in `source/Directory.Build.props` from 1.0.0-beta.22 to 1.0.0-beta.23
in this pull request. The last GitHub release is `v1.0.0-beta.22`. The prerelease suffix is
`-beta.N`, never `+beta.N`. This task does not cut the release.

If `ganda nuget outdated` lists a newer version of one of these, or another package, when the
work starts, take that too and list it in `## Results`.

## Checklist

- [ ] `Directory.Packages.props` pins the five packages at the `To` versions above
- [ ] `<Version>` in `source/Directory.Build.props` is 1.0.0-beta.23
- [ ] `./bin/dev build` is clean, and the tests that cover the types calling TimeWarp.Amuru pass
- [ ] The dev CLI still builds on the new DevCli: `./bin/dev test <file>` and `./bin/dev benchmark list` run
- [ ] The TUnit benchmark project still builds
- [ ] `ganda nuget outdated` reports nothing outdated
- [ ] `ganda repo audit` passes, including `package-pin-currency`

## Session

- Created: a46fc965-ddd2-4a3d-85b1-a6bdc71a1516 (2026-12-13), filed for Steven after `ganda nuget outdated`
