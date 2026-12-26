# RR-runner-02 by gpt-6.3-astra (reviewer-codex)

RR-runner-02 Revise

The defect is confirmed. `test-runner.hooks.cs:387-391` returns cancellation, and `test-runner.method-run.cs:69-73` discards the selected cases. With no other failures, `test-runner.class-run.cs:376-391` produces successful stats despite the interrupted setup.

The existing cancellation test at `test-runner.cancellation.cs:176-193` demonstrates the trigger and verifies exit code, body suppression and cleanup, but misses node reporting and stats. `RunAllTests` independently returns 1 on cancellation (`test-runner.summary.cs:147-149`).

**Corrected claim.** Report the interrupted method’s selected cases as `Cancelled` through `ReportCasesFailedDueToHookAsync`. Existing failure counting already makes `Success` false (`test-run-stats.cs:19-30`). Retain the independent token checks for cancellation before selection or between methods. A new stats field is unnecessary for this defect. The shared invocation helper proposed in synthesis cannot alone repair the early return. Extend the regression test with a collecting sink and assertions for cancelled nodes and unsuccessful stats.

The round-one correction remains applicable because the cited evidence still proposes adding a required `Cancelled` field.

ORACLE_RESULT: Done

Status: complete
