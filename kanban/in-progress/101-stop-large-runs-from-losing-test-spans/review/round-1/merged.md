# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: cdb011e26facc4ce1cb2bffe840df8a41b01717d..28c206987875a4b28bd31326f84b6195794c627e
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
- Location: documentation/telemetry.md:39

Opportunity (documentation drift). The Environment table lists the variables the test process honors, but not OTEL_BSP_MAX_QUEUE_SIZE, which jaribu-telemetry.export.cs:145 now reads explicitly. Nothing in the document says that Jaribu replaces the SDK's 2,048-span default with 32,768. Trigger (produced): a suite with more spans waiting than the queue holds, or a reader who assumes the SDK default. Impact: spans beyond the limit are dropped, and the one setting that fixes it is not documented. Fix: add a row such as `OTEL_BSP_MAX_QUEUE_SIZE` | no | Spans held while waiting to export. Jaribu defaults to 32768; the SDK default is 2048. Spans beyond the limit are dropped. Also state the default and the override in the Design region of jaribu-telemetry.export.cs, whose new line gives only the reason. Recurrence: none proposed; one table row does not justify a check.

## Reviewer summary

Round 1 review of task 101 at 28c2069. The code change is correct and meets the card's done-when. Jaribu's OTLP span queue now defaults to 32,768 instead of the SDK's 2,048, and an explicit OTEL_BSP_MAX_QUEUE_SIZE still wins. The new regression test sends 4,096 fast cases to TelemetryListener, delays the first response by one second, and expects every test span to arrive.

I ran one targeted check, because the record did not show that the new test fails without the fix. I ran the existing burst probe with `dotnet run` against a temporary local listener that delayed its first response by one second. With OTEL_BSP_MAX_QUEUE_SIZE=2048, 1,024 of 4,096 test spans arrived. With the new default, all 4,096 arrived. I did not run the build, the test suite or the audit. The recorded Results cover those: build passed, 8 telemetry tests passed, audit had zero failures.

The goal restatement matches the task, so there is no misread. The part of the finding about spans for tag-filtered tests is left to task 121, which carries it in its own checklist, and work.md records that choice.

One suggestion is open (M1): documentation/telemetry.md does not mention the new queue default or the variable that overrides it. I added a review note to Results in work.md and left it unstaged. The disposition is pending the fix pass.

Remaining risk: a run that has more than 32,768 spans waiting can still drop some, and the only remedy is the variable M1 asks to document.

## Reviewer detail

fix pass needed for open findings M1
