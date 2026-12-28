# Warn when a test written as void never runs

## Description

Jaribu runs only `public static` methods that return `Task`. It warns about near misses such as `async void`, `ValueTask` and `Task<T>`, but an ordinary `public static void` method stays silent, also when its name says that it is a test. Such a test looks fine and never runs.

This happened in timewarp-ganda task 955: `LiveQueuedJson_Should_ReadTheJob` and `TwoJobs_Should_UseThePluralRefusal` were `void`, the run reported 6 tests, and the file declares 8. A search by name on 2026-12-28 found about 10 more: ganda 5, architecture 2, dev-tools-app 2, taratibu 1.

## Decisions

- Steven approved this task on 2026-12-28.
- An ordinary `void` method counts as a near-miss when its name has the test form `Something_Should_Something`. Other `void` methods are helpers and stay silent.
- It is reported the same way as the other near misses: a warning by default, an error with strict signatures.

## Checklist

- [ ] A `public static void X_Should_Y()` method on a test class is reported as a near-miss. The message names the method and says to return `Task`.
- [ ] The same method with parameters, and one declared on a base class, are reported once.
- [ ] A `void` method without that name form, and the lifecycle hooks, are still not reported.
- [ ] The warning can be seen in the output of a runfile and of `dotnet test`. If it is only stored on `TestRunStats.SignatureWarnings`, print it.
- [ ] Strict signatures turn it into an Error node, as for the other near misses.
- [ ] Update the Design region of `test-runner.diagnostics.cs` ("Ordinary void stays silent") and the user documentation.
- [ ] Jaribu's own fixtures that are `void` on purpose (`NonAsyncVoidMethod_Should_BeSkipped`, `NonQualifyingMethod_Should_BeSkipped` twice) still pass with the new expectation.

## Where

- `source/timewarp-jaribu/test-runner.diagnostics.cs`: `IsNearMissTest`, `DescribeNearMissReturn`
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.discovery.cs`, `core/test-runner.runner-guards.cs`, `output/test-runner.reporting-cleanup.cs`

## Constraints

- Change Jaribu only. The other repositories fix their own tests when they take the next version. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-28), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058
