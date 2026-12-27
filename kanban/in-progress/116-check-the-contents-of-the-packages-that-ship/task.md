# Check the contents of the packages that ship

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-build-release-03:** Nothing checks most of what the core package ships.
- [ ] **RR-tautology-06:** Constructed: the documented setup makes the analyzer treat production methods as tests.

## What to do

- Call DevCli's `NupkgLayoutCheck.FindMissing` for both packages in `VerifyPackages`.
- After the pack step, build one small consumer against `artifacts/packages`. It checks that the analyzer runs. It also
  covers an instrumented project unless task 124 deletes that feature.
- Add `ExcludeAssets="analyzers"` to the package reference shown in `documentation/tautology.md:9-11` and in the skill.
- `ClassLibrary_Should_StayALibrary` could move here. Find out first why it is tagged `windows`, because only ubuntu packs.

## Findings

### RR-build-release-03

- **Where:** `workflow-command.cs:248-300`; `release-gate.cs:136-167`;
  `testing-platform-props.transitive-consumer.cs:104-112`
- **Fix:** call `NupkgLayoutCheck.FindMissing` for both packages in `VerifyPackages`. Then build one small
  consumer against `artifacts/packages` as the last step of pack.

### RR-tautology-06

- **Where:** `tautology-analyzer.cs:310-344`; `documentation/tautology.md:9-11`;
  `skills/tw-jaribu/SKILL.md:79-81`
- **Fix:** add `ExcludeAssets="analyzers"` to the documented reference.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T25 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
