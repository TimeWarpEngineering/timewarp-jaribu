# Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-jaribu

## Description

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-jaribu.
Filter: (all)
Outdated:
  TimeWarp.Nuru 4.0.0-beta.16 -> 4.0.0-beta.18 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.Nuru.DevCli 4.0.0-beta.16 -> 4.0.0-beta.18 (dev-only: tools/dev-cli/Directory.Build.props)
  TUnit 1.87.0 -> 1.87.12 (dev-only: benchmarks/tunit/tunit-bench.csproj)
Every outdated pin is dev-only. Bump them. Do not change <Version> in source/Directory.Build.props: the wave merges this task and does not release this repo.
Edit Directory.Packages.props in this repo only.

## Session

- Minted by ganda task wave run 20261126T021837Z-0cb631
