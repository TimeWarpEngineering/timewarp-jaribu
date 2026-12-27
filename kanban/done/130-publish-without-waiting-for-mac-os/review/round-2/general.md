# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: df7af3e09a7d13254b4cf1c185375f1e262ce09e..bf9dd43198a210769449690a97a98849b1952d96
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: documentation/developer/guides/releasing.md:34

Opportunity (documentation drift). The CI descriptions still called macOS a leg of workflow.yml. Fixed in 9185e8f: releasing.md names only Ubuntu and Windows for pull request CI and for the staged-packages failure case, and says the macOS workflow runs daily or on manual dispatch and does not block publishing. agent.md, readme.md and the Design region in tools/dev-cli/endpoints/ci-test-suite.cs now say macos.yml sets JARIBU_FILTER_TAG=macos in its own workflow. A search outside the kanban folder found no remaining text that places macOS in workflow.yml.

### M2 — Severity: suggestion — Status: fixed

- Location: .github/workflows/macos.yml:5

Opportunity. macos.yml had only a schedule trigger, so nobody could run the macOS tests on demand. Fixed in 9185e8f: workflow_dispatch is now a trigger beside the daily schedule. In the pinned DevCli beta.31, ci-mode.cs maps workflow_dispatch to merge mode, and macos.yml does not pass --pack, so a manual run builds and tests without packing or publishing.

## Reviewer notes

I reviewed the fix delta since round 1 (9185e8f plus the kanban commits), and reread the full product diff, the task and the recorded results. M1: each place round 1 named now matches the workflows, and a repo-wide search for macOS and leg wording found no other stale description. The remaining 'every matrix leg' and 'after every leg passes' lines in releasing.md are still correct for Ubuntu and Windows. M2: the new workflow_dispatch trigger is the only change to macos.yml. I read ci-mode.cs in the pinned DevCli beta.31 package and this repo's workflow-command.cs: only a release event selects the publishing path, so a manual or scheduled macOS run takes the build and test path. The change to ci-test-suite.cs is comments only, so no test is needed for it. The recorded build, audit and YAML checks cover the fix. The goal restatement still matches the task; the two added lines describe the findings, so there is no misread to record. Conclusion: both findings are fixed and there are no new ones.
