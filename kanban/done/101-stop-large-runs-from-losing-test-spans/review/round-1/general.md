# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: cdb011e26facc4ce1cb2bffe840df8a41b01717d..28c206987875a4b28bd31326f84b6195794c627e
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: documentation/telemetry.md:39

Opportunity (documentation drift). The Environment table lists the variables the test process honors, but not OTEL_BSP_MAX_QUEUE_SIZE, which jaribu-telemetry.export.cs:145 now reads explicitly. Nothing in the document says that Jaribu replaces the SDK's 2,048-span default with 32,768. Trigger (produced): a suite with more spans waiting than the queue holds, or a reader who assumes the SDK default. Impact: spans beyond the limit are dropped, and the one setting that fixes it is not documented. Fix: add a row such as `OTEL_BSP_MAX_QUEUE_SIZE` | no | Spans held while waiting to export. Jaribu defaults to 32768; the SDK default is 2048. Spans beyond the limit are dropped. Also state the default and the override in the Design region of jaribu-telemetry.export.cs, whose new line gives only the reason. Recurrence: none proposed; one table row does not justify a check.

## Reviewer notes

Reviewed the full diff against the task, the goal restatement, task 121, the runner's enter/exit and flush scopes, the telemetry tests and fixtures, and documentation/telemetry.md. The options delegate sets the batch queue size only when OTEL_BSP_MAX_QUEUE_SIZE is blank, so an explicit setting is preserved. The provider is still built only when an endpoint is set, so runs that do not export are unaffected. The listener now stores the body before it responds, so a delayed response cannot lose counted data, and the delay applies only to the new test. The probe holds one outer run, so the 4,096 nested class runs do not flush between cases. Targeted command: `dotnet run` on core/fixtures/telemetry-export-probe.cs with JARIBU_PROBE_BURST=1 against a temporary local listener with a one second first response, to check whether the regression test can detect the old limit. Result: 1,024 of 4,096 test spans at a queue of 2,048, and 4,096 of 4,096 at the new default. Leaving the tag-filter span change to task 121 matches this card's What to do. No correctness defects found. One documentation suggestion is open (M1).
