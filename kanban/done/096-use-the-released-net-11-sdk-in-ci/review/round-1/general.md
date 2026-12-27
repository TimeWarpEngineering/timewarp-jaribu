# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: f71845a9c73f5dcb3c39c3d57a0846100003322a..cec10d5dcb1e696a40a5de361734052a21e98df7
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: .github/workflows/benchmark.yml:31

Opportunity (documentation drift caused by this change). Trigger (produced): reading the benchmark workflow or its readme after this change. The comment at benchmark.yml:31 still says "Same 11.0.x preview channel as workflow.yml, until 11 GA", directly above the step that no longer uses preview. benchmarks/readme.md:61 says the nightly installs the `11.0.x` preview channel, :63-68 tells a local run to pin `11.0.100-rc.3.26522.148` to match the nightly band, and :108 says it installs `11.0.x` at preview quality. Impact: someone following the readme pins an RC SDK and compares benchmark numbers against a nightly on a released SDK, which the same readme says not to do. Fix: reword the comment to say the step installs the newest released 11.0.x SDK, keeping the global.json pin sentence. In the readme, drop the preview wording at :61 and :108, and replace the RC example at :63-68 with a released SDK such as 11.0.101. Recurrence: keep the exact SDK version out of the prose where possible and refer to what `dotnet --version` prints.

### M2 — Severity: nit — Status: open

- Location: kanban/in-progress/096-use-the-released-net-11-sdk-in-ci/work.md:21

Opportunity. The recorded Results do not cover the whole change. Trigger (produced): the diff also bumps Version from 1.0.0-beta.27 to 1.0.0-beta.28 in source/Directory.Build.props:15 and changes the skill name in BannedSymbols.txt:2, and `## Results` mentions neither. Impact: the record reads as if only workflow lines changed, on a card that says to change only what it names. Both edits are acceptable and should stay: v1.0.0-beta.27 is already tagged, and `tw-amuru` is the current skill name. Fix: add one line to `## Results` naming both edits and why each was made. Recurrence: none needed beyond listing every changed file in Results.

## Reviewer notes

Reviewed the full diff against master, both workflow files, the task spec, the implementer's restatement and the recorded results. The three deletions match the card exactly and no `dotnet-quality` setting remains in the workflows. The benchmark pin step reads the installed version from setup-dotnet and accepts any 11.0.* version, so it works with a released SDK. The release index lists 11.0.101 as the latest 11.0 SDK, and the implementer recorded a passing local build on that version. The version bump follows the already tagged beta.27, and the BannedSymbols text change is harmless. No correctness bug found. Two items are open: stale preview and RC text left behind by the change (M1), and two edits missing from Results (M2). The hosted CI log that proves the done condition does not exist yet because no PR is open; work.md states this as pending.
