# Decisions

Steven asked on 2026-12-26, before the night: follow the finished reviews in tier order, file the tasks, take the suggestions and launch them. The answers below are the suggested ones. He did not go through them one by one.

## Answers to the owner questions

1. Yes. A test that a tag filter removes is left out of the results.
2. Run prove mode once on this repository. Delete it if it finds no weak test worth fixing.
3. Not decided, because it matters only if prove mode stays.
4. `dev framework-compare` is deleted.
5. Yes. The durations file is written only when `JARIBU_DURATIONS_PATH` is set.
6. Yes. Packages are published without waiting for macOS, and its result is reported separately.
7. Yes. The tests that start child processes run once in each `dev test`.
8. Yes. The nightly benchmark job is deleted once pull requests build the benchmark projects.
9. Yes. The core package drops its reference to Shouldly.
10. No. The telemetry exporter and Amuru stay in the core package, and the reason is written down.
11. Yes. A test can read the cancellation token of the run.
12. No. Tests on a base class do not run in the classes that inherit from it, but Jaribu warns about them.

## Recommendations

| Recommendation | Decision | Date |
|---|---|---|
| T1 | Filed as task 095 | 2026-12-26 |
| T2 | Filed as task 096 | 2026-12-26 |
| T3 | Filed as task 097 | 2026-12-26 |
| T4 | Filed as task 098 | 2026-12-26 |
| T5 | Filed as task 099 | 2026-12-26 |
| T6 | Filed as TimeWarpEngineering/timewarp-amuru#206 | 2026-12-26 |
| T7 | Filed as task 100 | 2026-12-26 |
| T8 | Filed as task 101 | 2026-12-26 |
| T9 | Filed as task 102 | 2026-12-26 |
| T10 | Filed as task 103 | 2026-12-26 |
| T11 | Filed as task 104 | 2026-12-26 |
| T12 | Filed as task 105 | 2026-12-26 |
| T13 | Filed as task 106 | 2026-12-26 |
| T14 | Filed as task 107 | 2026-12-26 |
| T15 | Filed as task 108 | 2026-12-26 |
| T16 | Filed as task 109 | 2026-12-26 |
| T17 | Filed as task 110 | 2026-12-26 |
| T18 | Filed as task 111 | 2026-12-26 |
| T19 | Filed as TimeWarpEngineering/timewarp-ganda#951 | 2026-12-26 |
| T20 | Filed as task 112 | 2026-12-26 |
| T21 | Filed as task 113 | 2026-12-26 |
| T22 | Filed as task 114 | 2026-12-26 |
| T23 | Filed as TimeWarpEngineering/timewarp-nuru#679 | 2026-12-26 |
| T24 | Filed as task 115 | 2026-12-26 |
| T25 | Filed as task 116 | 2026-12-26 |
| T26 | Filed as task 117 | 2026-12-26 |
| T27 | Filed as TimeWarpEngineering/timewarp-nuru#647 | 2026-12-26 |
| T28 | Filed as task 118 | 2026-12-26 |
| T29 | Filed as task 119 | 2026-12-26 |
| T30 | Filed as task 120 | 2026-12-26 |
| T31 | Filed as task 121 | 2026-12-26 |
| T32 | Filed as task 122 | 2026-12-26 |
| T33 | Filed as task 123 | 2026-12-26 |
| T34 | Filed as task 124 | 2026-12-26 |
| T35 | Turned down. Only needed if prove mode stays. The result of T33 shows that. | 2026-12-26 |
| T36 | Turned down. Only needed if prove mode stays. The result of T33 shows that. | 2026-12-26 |
| T37 | Filed as task 126 | 2026-12-26 |
| T38 | Filed as task 127 | 2026-12-26 |
| T39 | Turned down. The comparison with other frameworks is deleted instead. | 2026-12-26 |
| T40 | Filed as task 128 | 2026-12-26 |
| T41 | Filed as task 129 | 2026-12-26 |
| T42 | Filed as task 130 | 2026-12-26 |
| T43 | Filed as task 131 | 2026-12-26 |
| T44 | Filed as task 132 | 2026-12-26 |
| T45 | Filed as task 133 | 2026-12-26 |
| T46 | Filed as task 134 | 2026-12-26 |
| T47 | Filed as task 135 | 2026-12-26 |
| T48 | Filed as task 136 | 2026-12-26 |
| T49 | Filed as task 137 | 2026-12-26 |
| T50 | Filed as task 138 | 2026-12-26 |
