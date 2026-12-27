# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: c4e9c5a3477d0b833968ac0bf4a78f725b25b1c1..d42810e2912b56de966bd34a982d25ce07b7ef50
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
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-jaribu/test-runner.cancellation.cs:54

Violation, constructed. A timed body's timeout now cancels creation of a shared session fixture. TimedBodyScope replaces the ambient token, and TestSession.GetAsync (test-session.fixtures.cs:16-18) falls back to that ambient token. The Design region still says the ambient token lets GetAsync observe the active run. Trigger (constructed): a method with [Timeout] calls SessionFixture.GetAsync<T>() in its body and creation takes longer than the method budget. A search of the org's master worktrees found no timed body that calls GetAsync; the callers use SetupOnce or untimed bodies. Impact: the creation is abandoned and its late result disposed, so each later timed test starts a new creation, which can overlap the abandoned one. From reading the old code, creation used the run token, so it carried on and a later test could reuse the instance. A factory that reads AmbientCancellationToken also gets the body's token, not the run's. Targeted command: `dotnet run` on a scratch runfile under /tmp, run to check this one suspected bug. It used a 600 ms CreateAsync and two bodies with [Timeout(400)] in one session. Both bodies timed out and it printed creates=2. The old code was not run. Fix: keep the run token in its own async-local, use it as the GetAsync fallback, and make it the ambient token while a fixture factory runs. Recurrence: a session-fixture test where a timed body times out during creation and a second test receives the same instance. Rationale for wontfix: constructed trigger, recorded once; does not block.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: skills/tw-jaribu/SKILL.md:193

Opportunity. The new public property is not mentioned in the skill or the readme. Trigger (produced): an author or agent follows the skill's advice to 'prefer cooperative cancellation when the body must stop'. The skill never names TestRunner.AmbientCancellationToken, and readme.md:548 describes the method timeout without it. Impact: RR-runner-tests-10 was raised because this advice could not be followed. It now can be, but the reader is not told how, and the natural guess of a CancellationToken parameter is reported as Error. Fix: extend the sentence at SKILL.md:193 to say a body passes TestRunner.AmbientCancellationToken to its awaits, and that the token signals on the method's [Timeout] or on run cancellation. Add the same sentence to the Timeout bullet at readme.md:548. Recurrence: none proposed; this is a one-time documentation gap.

## Reviewer summary

Round 1 review of task 135 at d42810e. The change does what the card asks. `TestRunner.AmbientCancellationToken` is public, and a timed body gets a token that signals on method timeout or run cancellation. The Design region records the decision and the misleading fixture is renamed. The implementer's goal restatement matches the task, so there is no misread to record.

There are two findings:
- M2 (suggestion, open): neither the skill nor the readme names the new property. The "prefer cooperative cancellation" advice that prompted this card still does not say how to follow it. This needs a small documentation fix.
- M1 (nit, wontfix): a timed body that calls `SessionFixture.GetAsync` now cancels the shared fixture's creation when the body times out. My scratch repro confirmed it: two timed bodies started two creations and both timed out. I found no timed test body in the org that calls `GetAsync`, so the constructed-trigger rule records it without blocking. It can still catch anyone who adds `[Timeout]` to such a test, and the fix is small if you want it in the same pass.

I did not run the build, the test suite or the audit. I relied on the recorded results: build passed, 9, 15 and 15 tests passed in three files, and the audit passed. That record does not include the session-fixture test files, although this change alters the token `GetAsync` uses, so CI has to cover them. My one targeted command was `dotnet run` on a scratch file under /tmp for M1, which also compiled the library into its ignored build folders.

## Reviewer detail

fix pass needed for open findings M2
