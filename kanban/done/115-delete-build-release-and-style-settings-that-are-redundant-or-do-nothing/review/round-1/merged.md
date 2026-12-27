# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 0fa12fb38bb0a5dc63bbf2692e9cdb743bd0968f..d38e59351d99c8100d05996e9e103b34d253d8f5
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/developer/guides/releasing.md:65

Opportunity (documentation drift caused by this change). Two documents still describe behavior this change removed. Trigger (produced): anyone following the release guide or agent.md after this merges. (1) releasing.md:27 says each leg runs 'classify, clean, build (Release), test', but the clean step is gone. (2) releasing.md:65-67 says each NuGet index must answer HTTP 200 and anything else stops the release. That pre-check is deleted: the shared version check treats a 404 as not yet published and stops on any other lookup failure. (3) releasing.md:92 lists the refusal text `Release tag '<tag>' does not match v<Version>`. DevCli's TagAssertion now prints `release tag '<tag>' does not match expected 'v<Version>' from source/Directory.Build.props`. (4) agent.md:121 says 'Clean, then Release build of the solution'. Impact: the guide states a wrong rule for a 404, and searching it for the real refusal text finds nothing. Task 120 corrects only the statements listed in RR-build-release-10, and none of these four is on that list. Fix: edit these four statements to match the code. Leave agent.md:123 ('On release: pack and push') to task 120. Recurrence: no check proposed; the guide could link to the workflow-command.cs Design region instead of repeating its steps.

## Reviewer summary

Round 1 reviewed commit d38e593 against the task card, the implementer's restatement, and the original findings in task 094. The code, build settings, and style changes are correct and complete. One suggestion is open: this change leaves the release guide and agent.md describing steps it removed.

What I checked by reading:
- The shared DevCli 4.0.0-beta.28 code covers what was deleted. Release mode is chosen only by the release event. The tag must equal v plus the version exactly. The version check stops on any NuGet failure except a 404.
- That 404 difference is intended by the original finding, because it allows the first release of a new package id.
- The .NET string reader replaces the hand-written one. An existing test still reads real InternalsVisibleTo names through it.
- The .editorconfig edits keep the last value of every repeated key, so the effective settings do not change.
- Nothing in the repository still uses the deleted options, properties, or helpers.

The restatement matches the task, so no misread was recorded. I ran no build, test, or audit. The recorded results show the build, 13 targeted tests, and the audit passing. The full test suite is not in that record and is left to CI. I wrote no kitchen files. The review disposition still has to be added to Results once the open finding is closed.

## Reviewer detail

fix pass needed for open findings M1
