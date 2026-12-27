## Session

- Implementation: 01a2b70a-f2af-7033-b99d-83fae479cd3f (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T10:29:55Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 71793dcb-98df-46cb-b0d5-767193d05c96, max-turns 80, artifacts verdict.json — 2026-12-27T10:31:08Z

## Goal (implementer restatement)

- Record why telemetry export and the coverage relaunch stay in the core package.
- RR-run-artifacts-08: Evidence gap: every consumer receives the exporter and the process library.
- The telemetry exporter and Amuru stay in the core package. Write the reason in the project file.
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Done

## Notes

The core project still references OpenTelemetry, its OTLP exporter and both Amuru packages. `jaribu-telemetry.export.cs` checks `OTEL_EXPORTER_OTLP_ENDPOINT`. `runfile-coverage-options.cs` accepts `JARIBU_COVERAGE=1`, and `runfile-coverage.cs` uses Amuru to launch the external coverage tool.

## Results

Documented why TimeWarp.Jaribu keeps the OTLP exporter and Amuru in core. Single-file tests can opt into trace export or a coverage relaunch without adding package references. All consumers restore those dependencies even when both features are off.

### How to validate

- Smoke: Compare the core project with its parent revision and read the comment above the package references.
- Expect: The comment explains the single-file workflow and restore cost. Package references and build targets are unchanged.
- `./bin/dev build` passed.
- No test files or production code changed. Python ElementTree canonicalization confirmed identical project XML after excluding comments and indentation.
- `ganda repo audit --fix` passed with 49 checks, 0 failures and 2 notices covering the live task 133 walk and three unmatched paths.

### Review disposition

- Rounds: 1. Effort 1, roster `general`. Reviewed commit `9d870c061879504e573fdba52eaae790a7d4a32f`.
- Findings: 0 bug, 0 suggestion, 0 nit. Nothing open, fixed or wontfix.
- Disposition: `clean`.
- The goal restatement matches the task, so there is no misread to record.
- Review files: `review/review-framework.md` and `review/round-1/`.
