# Let a test read the cancellation token

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 098

## Decisions

- Yes. A test can read the cancellation token of the run.

## Checklist

- [ ] **RR-runner-tests-10:** Evidence gap: a test body cannot see the run's cancellation token.

## What to do

- **If yes:** expose it as a public property that also reflects the method's timeout.
- **If no:** remove the advice at `skills/tw-jaribu/SKILL.md:205`.
- Either way, record the answer in the Design region of `test-runner.cancellation.cs`, and rename the fixture
  `CancellationToken_Should_BeSupported`, which shows an error.

## Findings

### RR-runner-tests-10

- **Where:** `core/test-runner.edges.cs:146`, `:308-315`;
  `source/timewarp-jaribu/test-runner.cancellation.cs:37`; `skills/tw-jaribu/SKILL.md:205`
- **Fix:** decide, and record the answer in the Design region of `test-runner.cancellation.cs`. Recommended: expose
  the token as a public property, linked to the method's timeout. The value already flows with the test. Otherwise
  remove the advice from the skill. Rename the fixture either way.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T47 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
