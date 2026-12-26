# Correct the documents that the answers affect

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 124
- 127
- 129
- 132
- 135

Part of this waits for the decision about prove mode in the tasks above.

## Decisions

- Run prove mode once on this repository. Delete it if it finds no weak test worth fixing.
- `dev framework-compare` is deleted.
- Yes. The durations file is written only when `JARIBU_DURATIONS_PATH` is set.
- Yes. The nightly benchmark job is deleted once pull requests build the benchmark projects.
- Yes. A test can read the cancellation token of the run.

## Checklist

- [ ] **RR-tautology-10:** Documentation drift: tautology statements.
- [ ] **RR-run-artifacts-10:** Documentation drift: telemetry and durations statements.
- [ ] **RR-runner-tests-11:** Documentation drift: test plan, readme, architecture, and skill.
- [ ] **RR-benchmarks-11:** Documentation drift: benchmark statements.

## What to do

- Each document waits only for its own question:

| Document | Waits for | Finding |
|----------|-----------|---------|
| `documentation/tautology.md` and the analyzer's release notes | Q2 | RR-tautology-10 |
| `documentation/telemetry.md` | Q5 | RR-run-artifacts-10 |
| `benchmarks/readme.md` | Q4, Q8 | RR-benchmarks-11 |
| `test-plan.md`, `readme.md`, `documentation/architecture.md`, and the skill | Q2, Q4, Q11 | RR-runner-tests-11 |

## Findings

### RR-tautology-10

- **Fix:** correct each statement, and move the four rules to `AnalyzerReleases.Shipped.md`.

### RR-run-artifacts-10

- **Fix:** correct the first two and delete the third.

### RR-runner-tests-11

- **Fix:** correct the documents and delete the loose comments. In `test-plan.md`, replace the file lists with a
  link to the folder.

### RR-benchmarks-11

- **Fix:** correct the text with the finding it belongs to. Remove the release-candidate section.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T49 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
