## Goal (implementer restatement)

- Yes. A test that a tag filter removes is left out of the results.
- **RR-run-artifacts-02:** A large, fast run loses about half of its test spans.
- Raise the exporter's queue limit (`jaribu-telemetry.export.cs:123-127`), which is 2,048 spans today.
- task 121 can later remove most of the spans. The larger queue is still needed for suites with many fast tests.
- **Done when** a test sends more than 2,048 cases to `TelemetryListener` and all of them arrive.
- **Where:** `jaribu-telemetry.export.cs:123-127`; `test-runner.method-run.cs:154-159`
- **Fix:** stop sending a span for each test the filter removed, and put a skipped count on the class span.
  Raise the queue limit as well, for suites with many fast tests.
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Implementation under ganda task work 101 on 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T01:25:51Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 295d2ab5-1fde-495b-b243-332bf1faf955, max-turns 80, artifacts verdict.json — 2026-12-27T01:28:58Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T01:31:32Z

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

The exporter still used the SDK default. Tag misses still go through ReportSkippedAsync alongside explicit skips. Task 101's What to do assigns the filter change to 121, so this change preserves existing skip reporting.

## Results

Raise Jaribu's default OTLP queue from 2,048 to 32,768 spans to accommodate fast suites and their class and hook spans. Preserve explicit OTEL_BSP_MAX_QUEUE_SIZE settings. The regression runs 4,096 passing cases under one outer run and counts their exported span names across all batches while the listener delays the first response.

### Review

- Round 1, effort 1, roster `general`: 0 bugs, 1 suggestion open (M1, `documentation/telemetry.md` omits the new queue default and its override). Fix pass 2 addressed M1 in the Environment table and exporter Design region. The table also explains when new spans are dropped.
- The reviewer ran the burst probe against a listener with a 1 s first response. With `OTEL_BSP_MAX_QUEUE_SIZE=2048`, 1,024 of 4,096 test spans arrived. With the new default, all 4,096 arrived.
- Round 2, effort 1, roster `general`: M1 fixed, no new findings. Final counts: 0 open, 1 fixed (suggestion), 0 wontfix. Disposition: clean.
- Files: `review/review-framework.md`, `review/round-1/`, `review/round-2/`.

### How to validate

- Smoke with `./bin/dev build`. Passed on implementation and fix pass 2.
- Run `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.telemetry.cs`. All 8 passed on implementation and fix pass 2. Expect 4,096 test spans and successful flush even for the separate deliberately failing probe.
- `core/test-runner.telemetry.fixtures.cs` has no standalone guard. The telemetry test includes the listener directly.
- `core/fixtures/telemetry-export-probe.cs` has no standalone guard. The telemetry test launches it as a child process.
- `ganda repo audit --fix` passed 50 checks with zero failures and one advisory for three unmatched written paths on both implementation and fix pass 2.
