# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 0fa12fb38bb0a5dc63bbf2692e9cdb743bd0968f..d38e59351d99c8100d05996e9e103b34d253d8f5
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: documentation/developer/guides/releasing.md:65

Opportunity (documentation drift caused by this change). Two documents still describe behavior this change removed. Trigger (produced): anyone following the release guide or agent.md after this merges. (1) releasing.md:27 says each leg runs 'classify, clean, build (Release), test', but the clean step is gone. (2) releasing.md:65-67 says each NuGet index must answer HTTP 200 and anything else stops the release. That pre-check is deleted: the shared version check treats a 404 as not yet published and stops on any other lookup failure. (3) releasing.md:92 lists the refusal text `Release tag '<tag>' does not match v<Version>`. DevCli's TagAssertion now prints `release tag '<tag>' does not match expected 'v<Version>' from source/Directory.Build.props`. (4) agent.md:121 says 'Clean, then Release build of the solution'. Impact: the guide states a wrong rule for a 404, and searching it for the real refusal text finds nothing. Task 120 corrects only the statements listed in RR-build-release-10, and none of these four is on that list. Fix: edit these four statements to match the code. Leave agent.md:123 ('On release: pack and push') to task 120. Recurrence: no check proposed; the guide could link to the workflow-command.cs Design region instead of repeating its steps.

## Reviewer notes

Reviewed the whole product diff (.editorconfig, workflow.yml, repository.props, the dev CLI commands, release-gate.cs, repo-root.cs, and the release-gate tests) with its callers, the DevCli 4.0.0-beta.28 source it now relies on, the task 094 findings, and the recorded results.

RR-build-release-02: the --clean option, the CI clean step, its numbering, and the unused RepoCleanService dependency are gone. The registration that dev clean needs stays in dev.cs.

RR-build-release-05: each replacement matches the code it replaces. CiModeDetector selects release only for the release event. TagAssertion compares ordinally to v plus the version evaluated by MSBuild. NuGetVersionService throws on non-404 errors, timeouts, and malformed bodies, and CheckVersionCommand turns that into exit code 1, which the workflow checks. Treating a 404 as unpublished is the difference the original finding asked for. ReadSerializedString keeps the null handling, and malformed data still fails through the BadImageFormatException catch. The mtp-review-cleanups test covers decoding real friend names. The two deleted tests covered only deleted local rules, and the work record says so, so this is not a weakened check. A missing repository root now reports an error and sets exit code 1.

RR-build-release-08: the naming block was inactive because IDE1006 is off. Removing the repeated keys keeps the last effective value of each, and no key is now set twice in the [*.cs] section.

RR-build-release-09: the three deleted properties have no users. The dotnet-coverage pin matches the 18.12.0 library version. verify-samples keeps its route and its nonzero exit.

The restatement agrees with the task. The recorded validation covers the change with a build, targeted tests, and an audit; the full suite is left to CI. The one finding is documentation that this change made inaccurate (M1).
