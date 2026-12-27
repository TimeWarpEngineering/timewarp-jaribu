# Use the released .NET 11 SDK in CI

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-build-release-01:** CI builds and ships with a release candidate of the .NET 11 SDK.

## What to do

- Delete `dotnet-quality: 'preview'` at `.github/workflows/workflow.yml:75` and `:218`, and at
  `.github/workflows/benchmark.yml:34`.
- **Done when** the CI log shows a released 11.0 SDK.

## Findings

### RR-build-release-01

- **Where:** `.github/workflows/workflow.yml:75`, `:218`; `.github/workflows/benchmark.yml:34`
- **Fix:** delete the three `dotnet-quality` lines.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T2 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
