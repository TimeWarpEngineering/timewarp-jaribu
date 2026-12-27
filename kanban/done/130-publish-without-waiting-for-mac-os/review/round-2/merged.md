# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: df7af3e09a7d13254b4cf1c185375f1e262ce09e..bf9dd43198a210769449690a97a98849b1952d96
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/developer/guides/releasing.md:34

Opportunity (documentation drift). The CI descriptions still called macOS a leg of workflow.yml. Fixed in 9185e8f: releasing.md names only Ubuntu and Windows for pull request CI and for the staged-packages failure case, and says the macOS workflow runs daily or on manual dispatch and does not block publishing. agent.md, readme.md and the Design region in tools/dev-cli/endpoints/ci-test-suite.cs now say macos.yml sets JARIBU_FILTER_TAG=macos in its own workflow. A search outside the kanban folder found no remaining text that places macOS in workflow.yml.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: .github/workflows/macos.yml:5

Opportunity. macos.yml had only a schedule trigger, so nobody could run the macOS tests on demand. Fixed in 9185e8f: workflow_dispatch is now a trigger beside the daily schedule. In the pinned DevCli beta.31, ci-mode.cs maps workflow_dispatch to merge mode, and macos.yml does not pass --pack, so a manual run builds and tests without packing or publishing.

## Reviewer summary

Round 2 review of bf9dd43, covering the fix pass in 9185e8f. Both round 1 suggestions are fixed and I found nothing new, so the disposition is clean.

M1: the release guide, agent.md, readme.md and the ci-test-suite.cs Design region now say Ubuntu and Windows gate publishing, and that macOS runs separately in macos.yml. A search of the repo outside the kanban folder found no remaining text that calls macOS a leg of workflow.yml.

M2: macos.yml now has a workflow_dispatch trigger. I read the pinned TimeWarp.Nuru.DevCli beta.31 source: a manual dispatch selects merge mode, so this workflow builds and tests but cannot pack or publish.

I ran no build, tests or audit. The recorded results cover the change: the build passed, the audit passed 50 checks, and the workflow YAML checks passed. Neither workflow has run on GitHub with this change yet. The record lists two smoke checks for after the merge: watch the next master push, and dispatch macos.yml by hand. A macOS-only regression can now reach a published package before the daily run reports it, which follows from the task's decision.

I added a round 2 line to work.md and left it unstaged.
