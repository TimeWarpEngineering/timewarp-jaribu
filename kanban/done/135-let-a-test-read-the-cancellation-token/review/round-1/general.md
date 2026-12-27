# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: c4e9c5a3477d0b833968ac0bf4a78f725b25b1c1..d42810e2912b56de966bd34a982d25ce07b7ef50
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: source/timewarp-jaribu/test-runner.cancellation.cs:54

Violation, constructed. A timed body's timeout now cancels creation of a shared session fixture. TimedBodyScope replaces the ambient token, and TestSession.GetAsync (test-session.fixtures.cs:16-18) falls back to that ambient token. The Design region still says the ambient token lets GetAsync observe the active run. Trigger (constructed): a method with [Timeout] calls SessionFixture.GetAsync<T>() in its body and creation takes longer than the method budget. A search of the org's master worktrees found no timed body that calls GetAsync; the callers use SetupOnce or untimed bodies. Impact: the creation is abandoned and its late result disposed, so each later timed test starts a new creation, which can overlap the abandoned one. From reading the old code, creation used the run token, so it carried on and a later test could reuse the instance. A factory that reads AmbientCancellationToken also gets the body's token, not the run's. Targeted command: `dotnet run` on a scratch runfile under /tmp, run to check this one suspected bug. It used a 600 ms CreateAsync and two bodies with [Timeout(400)] in one session. Both bodies timed out and it printed creates=2. The old code was not run. Fix: keep the run token in its own async-local, use it as the GetAsync fallback, and make it the ambient token while a fixture factory runs. Recurrence: a session-fixture test where a timed body times out during creation and a second test receives the same instance. Rationale for wontfix: constructed trigger, recorded once; does not block.

### M2 — Severity: suggestion — Status: open

- Location: skills/tw-jaribu/SKILL.md:193

Opportunity. The new public property is not mentioned in the skill or the readme. Trigger (produced): an author or agent follows the skill's advice to 'prefer cooperative cancellation when the body must stop'. The skill never names TestRunner.AmbientCancellationToken, and readme.md:548 describes the method timeout without it. Impact: RR-runner-tests-10 was raised because this advice could not be followed. It now can be, but the reader is not told how, and the natural guess of a CancellationToken parameter is reported as Error. Fix: extend the sentence at SKILL.md:193 to say a body passes TestRunner.AmbientCancellationToken to its awaits, and that the token signals on the method's [Timeout] or on run cancellation. Add the same sentence to the Timeout bullet at readme.md:548. Recurrence: none proposed; this is a one-time documentation gap.

## Reviewer notes

Reviewed the full diff against master, the cancellation, invocation, single-test and session-fixture sources, the edge tests, the skill and readme text, the task spec, and the recorded results.

Correctness: the linked token is cancelled only after the wait has decided the outcome, so a cooperative body cannot turn Timeout into Failed. Caller cancellation still wins over timeout. CancelAsync marks the token cancelled before the scope is released and runs callbacks off the runner's path, and a callback fault is observed. When the body completes normally the source is disposed without cancelling. The outer token is restored, and CleanUp runs under the run token.

Side effect: SessionFixture.GetAsync reads the same ambient value, so it now follows the body's timeout. This is M1, confirmed with one scratch repro and recorded as a constructed trigger.

Tests: HangingTest_Should_Timeout now passes the token to its delay and still expects Timeout. TimedBody_Should_ObserveRunCancellation covers caller cancellation and restoring the outer token. No assertion was weakened. The claim that CleanUp sees the run token has no direct test, but it follows from the scope being disposed before the hook runs.

Plan alignment: the restatement matches the task. The property, the Design record and the fixture rename are all present. The property is missing from the consumer documentation, which is M2.

Recorded gates: the build, three test files and the audit are recorded as passing and cover the token change itself. The session-fixture test files are not in that record, so CI has to cover them.
