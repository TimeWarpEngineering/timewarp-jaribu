# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 20a9930f42c4f59ce06d9de9ffad46cc684dbef2..df7af3e09a7d13254b4cf1c185375f1e262ce09e
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/developer/guides/releasing.md:35

Opportunity (documentation drift). The change moves macOS out of workflow.yml, but the text that describes CI still says it is there. Trigger (produced): anyone reading these files after the merge. releasing.md:35 says pull request CI runs on ubuntu, windows, and macos. releasing.md:50 says a failed macos leg leaves no Packages-* artifact. agent.md:111-125 lists only workflow.yml's triggers and calls macOS one of its legs. readme.md:639 calls macOS a CI leg beside Windows. The Design region at tools/dev-cli/endpoints/ci-test-suite.cs:8-9 says 'the workflow' sets macos on the macOS leg. Impact: a maintainer cutting a release, or an agent reading agent.md, will believe a green pull request or a published package was tested on macOS. Fix: in releasing.md name only ubuntu and windows at both places, and say macOS runs daily in macos.yml and does not block publishing. In agent.md, readme.md and the ci-test-suite.cs Design region, say macos.yml sets JARIBU_FILTER_TAG=macos on its own schedule. Recurrence: none proposed; this is a one-time wording update.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: .github/workflows/macos.yml:4

Opportunity. macos.yml has only a schedule trigger. Trigger (produced): a macOS failure is fixed on a branch or on master, or someone wants a macOS result before a release. Impact: a branch cannot be tested on macOS at all, and master must wait up to a day, because re-running an old scheduled run uses its old commit. Before this change every pull request ran the macOS tests. The new workflow also cannot be checked right after the merge; the recorded smoke step has to wait for the next scheduled run. Fix: add workflow_dispatch: under on:, as benchmark.yml already does. Publishing stays independent, because this is a separate workflow and release promotion looks up workflow.yml runs. Recurrence: none proposed.

## Reviewer summary

Round 1 review of df7af3e. The change does what the task asks: workflow.yml now tests only on Ubuntu and Windows, so packages-prune no longer waits for macOS, and macos.yml runs the macOS-tagged tests daily with its own result. I found no bugs. Two suggestions are open. M1: the release guide, agent.md, readme.md and one Design region still describe macOS as a leg of the pull request and publishing workflow. M2: macos.yml has only a schedule trigger, so nobody can run the macOS tests on demand. The implementer's restated goal matches the task, so there is no misread to record. I ran no build, tests or audit; I relied on the recorded results, which cover the change. Neither workflow has run on GitHub with this change yet, and the record lists that as a smoke check. After this merges, a macOS-only regression can reach a published package and show up only in the next daily run; that follows from the task's decision. I added a short review note to work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2
