# Run the child-process tests in one test leg only

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 105
- 107

## Decisions

- Yes. The tests that start child processes run once in each `dev test`.

## Checklist

- [ ] **RR-runner-tests-03:** Child-process tests run in both legs; one pass takes about 200 s in CI.

## What to do

- Use the timings from task 105 to choose the classes. The review measured six, about 200 seconds in one CI pass.
- Move them from the shared list to the ci-runner's own list. Do not use a tag for this, because that would drop the
  coverage tests from the macOS and Windows legs.

## Findings

### RR-runner-tests-03

- **Where:** `multi-file-runners/ci-safe-tests.props`; `tools/dev-cli/endpoints/ci-test-suite.cs:6`, `:51-52`
- **Fix:** move these six entries out of the shared list and into the ci-runner's own list. The second leg still
  runs every in-process test through the adapter. A class tag would not work, because a class whose tag misses is
  skipped, and that would drop the coverage tests from the macOS and Windows legs.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T43 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
