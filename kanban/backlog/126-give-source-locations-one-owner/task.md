# Give source locations one owner

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 124

This waits for the result of the task above. If prove mode finds weak tests worth fixing, ask Steven again before deleting it.

## Decisions

- Run prove mode once on this repository. Delete it if it finds no weak test worth fixing.

## Checklist

- [ ] **RR-testing-platform-08:** Give source locations one owner that keeps each PDB open (cost is a hypothesis).

## What to do

- Let the adapter's sink own one reader that keeps each PDB open, and dispose it with the request. This removes the static
  caches.
- If prove mode stays, core also needs a reader. Share it only through public API, never with `InternalsVisibleTo`.
- The time saved has not been measured.

## Findings

### RR-testing-platform-08

- **Where:** `method-source-location.cs:29-45`, `:59-77`, `:99-102`;
  `jaribu-test-framework.cs:175-181`; `mtp-tree-filter.cs:36-37`
- **Fix:** make it an instance owned by `MtpSink`, holding one reader per module and disposed with the
  request. The static caches, `Clear`, and the module id in the key go away. That is simpler even if
  the time saved is small.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T37 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
