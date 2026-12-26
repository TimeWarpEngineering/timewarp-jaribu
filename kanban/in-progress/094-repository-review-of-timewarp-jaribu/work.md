# Work: repository review of timewarp-jaribu

Review state and next action: `repo-review/state.md`.

## Session

- 2026-12-23 inventory: claude-opus-5-6 / eee9ce30-2d82-462d-99d9-40d2484e83da
- 2026-12-23 boundary runner: claude-opus-5-6 / e1123f2b-ab12-4761-a3b1-87354c8e49ff
- 2026-12-23 boundary testing-platform: claude-opus-5-6 / ef42be68-f329-44e2-b47a-745d24e3f25c
- 2026-12-23 boundary tautology: claude-opus-5-6 / 35423124-499a-4310-b153-d18e2e7d6e74
- 2026-12-23 boundary run-artifacts: claude-opus-5-6 / f293f4c9-bc0d-43d9-a935-2c1f30960953
- 2026-12-23 boundary build-release: claude-opus-5-6 / accbb856-6e17-4078-9ace-7cce99c953a0
- 2026-12-23 boundary runner-tests: claude-opus-5-6 / fefaf7ef-bc4b-4edd-a282-b61d5f725f62
- 2026-12-23 boundary benchmarks: claude-opus-5-6 / 2fbff7ce-77da-44ca-8ae2-b67aa032b273
- 2026-12-23 synthesis: claude-opus-5-6 / ce2a951a-e724-4689-a024-0f44e6fcea0d
- 2026-12-23 challenge round 1: grok-4.7 / reviewer-grok — `repo-review/challenge/round-1/grok-4.7-reviewer-grok.md`
- 2026-12-23 challenge round 2 parked (independence unavailable): grok-4.7 / 01a2a304-16f2-7432-a4f5-d2f967fa019c — `repo-review/challenge/round-2/unavailable.md`
- 2026-12-26 disposition: claude-opus-5-6 / 6d460cd4-5fbd-40ab-aab9-8f4c896e12f2 — `repo-review/disposition.md`
- 2026-12-26 recommendations: claude-opus-5-6 / 7115fc6c-8287-4739-af59-0498cd23b47b — `repo-review/recommendations.md`, `repo-review/proposed-architecture.md`

## Owner questions

### Owner question

| Q1 | When a tag filter removes a test, should Jaribu leave it out of the results, as its other filters do, instead of reporting it as skipped? In one macOS CI pass, 259 of 267 results were such tests. | Yes | T31, T32 |

Answer: Yes. A test that a tag filter removes is left out of the results. (suggested answer, taken on Steven's request of 2026-12-26)

### Owner question

| Q2 | Should Jaribu keep prove mode, which breaks the method a test claims to check and expects the test to fail? No script or workflow turns it on. | Run it once on this repository. Delete it if it finds no weak test worth fixing | T33, T34, T35, T36, T37, T49 |

Answer: Run prove mode once on this repository. Delete it if it finds no weak test worth fixing. (suggested answer, taken on Steven's request of 2026-12-26)

### Owner question

| Q3 | If prove mode stays, must a test fail on a wrong returned value to count as proved? Today a test that only calls the method, and asserts nothing, also counts. | None. The cheap choice is to keep the check and rename its result | T36 |

Answer: Not decided, because it matters only if prove mode stays. (suggested answer, taken on Steven's request of 2026-12-26)

### Owner question

| Q4 | Does anyone still need `dev framework-compare`, which times Jaribu against Fixie, TUnit, and xunit, or should it be deleted? | Delete it: about 2,000 lines and five packages | T38, T39, T40, T49 |

Answer: `dev framework-compare` is deleted. (suggested answer, taken on Steven's request of 2026-12-26)

### Owner question

| Q5 | Should Jaribu write its file of test durations only when `JARIBU_DURATIONS_PATH` is set? Today every run writes one, and nothing deletes them. | Yes | T41, T49 |

Answer: Yes. The durations file is written only when `JARIBU_DURATIONS_PATH` is set. (suggested answer, taken on Steven's request of 2026-12-26)

### Owner question

| Q6 | Should packages be published without waiting for the macOS tests? GitHub supplied no macOS runner in 5 of 52 runs, and each time that blocked the run. | Yes. Report the macOS result separately | T42 |

Answer: Yes. Packages are published without waiting for macOS, and its result is reported separately. (suggested answer, taken on Steven's request of 2026-12-26)

### Owner question

| Q7 | Should the tests that start child processes run once in each `dev test` instead of twice? `dotnet test` on its own would then no longer run them. | Yes | T43 |

Answer: Yes. The tests that start child processes run once in each `dev test`. (suggested answer, taken on Steven's request of 2026-12-26)

### Owner question

| Q8 | Should the nightly benchmark job be deleted once pull requests build the benchmark projects? It failed in 30 of its 42 runs. | Yes | T44, T49 |

Answer: Yes. The nightly benchmark job is deleted once pull requests build the benchmark projects. (suggested answer, taken on Steven's request of 2026-12-26)

### Owner question

| Q9 | Should the core package drop its reference to Shouldly, which it never uses? | Yes. Every org repository found to use Shouldly references it directly | T45 |

Answer: Yes. The core package drops its reference to Shouldly. (suggested answer, taken on Steven's request of 2026-12-26)

### Owner question

| Q10 | Should the telemetry exporter and Amuru move out of the core package, so that not every consumer receives them? | None. No one was found to have complained about them | T46 |

Answer: No. The telemetry exporter and Amuru stay in the core package, and the reason is written down. (suggested answer, taken on Steven's request of 2026-12-26)

### Owner question

| Q11 | Should a test be able to read the run's cancellation token, so that it can stop early? | Yes | T47, T49 |

Answer: Yes. A test can read the cancellation token of the run. (suggested answer, taken on Steven's request of 2026-12-26)

### Owner question

| Q12 | Should tests declared on a base class run in the classes that inherit from it? Today they are ignored without a warning, and no org repository has any. | None | T48 |

Answer: No. Tests on a base class do not run in the classes that inherit from it, but Jaribu warns about them. (suggested answer, taken on Steven's request of 2026-12-26)

## Blocked

waiting on Steven: decisions recorded, ready to close
