# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d27e31162483438c2e8ae431456ad590473bcf65..9f45e71eb50502d8a9a9d6ab4d428e5994fdf252
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: tools/dev-cli/endpoints/workflow-command.cs:28

Opportunity. The Design region lists what pack and release require of artifacts/packages (one nupkg per id, no internals grants) but does not mention the new required-entry check or the consumer build that ends the pack step. Trigger (produced): a maintainer reads this region to learn what the pack step verifies. Impact: the description is incomplete; behavior is not affected. Fix: add one sentence for the layout check and one that points to package-consumer.cs. Recurrence: none proposed; this is judgment text. Wontfix, decided by the reviewer: the existing text is not wrong, the required lists are readable in VerifyPackages, and the Design region of package-consumer.cs already records the consumer reasoning, so a fix pass is not worth it.

## Reviewer notes

Reviewed the diff from the merge base to 9f45e71, the code it reaches (release-gate.cs, the packable projects, timewarp.jaribu.targets, the analyzer's IsTest rule, workflow.yml, the DevCli NupkgLayoutCheck source) and the kitchen record.

Layout check: FindMissing compares entry names ordinally. Both required lists match the entries in the two built 1.0.0-beta.28 packages, including the PascalCase targets names. RequireFreshPackagePaths returns paths in package id order, so the Zip pairs each package with its own list. An unknown package id throws. The check runs in both the pack and release paths.

Consumer: the exact source mapping and the fresh package cache keep a published Jaribu version out of the build. The production project turns JARIBU1002 into an error, so the required diagnostic can only come from the test project. The instrumentation marker is checked by running the built output. The sandbox is deleted in a finally block and does not match the *.nupkg upload path.

Documentation and skill: both show the same snippet the consumer builds. One targeted command was run to check a suspected wrong claim, that ExcludeAssets="analyzers" alone is not enough: `dotnet build p/p.csproj` on a throwaway project in a temp folder against artifacts/packages. On SDK 11.0.101 it still reported JARIBU1002 on Worker.Work, so the claim and the spec correction hold.

Task fit: the restatement matches the task, with no misread. Task 124 has not removed the instrumenter, so covering an instrumented project is right. Keeping ClassLibrary_Should_StayALibrary in the test matrix is explained by its Windows-specific behavior. The recorded results cover the change except for a full local `workflow --pack` run, which the Ubuntu CI leg performs. Conclusion: correct, with one nit recorded as wontfix.
