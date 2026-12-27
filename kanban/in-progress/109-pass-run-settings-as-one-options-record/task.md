# Pass run settings as one options record

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 108

## Checklist

- [ ] **RR-runner-07:** One run options record instead of 13 positional settings.

## What to do

- Add `TestRunOptions` with one include list and one exclude list. Resolve the tags once, at the outermost call.
- Callers found by the review: timewarp-ganda (`filterTag`, `allowEmpty`), timewarp-nuru (`allowEmpty`), and this
  repository. They change when they update the package.

## Findings

### RR-runner-07

- **Where:** `test-runner.summary.cs:31-40`, `:85-95`, `:164-173`, `:283-293`;
  `test-runner.class-entry.cs:9-21`, `:40-53`; `test-runner.class-run.cs:58-71`;
  `test-runner.discovery.cs:23-31`; `test-case-identity.cs:147-155`
- **Fix:** one `TestRunOptions` record with a single include list and a single exclude list. Resolve
  it once at the outermost entry point and pass the resolved `TagSelection` down. Breaking the
  named arguments is allowed. The callers found are ganda (`filterTag`, `allowEmpty`), nuru
  (`allowEmpty`), and this repository.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T16 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
