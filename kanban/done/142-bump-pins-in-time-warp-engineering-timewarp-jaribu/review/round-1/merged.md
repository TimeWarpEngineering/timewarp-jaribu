# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: c24857db4511edcdb4cd6c1a70f210afee4dee5c..b20c3f7cafb835e1322ced5e1eec11288a402c4d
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
| nit | 0 | 0 | 0 |

## Issues

No findings.

## Reviewer summary

Round 1 review of task 142 at b20c3f7: no findings, disposition clean.

The change does what the task asks. TimeWarp.Amuru and TimeWarp.Amuru.Tools move from 3.0.0-beta.20 to 3.0.0-beta.22, and the package version moves from 1.0.0-beta.30 to 1.0.0-beta.31. The implementer's restatement matches the task, so there is no misread to record.

`ganda repo audit --fix` also moved Nuru and DevCli to 4.0.0-beta.33, extended BannedSymbols.txt, and made small .editorconfig and suppression-baseline edits. Those are baseline policy. The DevCli bump removed the JSON metadata that release promotion used, so release-promotion.cs now uses the typed workflow run query. I compared that with the DevCli source and decompiled Amuru.Tools beta.22, and found the run filters, failure check and candidate ordering unchanged.

I ran no build, test or audit. The recorded results cover the self-install, the build and the audit. The full test suite is left to CI.

Remaining risk: no test covers release promotion and it was not run live, so the beta.31 release will be its first real use.

Two older issues, not raised as findings because this change did not cause them:
- The comment above the Nuru pin in Directory.Packages.props says Nuru needs Amuru beta.10 or newer. Nuru beta.33 declares beta.20.
- The catch in release-promotion.cs that gives a friendly message when gh is missing no longer runs in that case. Amuru reports a missing program as a failed result, so the release still stops, with a plainer error.

I added the review disposition and session line to work.md and left it unstaged.
