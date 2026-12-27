# Run Jaribu's analyzer on its own tests, and detect a missing test file

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 106

## Checklist

- [ ] **RR-runner-tests-02:** The suite does not run Jaribu's own analyzer.
- [ ] **RR-runner-tests-06:** A test file missing from the CI list is not noticed.

## What to do

- Add the analyzer project to `tests/Directory.Build.props` as an analyzer reference. Suppress its rules on fixture
  classes that are empty on purpose. The number of reports is unknown until the first build.
- Replace the six names in `test-runner.runner-guards.cs:261-272` with a test that compares the files under
  `single-file-tests/` with the CI lists. Compare with both lists, so that it still works after task 131.

## Findings

### RR-runner-tests-02

- **Where:** `tests/Directory.Build.props:31`; `source/timewarp-jaribu/timewarp-jaribu.csproj:18-21`
- **Fix:** add the analyzer project to `tests/Directory.Build.props` as an analyzer reference, and suppress the
  rules on fixture classes. If that is too noisy, limit the analyzer to classes that are registered or are not
  nested fixtures. That also helps consumers.

### RR-runner-tests-06

- **Where:** `core/test-runner.runner-guards.cs:261-272`; `multi-file-runners/ci-safe-tests.props`;
  `multi-file-runners/mtp-runner/timewarp-jaribu-tests-mtp.csproj:14-35`
- **Fix:** replace the six names with one test. It reads the files under `single-file-tests/` that call
  `RegisterTests<`, and compares them with the list.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T14 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
