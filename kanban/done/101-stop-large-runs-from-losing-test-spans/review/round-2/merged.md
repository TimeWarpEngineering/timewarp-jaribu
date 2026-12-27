# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 28c206987875a4b28bd31326f84b6195794c627e..7befc916fb099e55e68b891aeb8c43f7b0e8f21a
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/telemetry.md:37

Opportunity (documentation drift). The Environment table did not list OTEL_BSP_MAX_QUEUE_SIZE or say that Jaribu replaces the SDK's 2,048-span default with 32,768. Trigger (produced): a suite with more spans waiting than the queue holds. Impact: spans are dropped and the setting that fixes it is undocumented. Fix: add the table row and state the default and override in the exporter's Design region. Fixed in 53e596c: the row gives both defaults and says new spans are dropped when the queue is full, and jaribu-telemetry.export.cs:12-13 states the default and the override. Both match the code. Recurrence: none proposed; one table row does not justify a check.

## Reviewer summary

Round 2 review of task 101 at 7befc91, covering the changes since round 1. M1 is fixed, there are no new findings, and the disposition is clean.

The fix pass (53e596c) changed only documentation and comments. The Environment table in documentation/telemetry.md now has an OTEL_BSP_MAX_QUEUE_SIZE row. It gives Jaribu's 32,768 default, the SDK's 2,048 default, and says new spans are dropped when the queue is full. The Design region of jaribu-telemetry.export.cs now states the default and how to override it. Both match the code, which sets the queue size only when the variable is blank.

I ran no build, tests, audit or targeted command. The implementer's record says that, on the fix pass, the build passed, all 8 telemetry tests passed, and the audit had zero failures with one advisory. The goal restatement still matches the task, so there is no misread to record. I added the round 2 disposition to Results in work.md and left it unstaged.

Remaining risk: a run with more than 32,768 spans waiting can still drop some. That limit and its override are now documented. The span change for tag-filtered tests stays with task 121.
