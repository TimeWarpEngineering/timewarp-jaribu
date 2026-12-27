# Tautology

## Static analyzer

The package analyzer reports four warnings at build time.

| Id | Rule |
|----|------|
| JARIBU1001 | The test body is empty. |
| JARIBU1002 | No assertion is reachable. |
| JARIBU1003 | The test compares a value with itself (`value.ShouldBe(value)`). |
| JARIBU1004 | The test asserts a literal it just assigned, with no production call between. |

`[KnownTautology]` suppresses them, including the qualified `[TimeWarp.Jaribu.KnownTautology]` form. A `throw` counts as an assertion. A call counts as an assertion only when it binds to an assertion API: a method on a type in the `Shouldly` namespace, or on a type whose name ends in `Assert` (`Assert`, `CollectionAssert`, `StringAssert`, `ClassicAssert`). The method name does not decide it. A production method named `ShouldRefuse` or `Equal` is a production call, so `Resolver.ShouldRefuse(path, path, claim)` is not a self-comparison. `Contains`, `Empty`, `Single`, `True`, and `Null` on any other type do not count as an assertion. Hooks named `Setup`, `CleanUp`, `SetupOnce`, and `CleanUpOnce` are skipped, and so are open generic methods. Discovery matches the runner: public static non-generic `Task`, in any namespace. An unknown call is not "no assertion", so a helper the analyzer does not recognize stays quiet. Assigning over a local, or reading a member into it, drops the literal that local used to hold. A literal assigned inside `if`, `foreach`, or a lambda is not "just assigned": only a top-level declaration or a top-level assignment is remembered.
