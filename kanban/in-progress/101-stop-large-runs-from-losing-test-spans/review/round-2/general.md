# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 28c206987875a4b28bd31326f84b6195794c627e..7befc916fb099e55e68b891aeb8c43f7b0e8f21a
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: documentation/telemetry.md:37

Opportunity (documentation drift). The Environment table did not list OTEL_BSP_MAX_QUEUE_SIZE or say that Jaribu replaces the SDK's 2,048-span default with 32,768. Trigger (produced): a suite with more spans waiting than the queue holds. Impact: spans are dropped and the setting that fixes it is undocumented. Fix: add the table row and state the default and override in the exporter's Design region. Fixed in 53e596c: the row gives both defaults and says new spans are dropped when the queue is full, and jaribu-telemetry.export.cs:12-13 states the default and the override. Both match the code. Recurrence: none proposed; one table row does not justify a check.

## Reviewer notes

Reviewed the delta since round 1 (28c2069..7befc91): the new row in documentation/telemetry.md, two Design lines in jaribu-telemetry.export.cs, and the kitchen record. Compared the wording with the exporter code: SpanQueueCapacity is 32768, and it applies only when OTEL_BSP_MAX_QUEUE_SIZE is blank, so the documented default and override are accurate. No executable code changed in the fix pass. The recorded results cover the fix pass with a build, the 8 telemetry tests and the audit. M1 is fixed. No new findings.
