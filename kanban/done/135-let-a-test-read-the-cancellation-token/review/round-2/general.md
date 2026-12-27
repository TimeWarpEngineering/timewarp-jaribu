# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: d42810e2912b56de966bd34a982d25ce07b7ef50..fbd7c74020ea9edb5e5b20ff95606f3fe1d5d4a8
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: source/timewarp-jaribu/test-runner.cancellation.cs:54

Violation, constructed. A timed body's timeout cancels creation of a shared session fixture, because TestSession.GetAsync falls back to the ambient token that TimedBodyScope replaces. Trigger (constructed): a method with [Timeout] calls SessionFixture.GetAsync<T>() in its body and creation takes longer than the method budget. Round 1 found no timed body in the org that does this. Impact: the creation is abandoned and a later test starts a new one, which can overlap it. Fix: keep the run token in its own async-local, use it as the GetAsync fallback, and make it the ambient token while a fixture factory runs. Recurrence: a session-fixture test where a timed body times out during creation and a second test receives the same instance. Rationale for wontfix: constructed trigger, recorded once; does not block. Unchanged in round 2.

### M2 — Severity: suggestion — Status: fixed

- Location: skills/tw-jaribu/SKILL.md:193

Opportunity. The new public property was not mentioned in the skill or the readme, so authors could not follow the cooperative cancellation advice. Fixed in b488db0: SKILL.md:193 and the Timeout bullet at readme.md:548 now name TestRunner.AmbientCancellationToken, say it signals on the method's [Timeout] or on run cancellation, and say a CancellationToken parameter is not injected. The wording matches the code.

## Reviewer notes

Reviewed the delta since round 1 (d42810e..fbd7c74): the readme Timeout bullet, the skill's fixture cleanup bullet, and the updated work.md record. No source or test file changed in this delta.

Correctness of the new text: checked against test-runner.cancellation.cs. The property is public and static. A timed body gets a linked token that is cancelled on timeout or run cancellation, and an untimed body sees the run token. The statement that no CancellationToken parameter is injected matches the Design region and the renamed fixture. M2 is fixed.

M1 is unchanged and stays wontfix as a constructed trigger.

Plan alignment: the restatement matches the task, and the added line for M2 is within scope. No misread.

Recorded gates: the implementer recorded a passing build, 27 passing session-fixture tests and a passing audit for the fix. The record also says those tests do not cover the M1 case. A trial merge with origin/master had no conflicts. No new findings.
