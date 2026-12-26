# RR-tautology-05 by gpt-6.3-astra (reviewer-codex)

RR-tautology-05 Revise

Violation. Cancellation during prove mode can be reported as Passed or, under strict mode with an unproven claim, Failed.

`test-run-stats.cs:25-30` counts Cancelled as failing. `tautology-executor.cs:177-196` therefore treats a cancelled break as a kill and a cancelled restore as unproven. The reported node remains the baseline pass **or the most recent successful restore**.

Cancellation between claims exits the loop without recording cancellation (`:166-168`). The report says “Proved N claim(s)” only when `unproven` is empty. Unresolved explicit claims also populate that list before execution (`:162`), even when every completed claim was proved.

`test-runner.method-run.cs:130-134` publishes the incorrect result before checking cancellation.

Return cancelled attempt nodes immediately and synthesize a Cancelled node when cancellation stops the loop. Add regression tests covering cancellation during break, restore, and between claims, including a prior successful restore and unresolved claims.

ORACLE_RESULT: Done

Status: complete
