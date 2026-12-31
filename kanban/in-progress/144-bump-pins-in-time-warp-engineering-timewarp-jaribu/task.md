# Bump pins in TimeWarpEngineering/timewarp-jaribu

## Description

Bump pins in TimeWarpEngineering/timewarp-jaribu.
An upstream repo released these packages in this wave, and the central pin is behind that version:
- TimeWarp.Amuru 3.0.0-beta.23 -> 3.0.0-beta.24 (library: source/timewarp-jaribu/timewarp-jaribu.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Amuru.Tools 3.0.0-beta.23 -> 3.0.0-beta.24 (library: source/timewarp-jaribu/timewarp-jaribu.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
Move each pin to the released version.

Version: set <Version> in source/Directory.Build.props from 1.0.0-beta.32 to 1.0.0-beta.33 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- Minted by ganda task wave run 20261231T120234Z-bfd3f2
- Wave plan: release 1.0.0-beta.33
