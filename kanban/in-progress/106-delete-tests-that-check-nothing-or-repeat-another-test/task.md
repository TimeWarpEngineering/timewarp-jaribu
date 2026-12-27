# Delete tests that check nothing or repeat another test

## Description

The repository review found the problems below. This task fixes them together.

## Decisions

- Yes. A test that a tag filter removes is left out of the results.

## Checklist

- [ ] **RR-runner-tests-01:** Six tag-filter tests assert nothing, and a seventh passes without the filter.
- [ ] **RR-runner-tests-09:** Several tests check the same behavior twice.

## What to do

- Delete the six tests at `test-runner.tag-filtering.cs:29-69`, which only print a line. RR-runner-tests-01 names the test
  that covers each behavior. Correct the file's Purpose.
- Repair `FilterTag_Should_IncludeMatchingClasses`. Neither of its two classes is removed by the filter:
  `SampleTestClassA` has no tag, and a class with no tag matches every filter (`test-filter.cs:313-317`). Add a class with
  a different tag and assert that none of its tests ran. That holds for either answer to Q1. This detail was found while
  writing this file, and nobody has challenged it.
- Merge the duplicate pairs listed in RR-runner-tests-09, and keep the exit-code check. task 108 deletes the `TestHelpers`
  pair.

## Findings

### RR-runner-tests-01

- **Where:** `core/test-runner.tag-filtering.cs:29-69`; `api/test-runner.multi-class-registration.cs:177-189`
- **Fix:** delete the six. Other tests assert the same behavior:

  | Behavior | Test that covers it |
  |----------|---------------------|
  | Match, miss, untagged, any of several | `core/test-runner.tag-filter.cs:33` |
  | Different letter case | `core/test-runner.tag-filter.cs:125` (tag `ci`, filter `CI`) |
  | A method with several tags | `core/test-runner.edges.cs:115` |
  | Environment variable | `core/test-runner.tag-filter.cs:173`; `core/test-runner.filter-parity.cs` |

  Keep the three method-name tests in that file and correct its Purpose. In the seventh test, also assert which
  class was skipped.

### RR-runner-tests-09

- **Fix:** merge any assertion that only one copy has into the other, then delete the first. Keep the exit-code
  check. `output/terminal-sink.tabular-output.cs:148-150` also has three assertions of the form "contains the full
  color code, or contains its ending". The second half makes the first pointless, so assert only the full code.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T13 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
