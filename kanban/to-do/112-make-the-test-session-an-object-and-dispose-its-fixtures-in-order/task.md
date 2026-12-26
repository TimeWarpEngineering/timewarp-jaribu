# Make the test session an object, and dispose its fixtures in order

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 098

## Checklist

- [ ] **RR-runner-06:** Session handle instead of four lifecycle counters.
- [ ] **RR-runner-03:** Constructed: dependent session fixtures are disposed at the same time.
- [ ] **RR-testing-platform-07:** Adapter code that has no effect can be deleted.

## What to do

- Follow **Session object** in `synthesis.md`, not the handle proposed in the boundary file. A session owns its fixture
  instances and its count of active runs. `SessionFixture.GetAsync` finds the current one through an `AsyncLocal`.
- The adapter must keep the session and enter it for each request. This replaces its stack of session numbers.
- Delete the clear method, `ClearEpoch`, one `EndTestSessionAsync` overload, and both 512-attempt loops in the tests.
- Wait for each fixture's dispose before starting the next. When the token fires, start the rest without waiting.
- **Done when** a test creates and disposes its own session, and a fixture that yields during dispose finishes before the
  next one starts.

## Findings

### RR-runner-06

- **Where:** `session-fixture.cs:66-69`, `:244-266`; `session-fixture.end.cs:59-110`;
  `test-runner.registration.cs:39-54`
- **Fix:** return an `IAsyncDisposable` session handle from `BeginTestSession`, and let a run lease be
  the same handle. A handle ends once, so an unbalanced end cannot be written. If every run takes a
  lease, including one inside a host session, a single counter is enough: dispose happens at zero
  either way. The handle captures `Generation`, which cannot change while a handle is open except
  through `Clear`, so `ClearEpoch` is no longer needed. Both public end methods, the `out long`,
  `DecideRunEnd`, and the "no active host session" error go away.

### RR-runner-03

- **Where:** `session-fixture.end.cs:152-162`, `:182`
- **Fix:** await each dispose in turn while the token has not fired. When it fires, start the
  remaining ones without waiting and observe them. That keeps the rule task 041 added: a cancelled
  end still enters every `DisposeAsync`.

### RR-testing-platform-07

- **Fix:** delete them, and build the predicate once above the branch.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T20 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
