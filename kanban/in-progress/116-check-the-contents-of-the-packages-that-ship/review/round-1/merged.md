# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d27e31162483438c2e8ae431456ad590473bcf65..9f45e71eb50502d8a9a9d6ab4d428e5994fdf252
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: tools/dev-cli/endpoints/workflow-command.cs:28

Opportunity. The Design region lists what pack and release require of artifacts/packages (one nupkg per id, no internals grants) but does not mention the new required-entry check or the consumer build that ends the pack step. Trigger (produced): a maintainer reads this region to learn what the pack step verifies. Impact: the description is incomplete; behavior is not affected. Fix: add one sentence for the layout check and one that points to package-consumer.cs. Recurrence: none proposed; this is judgment text. Wontfix, decided by the reviewer: the existing text is not wrong, the required lists are readable in VerifyPackages, and the Design region of package-consumer.cs already records the consumer reasoning, so a fix pass is not worth it.

## Reviewer summary

The change does what task 116 asks, and no finding is open. VerifyPackages now checks the contents of both packages with NupkgLayoutCheck.FindMissing, both when CI packs and before a release pushes. After packing, a small consumer is built from artifacts/packages. It requires JARIBU1002 on the test method, fails if the production project reports it, and runs the output to confirm the production assembly was instrumented.

I compared both required-file lists with the two 1.0.0-beta.28 packages in artifacts/packages, and every required entry is there. The documentation and the skill go further than the card asked: besides ExcludeAssets="analyzers", they add a target that removes the Jaribu analyzer. I checked that claim with one targeted build of a throwaway project in a temp folder on SDK 11.0.101. ExcludeAssets alone still reported JARIBU1002 on Worker.Work, so the extra target is needed.

I raised one nit and marked it wontfix: the Design comment in workflow-command.cs does not mention the new checks. The implementer's restatement matches the task, so I recorded no misread. I added the review disposition to work.md and left it unstaged.

I did not run the build, tests or audit; those rest on the implementer's record. Remaining risk: work.md records no full local run of `workflow --pack`, only the consumer check called directly and an inspection of the packages. The Ubuntu CI leg of the pull request will be the first full run, so check it before merging.
