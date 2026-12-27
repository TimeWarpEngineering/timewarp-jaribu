# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: bd4748eb746e5330087afe72130004652465bf6e..037ede2196c3828d378ec1ee049148db6636e594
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
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: skills/tw-jaribu/SKILL.md:90

Opportunity (documentation drift). Two agent-facing documents still describe the fallback this change deletes. skills/tw-jaribu/SKILL.md:90 says "A host that drops output-device warnings reports the same text as a skipped node", with its provenance note on line 91 ("SDK 10.0.403 drops the warning line"). agent.md:63 has the same sentence. The matching readme.md sentence was removed, but these two were missed. Trigger (produced): any agent that loads the tw-jaribu skill or agent.md reads this today. Impact: it is told to expect a skipped node that JaribuTestFramework no longer publishes. Fix: delete that sentence from SKILL.md:90 and agent.md:63. Remove the SDK 10.0.403 clause from the note on SKILL.md:91, keep the task 044 provenance, and add a task 113 why-note for the edit. Change no code. Recurrence: none proposed, because this is a one-time cleanup.

## Reviewer summary

Round 1 reviewed commit 037ede2 against origin/master. All three card items are done correctly, and I found no code defects. One suggestion is open: `skills/tw-jaribu/SKILL.md` and `agent.md` still describe the skipped-node fallback that this change deletes.

What I checked:
- **SDK 10 fallback:** `HostDropsOutputDeviceWarnings`, `WarningDisplayName`, the Skipped-node branch and the harness filter are gone. The test now expects exactly one near-miss sentence and zero skipped nodes.
- **`EnableJaribuRunner`:** Both conditional blocks, the sandbox opt-in project and the readme section are gone. The targets file keeps one rule. No product code, project file or documentation in this worktree still mentions the property.
- **Code with no effect:** The capability marker and the slash escaping are gone. The case predicate was already built once, above the branch, by earlier work, and the implementer recorded that.

The implementer's goal restatement matches the task, so there is no misread to record. The branch is 11 commits behind master, and a trial merge reported no conflicts.

I did not run a build, tests or an audit. The implementer's record covers the change: the build passed, the three affected test files passed (9, 6 and 1 tests), and the audit had 0 failures and 2 warnings.

Outside this repo, `timewarp-software/master/public/packages/timewarp.jaribu/index.md` still mentions `EnableJaribuRunner`. It appears to be a published copy of the package documentation, so I did not raise it as a finding here.

## Reviewer detail

fix pass needed for open findings M1
