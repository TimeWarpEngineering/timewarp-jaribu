# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: f71845a9c73f5dcb3c39c3d57a0846100003322a..cec10d5dcb1e696a40a5de361734052a21e98df7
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
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: .github/workflows/benchmark.yml:31

Opportunity (documentation drift caused by this change). Trigger (produced): reading the benchmark workflow or its readme after this change. The comment at benchmark.yml:31 still says "Same 11.0.x preview channel as workflow.yml, until 11 GA", directly above the step that no longer uses preview. benchmarks/readme.md:61 says the nightly installs the `11.0.x` preview channel, :63-68 tells a local run to pin `11.0.100-rc.3.26522.148` to match the nightly band, and :108 says it installs `11.0.x` at preview quality. Impact: someone following the readme pins an RC SDK and compares benchmark numbers against a nightly on a released SDK, which the same readme says not to do. Fix: reword the comment to say the step installs the newest released 11.0.x SDK, keeping the global.json pin sentence. In the readme, drop the preview wording at :61 and :108, and replace the RC example at :63-68 with a released SDK such as 11.0.101. Recurrence: keep the exact SDK version out of the prose where possible and refer to what `dotnet --version` prints.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: kanban/in-progress/096-use-the-released-net-11-sdk-in-ci/work.md:21

Opportunity. The recorded Results do not cover the whole change. Trigger (produced): the diff also bumps Version from 1.0.0-beta.27 to 1.0.0-beta.28 in source/Directory.Build.props:15 and changes the skill name in BannedSymbols.txt:2, and `## Results` mentions neither. Impact: the record reads as if only workflow lines changed, on a card that says to change only what it names. Both edits are acceptable and should stay: v1.0.0-beta.27 is already tagged, and `tw-amuru` is the current skill name. Fix: add one line to `## Results` naming both edits and why each was made. Recurrence: none needed beyond listing every changed file in Results.

## Reviewer summary

Round 1 review of task 096 at cec10d5. The workflow change is correct: all three `dotnet-quality: 'preview'` lines are gone, and every setup-dotnet step still selects `11.0.x`. Microsoft's release index lists 11.0.101 as the latest 11.0 SDK, so the selector has a released SDK to install. The implementer's restatement matches the task; there is no misread.

Two findings are open. M1 (suggestion): a comment in benchmark.yml and three passages in benchmarks/readme.md still say CI uses the preview channel or an RC SDK, which this change makes false. M2 (nit): `## Results` does not mention the version bump to 1.0.0-beta.28 or the BannedSymbols.txt text change, though both are in the diff. Both edits are fine in themselves: v1.0.0-beta.27 is already tagged, so the bump is due, and the BannedSymbols text now names the current skill `tw-amuru`.

I did not run build, test or audit; I relied on the recorded results. No pull request or CI run exists for this branch yet, so the card's done condition (a CI log showing a released 11.0 SDK) is still unproven and must be checked once the PR opens. I added a short round 1 note to work.md and changed no product files.

## Reviewer detail

fix pass needed for open findings M1, M2
