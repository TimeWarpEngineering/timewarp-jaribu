# Stop making packages in every build

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 116

## Checklist

- [ ] **RR-build-release-07:** Evidence gap: every build also makes packages that nobody uses.

## What to do

- Remove `GeneratePackageOnBuild` (`source/Directory.Build.props:9`), and use `dotnet pack` in the pack step. Read the
  NU5026 note in the `workflow-command.cs` Design region first.
- If the setting must stay, write the reason beside it. The time saved has not been measured.

## Findings

### RR-build-release-07

- **Where:** `source/Directory.Build.props:9`; `Directory.Build.props:10-11`
- **Fix:** remove the setting, and use `dotnet pack` with the release property in the pack step. Check first that
  this compiles, because the NU5026 error described in that Design region comes from the setting.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T26 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
