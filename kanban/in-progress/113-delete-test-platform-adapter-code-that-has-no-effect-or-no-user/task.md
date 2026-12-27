# Delete test-platform adapter code that has no effect or no user

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-testing-platform-03:** Delete the SDK 10 warning fallback; no supported host reaches it.
- [ ] **RR-testing-platform-05:** `EnableJaribuRunner` has no user.
- [ ] **RR-testing-platform-07:** Adapter code that has no effect can be deleted.

## What to do

- The fallback for SDK 10, with its harness filter. Change the test to expect one warning and no skipped nodes.
- `EnableJaribuRunner`, its part of the sandbox test, and its readme section.
- `TreeNodeFilterCapability`, the escaping of `/` in `mtp-tree-filter.cs:102-110`, and the second copy of the case
  predicate. The session stack belongs to T20.

## Findings

### RR-testing-platform-03

- **Where:** `jaribu-test-framework.cs:230`, `:303`, `:311-320`, `:399-450`;
  `mtp/mtp-validation-harness.cs:174-178`; `mtp/mtp-node-identity.cs:21-24`
- **Fix:** delete `HostDropsOutputDeviceWarnings`, `WarningDisplayName`, the Skipped-node branch, and
  the harness filter. Tighten the test to expect one warning line and zero skipped nodes.

### RR-testing-platform-05

- **Where:** `buildTransitive/timewarp.jaribu.testingplatform.targets:14-24`;
  `mtp/testing-platform-props.transitive-consumer.cs:157-174`, `:187-189`, `:309-325`;
  `readme.md:337-345`
- **Fix:** delete both conditional blocks, the opt-in project in the sandbox test, and the readme
  section. The targets file keeps one rule: without a direct reference,
  `IsTestingPlatformApplication` is false. The test loses one restore and build.

### RR-testing-platform-07

- **Fix:** delete them, and build the predicate once above the branch.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T21 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
