# Repair `dev slow-tests --signoz`, and record the repository on each span

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-run-artifacts-01:** `dev slow-tests --signoz` cannot read a real SigNoz response.
- [ ] **RR-run-artifacts-06:** Test spans do not say which repository they came from.

## What to do

1. Save a live SigNoz response and make it the test fixture. This confirms the finding, which rests on SigNoz's public
   source and not on a query.
2. Read columns by `columnType` and `aggregationIndex` instead of by name (`slow-tests-signoz.cs:390-399`,
   `:443-450`). Throw when an expected column is missing.
3. Add the repository name to the exported resource (`jaribu-telemetry.export.cs:117-121`), and filter on it. Without
   this, the repaired report mixes every repository's tests.

## Findings

### RR-run-artifacts-01

- **Where:** `slow-tests-signoz.cs:390-399`, `:443-450`, `:163-166`; `fixtures/signoz-slow-tests.json`
- **Fix:** read each column's `columnType` and `aggregationIndex`, which SigNoz sends, instead of its name.
  Throw when an expected column is missing.

### RR-run-artifacts-06

- **Where:** `jaribu-telemetry.export.cs:117-121`; `slow-tests-signoz.cs:89`, `:319-323`
- **Fix:** add a repository name to the exported resource, and filter on it in `--signoz`.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T7 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
