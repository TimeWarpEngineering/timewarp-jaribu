# Decide once whether each test runs, is skipped, or is rejected

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 109
- 121

## Decisions

- Yes. A test that a tag filter removes is left out of the results.

## Checklist

- [ ] **RR-runner-05:** One planned-case list instead of five copies of run, skip, or reject.

## What to do

- One function returns the plan for a class: `Execute`, `Skip`, or `Reject` for each case. Discovery lists the plan, and
  the run switches over it. This replaces the separate decisions in RR-runner-05.
- If Q1 is yes, task 121 removes one of those decisions first.

## Findings

### RR-runner-05

- **Where:** `test-filter.cs:163-222`; `test-case-identity.cs:133-144`;
  `test-runner.class-run.cs:132-168`, `:197-235`, `:236-276`; `test-runner.method-run.cs:43-67`
- **Fix:** have one function return the plan for a class as a closed set of cases: `Execute(case)`,
  `Skip(case, reason)`, or `Reject(case, rejection)`. Discovery projects the plan to cases. The run
  switches over it. The three reporting branches in `class-run.cs`, the checks at the top of
  `RunTestWithSinkAsync`, `SelectCases`, and the duplicate loop all go away. A C# 15 union fits.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T32 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
