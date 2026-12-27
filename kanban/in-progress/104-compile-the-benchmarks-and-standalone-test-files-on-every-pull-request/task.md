# Compile the benchmarks and standalone test files on every pull request

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 095
- 103

## Decisions

- `dev framework-compare` is deleted.

## Checklist

- [ ] **RR-x-02:** CI does not compile the benchmarks, standalone test files, or `run-tests.cs`.

## What to do

- On the ubuntu leg, build the benchmark projects and each test file that has a shebang line. Let the step find the files
  itself, so that a new one cannot be left out.
- If Q4 deletes the comparison, only the in-process benchmark project remains.
- Measure the time for the test files, which is not known. If it is too slow, build only the changed files on a pull
  request and all of them on a schedule.

## Findings

### RR-x-02

- **Where:** `tools/dev-cli/endpoints/workflow-command.cs:137-154`; `timewarp-jaribu.slnx`;
  `tools/dev-cli/endpoints/ci-test-suite.cs:58-87`
- **Fix:** delete what is not needed first (RR-runner-tests-04, RR-benchmarks-06). Then compile the rest on the ubuntu
  leg: the benchmark projects that stay, and each test file that carries a shebang.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T11 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
