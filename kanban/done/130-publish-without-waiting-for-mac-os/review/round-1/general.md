# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 20a9930f42c4f59ce06d9de9ffad46cc684dbef2..df7af3e09a7d13254b4cf1c185375f1e262ce09e
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: documentation/developer/guides/releasing.md:35

Opportunity (documentation drift). The change moves macOS out of workflow.yml, but the text that describes CI still says it is there. Trigger (produced): anyone reading these files after the merge. releasing.md:35 says pull request CI runs on ubuntu, windows, and macos. releasing.md:50 says a failed macos leg leaves no Packages-* artifact. agent.md:111-125 lists only workflow.yml's triggers and calls macOS one of its legs. readme.md:639 calls macOS a CI leg beside Windows. The Design region at tools/dev-cli/endpoints/ci-test-suite.cs:8-9 says 'the workflow' sets macos on the macOS leg. Impact: a maintainer cutting a release, or an agent reading agent.md, will believe a green pull request or a published package was tested on macOS. Fix: in releasing.md name only ubuntu and windows at both places, and say macOS runs daily in macos.yml and does not block publishing. In agent.md, readme.md and the ci-test-suite.cs Design region, say macos.yml sets JARIBU_FILTER_TAG=macos on its own schedule. Recurrence: none proposed; this is a one-time wording update.

### M2 — Severity: suggestion — Status: open

- Location: .github/workflows/macos.yml:4

Opportunity. macos.yml has only a schedule trigger. Trigger (produced): a macOS failure is fixed on a branch or on master, or someone wants a macOS result before a release. Impact: a branch cannot be tested on macOS at all, and master must wait up to a day, because re-running an old scheduled run uses its old commit. Before this change every pull request ran the macOS tests. The new workflow also cannot be checked right after the merge; the recorded smoke step has to wait for the next scheduled run. Fix: add workflow_dispatch: under on:, as benchmark.yml already does. Publishing stays independent, because this is a separate workflow and release promotion looks up workflow.yml runs. Recurrence: none proposed.

## Reviewer notes

I reviewed both workflow files, the dev workflow command, the test suite runner, the CI documentation, the task and the recorded results. Publishing: packages-prune still needs the whole test matrix, which is now Ubuntu and Windows, so both still block publishing and macOS does not. The Windows tag filter and the Ubuntu pack step still resolve correctly after the expression was shortened. The macOS workflow: its steps match the old macOS leg except for the full-history checkout, which only the pull request classifier needs. I read the shared DevCli source in the timewarp-nuru master checkout, not the pinned beta.31 package. There, a schedule event selects the normal build and test pipeline, never the release path, and the classifier does a full build for any event that is not a pull request. Tests tagged macos exist, so the filtered run has tests to execute. Release promotion is described as using workflow.yml runs, so a macOS run in its own workflow does not affect it. GitHub reports no branch protection on master and no rulesets, so removing the macOS check leaves no required check pending. Goal: the restatement matches the task, and a daily schedule is one of the two options the task allows. The recorded results cover the change. Conclusion: no bugs; two suggestions, stale CI wording (M1) and no manual trigger for the macOS run (M2).
