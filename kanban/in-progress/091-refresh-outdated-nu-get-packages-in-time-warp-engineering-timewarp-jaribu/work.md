# Work — task 091

## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-jaribu (filter TimeWarp*).
- TimeWarp.Terminal 2.0.0-beta.8 -> 2.0.0-beta.9 (library pin).
- TimeWarp.Build.Tasks 2.0.1-beta.3 -> 2.0.1-beta.4 (dev-only).
- TimeWarp.SourceGenerators 1.0.0-beta.22 -> 1.0.0-beta.23 (dev-only).
- Bump the dev-only pins in this same task, so one release carries them.
- After the bump, build; commit the bump; for each new diagnostic id run `ganda repo fix <ID> --dry-run`, apply shipped code fixes with `ganda repo fix <ID>` and commit; hand-fix ids with no code fix and leftover sites; hand-fix text-deleting ids (TWA0053).
- Edit Directory.Packages.props in this repo only.
- Set <Version> in source/Directory.Build.props from 1.0.0-beta.24 to 1.0.0-beta.25 (suffix -beta.N).
