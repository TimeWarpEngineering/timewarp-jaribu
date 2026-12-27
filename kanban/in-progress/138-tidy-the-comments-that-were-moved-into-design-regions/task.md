# Tidy the comments that were moved into Design regions

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 098
- 099
- 103
- 105
- 107
- 110
- 112
- 113
- 114
- 115
- 120
- 121
- 122
- 129
- 135
- 136

## Checklist

- [ ] **RR-x-03:** Documentation drift: one commit moved 172 comment lines into Design regions, away from their code.

## What to do

- Go through the 43 files by hand. Delete lines that repeat the code, and rewrite the useful ones to name the member they
  describe. It comes last because the other tasks delete or rewrite many of these files.

## Findings

### RR-x-03

- **Where:** 43 files, for example `test-runner.class-run.cs:39-49`,
  `tools/dev-cli/endpoints/workflow-command.cs:41-55`, and
  `source/timewarp-jaribu-testing-platform/jaribu-test-framework.cs:63-71`
- **Fix:** go through the 43 files by hand. Delete lines that restate the code. Rewrite the useful ones to name the
  member they describe, such as the NU5026 note in `workflow-command.cs:52-55`.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.
- The task that deletes prove mode may still be open. Leave the files that belong to prove mode alone.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T50 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
