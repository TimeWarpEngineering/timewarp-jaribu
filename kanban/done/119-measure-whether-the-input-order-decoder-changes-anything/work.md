## Session

- Implementation under ganda task work 119, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T07:00:57Z
- Review oracle: round 1, effort 2, roster general, claude-opus-5-6, reviewed 57a028328763a64d5fd819de002902c56858ae7c, 2026-12-27.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session cf741acf-4f2c-4524-8719-c198d4f13553, max-turns 120, artifacts verdict.json — 2026-12-27T07:03:21Z

## Goal (implementer restatement)

- Measure whether the `[Input]` order decoder changes anything.
- RR-runner-12: `[Input]` order decoder may be redundant (hypothesis).
- For every method with two or more `[Input]` rows, in this repository and in timewarp-ganda, compare the order from reflection with the decoded order.
- If they never differ, delete `input-row-order.cs` and `input-attribute-blob.cs`, and keep a test of the source order.
- If they do differ, keep the decoder and share one metadata reader per module.
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Done

## Notes

At Jaribu 17a386137, each multi-row method opened a PE reader and matched decoded arguments to reflected attributes. The runner also warmed a separate weak cache before expanding the rows. The source-order test already checks b before a and Blue before Red, including their UID ordinals.

On .NET 11.0.1 (SDK 11.0.101), a temporary probe compiled the two original decoder files with a partial class that called TryOrderByMetadata directly. For each declared method with at least two reflected InputAttribute instances, it required successful decoding and reference equality at each position against GetCustomAttributes<InputAttribute>(). This bypassed the silent fallback in Ordered. A separate scan of tracked C# declarations compiled the same groups of rows and confirmed the inventory.

| Compiled input | Methods | Rows | Decode failures | Changed orders |
| --- | ---: | ---: | ---: | ---: |
| Jaribu MTP runner | 21 | 44 | 0 | 0 |
| Jaribu MTP validation | 1 | 2 | 0 | 0 |
| Jaribu durations-probe.cs compiled separately | 1 | 2 | 0 | 0 |
| Ganda timewarp-ganda-tests | 15 | 97 | 0 | 0 |
| Ganda ganda-repo-tests | 3 | 14 | 0 | 0 |
| Ganda timewarp-ganda-audit-tests | 2 | 6 | 0 | 0 |

Ganda assemblies came from d0b201e73. All 11 tracked files with input rows matched Ganda master 0ad84ca38. The comparison covers declared methods, excluding benchmark code generators that write source strings.

## Results

Reflection and metadata decoding agreed on all 165 rows across 43 methods in Jaribu and Ganda. Removed the decoder and its separate cache. Discovery and execution now reuse reflected inputs from the runner's method metadata cache, preserving attribute rejection handling. Reflection does not guarantee source order, so the existing InputOrder_Should_FollowSourceOrder regression test guards against runtime changes.

### How to validate

- Smoke with `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.{case-display,input-identity,parameterized}.cs`. Expect Letters[0] to carry b and Paint[0] to carry Blue, selected ordinals to run only their row, and parameterized invocations to keep their arguments.
- `./bin/dev build` passed after restoring the compiler services import needed by AsyncStateMachineAttribute.
- `test-runner.case-display.cs` passed 4/4.
- `test-runner.input-identity.cs` passed 4/4.
- `test-runner.parameterized.cs` passed 1/1.
- `ganda repo audit --fix` passed with 50 checks passed, zero failures and one advisory about three unmatched paths (written-paths).

### Review disposition

- Round 1, effort 2, roster general. Outcome: accepted-exceptions, 0 open.
- Counts: bug 0, suggestion 0, nit 1 (wontfix).
- M1 (nit, wontfix): two row counts in the Notes table do not match the Ganda source at d0b201e73. The source has 94 rows in timewarp-ganda-tests (table: 97) and 9 in timewarp-ganda-audit-tests (table: 6). The method counts, the 117 Ganda rows, and the 165-row total match the source, so the conclusion stands. The correction is recorded here instead of in a fix pass.
- The reviewer did not re-run the reflection probe, the build, or the tests.
- Review files: `review/review-framework.md`, `review/round-1/`.
