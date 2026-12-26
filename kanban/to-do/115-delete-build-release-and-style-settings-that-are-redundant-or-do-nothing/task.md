# Delete build, release, and style settings that are redundant or do nothing

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-build-release-02:** `dev build --clean` and the CI clean step do not clean the Release output.
- [ ] **RR-build-release-05:** Delete release code that DevCli or .NET already provides, or that cannot work.
- [ ] **RR-build-release-08:** `.editorconfig` has rules that do nothing.
- [ ] **RR-build-release-09:** Small leftovers: `verify-samples`, unused properties, unpinned coverage tool.

## What to do

- Delete the `--clean` option and its helper from `build-command.cs`. Delete the clean step, its step numbering, and the
  unused `RepoCleanService` field and constructor parameter from `workflow-command.cs`. Keep the service registration at
  `tools/dev-cli/dev.cs:42`, because `dev clean` uses it.
- Replace the code in the RR-build-release-05 table with the shared DevCli or .NET versions. The challenger checked only
  the root fallback and the API key rule, so compare each of the others before deleting it.
- Pin `dotnet-coverage` at the version of the matching library (`workflow.yml:85`). Delete three unused properties from
  `msbuild/repository.props`. Shorten `verify-samples`; the audit requires the command to exist.
- In `.editorconfig`, delete the naming block that IDE1006 turns off, the unused analyzer keys, and the repeated keys. To
  enforce naming instead, turn IDE1006 on and fix what it reports.

## Findings

### RR-build-release-02

- **Where:** `build-command.cs:53`; `workflow-command.cs:137-141`
- **Fix:** delete the `--clean` option with its helper, and the workflow's clean step with its step numbering. Delete the
  unused `RepoCleanService` field and constructor parameter (`workflow-command.cs:74`, `:81`, `:87`).

### RR-build-release-05


### RR-build-release-08

- **Fix:** turn IDE1006 on and fix what it reports, or delete the naming block. Delete the rest.

### RR-build-release-09


## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T24 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
