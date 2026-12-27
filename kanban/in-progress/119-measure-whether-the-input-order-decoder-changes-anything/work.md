## Session

- Implementation under ganda task work 119, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T07:00:57Z

## Goal (implementer restatement)

- Measure whether the `[Input]` order decoder changes anything.
- RR-runner-12: `[Input]` order decoder may be redundant (hypothesis).
- For every method with two or more `[Input]` rows, in this repository and in timewarp-ganda, compare the order from reflection with the decoded order.
- If they never differ, delete `input-row-order.cs` and `input-attribute-blob.cs`, and keep a test of the source order.
- If they do differ, keep the decoder and share one metadata reader per module.
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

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
