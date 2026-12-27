# Correct the documents that no open question affects

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 116

## Checklist

- [ ] **RR-runner-14:** Documentation drift: five runner statements.
- [ ] **RR-testing-platform-10:** Documentation drift: adapter statements.
- [ ] **RR-build-release-10:** Documentation drift: build and release statements.

## What to do

- Correct the statements listed in RR-runner-14, RR-testing-platform-10, and RR-build-release-10. The most misleading is
  `dotnet run -- --filter "Name~Addition"` at `readme.md:392`, because no such option exists.
- Link to the source instead of copying record declarations.
- Leave the loose comments for task 138.
- Open task 088 also edits `documentation/developer/guides/releasing.md`. Do that one first, or combine them.

## Findings

### RR-runner-14

- **Fix:** correct the Design line and the documents. Delete the attribute row. Replace the copied
  record declarations in the readme with a link to the source files.

### RR-testing-platform-10

- **Fix:** correct the documents and comments. Keep the option table in one place and link to it.

### RR-build-release-10

- **Fix:** correct each statement.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T30 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
