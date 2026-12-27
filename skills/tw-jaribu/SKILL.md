---
name: tw-jaribu
description: Write tests using the Jaribu framework for .NET 11 file-based apps (runfiles)
---

# Jaribu Testing Skill

Jaribu is an attribute-based testing framework for .NET 11 runfiles. Tests are standalone executables.

## Architecture

Jaribu uses a sink-based architecture where all test output flows through `ITestResultSink`:

```
TestRunner.RunTestsAsync(sink)
    ├── TerminalSink → Console output (dotnet run single-file)
    ├── MtpSink → IMessageBus → VS/Rider/dotnet test
    └── NullSink → Silent (testing/benchmarking)
```

### Core Types

| Type | Purpose |
|------|---------|
| `TestNodeState` | Enum: Discovered, InProgress, Passed, Failed, Skipped, Timeout, Error, Cancelled |
| `TestNodeInfo` | Record: Uid, DisplayName, State, Duration?, Exception?, Message?, Parameters? |
| `TestRunStats` | Record: ClassName, StartTime, Duration, PassedCount, FailedCount, SkippedCount |
| `ITestResultSink` | Interface for receiving test lifecycle events |

## Test File Template (Multi-Mode Compatible)

```csharp
#!/usr/bin/dotnet --

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace Your.Namespace.Here
{

[TestTag("CategoryName")]
public class YourTestClassName
{
    [ModuleInitializer]
    internal static void Register() => RegisterTests<YourTestClassName>();

    public static async Task Should_describe_expected_behavior()
    {
        // Arrange
        // Act
        // Assert
        await Task.CompletedTask;
    }
}

} // namespace Your.Namespace.Here
```

## Runfile code coverage

`RunAllTests` collects Cobertura when the call sets `TestRunOptions.RunfileCoverageOptions` or the process has `JARIBU_COVERAGE=1`. The runner relaunches under `dotnet-coverage collect -f cobertura -o <results-dir>/coverage.cobertura.xml -- dotnet <runner> …` and returns the child exit code. The default directory is `artifacts/coverage`. `JARIBU_COVERAGE_RESULTS` and `RunfileCoverageOptions.ResultsDirectory` override it. The settings file includes the consuming repository's project assemblies. Sources match that repo's directory or the deterministic `/_/` prefix, and dependency assemblies stay out. The default module filter also excludes assembly file names that contain `Tests`, `Jaribu`, or `MSBuild`. A directory named `tests` does not match. `JARIBU_COVERAGE_MODULE_FILTER` or `ModuleFilter` replaces that assembly list and does not remove the project include or the source rule. A report with no classes fails the run. A manifest found from the working directory keeps that directory; the manifest directory is used only when the runner file's manifest is outside the working directory. A missing `dotnet-coverage` fails the run and names `dotnet tool install -g dotnet-coverage`. A local manifest is `dotnet-tools.json` or `.config/dotnet-tools.json`.

why: task 108 review round 1 M2

## Tautology

A test is tautological when it still passes after the production member it claims to test throws. Write the claim on the test:

```csharp
[Proves(typeof(Subject), nameof(Subject.Add))]
public static async Task Add_Should_ReturnTheSum()
{
  Subject.Add(2, 3).ShouldBe(5);
  await Task.CompletedTask;
}
```

Normal runs ignore `[Proves]`. Prove mode (`--prove`, `JARIBU_PROVE=1`) is a CI or pre-PR gate. It needs `JaribuInstrument=true` on the production project. That project references the package so the targets are imported. On SDK 11.0.101, `ExcludeAssets="analyzers"` alone still lets the analyzer flag public static `Task` methods as tests. Remove the Jaribu analyzer before compilation in the production project:

```xml
<ItemGroup>
  <PackageReference Include="TimeWarp.Jaribu" PrivateAssets="all" ExcludeAssets="analyzers" Condition="'$(JaribuInstrument)' == 'true'" />
</ItemGroup>
<Target Name="ExcludeJaribuTestAnalyzer" BeforeTargets="CoreCompile" Condition="'$(JaribuInstrument)' == 'true'">
  <ItemGroup>
    <Analyzer Remove="@(Analyzer)" Condition="'%(Analyzer.Filename)' == 'timewarp-jaribu-analyzers'" />
  </ItemGroup>
</Target>
```
why: task 116 keeps the test analyzer out of instrumented production projects

`JaribuProbeAssembly` is the alternative when the reference is already satisfied another way. A test with no claim uses the most specific production method the test called directly: the direct call with the smallest set of callees, after `Dispose`/`DisposeAsync` and after a reset (`Reset`, `Clear…`, or a member called both before and after the other direct calls). A trailing getter is not that call when any other method was entered. The runner's wait for the test task, and the methods that wait calls, are not that call. `[KnownTautology("reason")]` is the escape hatch for a smoke, compile-only, or child-process test. Do not use it to hide a test that should assert a production result. The model is `documentation/tautology.md`.

## Test Methods

- Must be `public static async Task`
- `Task<T>`, `ValueTask`, `ValueTask<T>`, `async void`, and open generic `Task` are near-misses: a warning by default, a failed run when `new TestRunOptions { StrictSignatures = true }` or MTP `--strict-signatures` is set. `dotnet test` prints the warning. Overloaded near-miss names each become an Error in strict mode. A method predicate or case predicate that selects nothing omits those Error nodes. A method-name filter still reports them
why: task 044 review round 2
why: task 113 review round 1 M1 removed the obsolete skipped-node fallback
- Ordinary `void` helpers are ignored
- A class with no discoverable tests fails unless `TestRunOptions.AllowEmpty` or MTP `--allow-empty` is set. The same flag opts out of the failure when `RunAllTests` has no registered classes, unless a tag filter is resolved. A method, method-predicate, or case filter skips that empty-class node
why: task 044 review round 1; task 075 review round 1
- The reported class name drops one trailing `Tests` when the name is longer than that suffix
- Follow the naming convention below

why: task 044

## Test Naming Convention

Use a hierarchical **SUT_Action_Given_Should_Result** pattern:

| Element | Location | Example |
|---------|----------|---------|
| **SUT** (System Under Test) | Namespace | `ShellBuilder_` |
| **Action** (method being tested) | Class (prefix) | `CaptureAsync_Given_` |
| **Given** (precondition/scenario) | Method (prefix) | `EchoCommand_` |
| **Result** (expected outcome) | Method (suffix) | `Should_CaptureStdout` |

**Full qualified test name:** `ShellBuilder_.CaptureAsync_Given_.EchoCommand_Should_CaptureStdout`

### Example Structure

```csharp
namespace ShellBuilder_
{
  [TestTag("Core")]
  public class CaptureAsync_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<CaptureAsync_Given_>();

    public static async Task EchoCommand_Should_CaptureStdout()
    {
      CommandOutput output = await Shell.Builder("echo").WithArguments("Hello").CaptureAsync();
      output.Stdout.Trim().ShouldBe("Hello");
    }

    public static async Task MultipleArgs_Should_PassAllArgs()
    {
      CommandOutput output = await Shell.Builder("echo").WithArguments("a", "b").CaptureAsync();
      output.Stdout.Trim().ShouldBe("a b");
    }
  }

  public class WithArguments_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<WithArguments_Given_>();

    public static async Task EmptyArray_Should_ExecuteWithNoArgs()
    {
      // ...
    }
  }
}
```

### Why This Convention?

- **Grouping:** Test explorers group by namespace/class, so related tests cluster together
- **Readability:** Full name reads as a sentence: "ShellBuilder CaptureAsync Given EchoCommand Should CaptureStdout"
- **DRY:** SUT and Action aren't repeated in every method name
- **Discoverable:** Easy to find all tests for a specific class or method

## Setup and CleanUp

Called automatically before/after EACH test:

```csharp
public static async Task Setup()
{
    // Called before EACH test
    await Task.CompletedTask;
}

public static async Task CleanUp()
{
    // Called after EACH test (even if test fails)
    await Task.CompletedTask;
}
```

## SetupOnce and CleanUpOnce

Class-scoped fixture hooks — once around all tests in a class (not per test):

```csharp
private static ApiTestServerApplication? Host;

public static async Task SetupOnce()
{
    // Lazy: runs before the first test that actually executes
    Host = new ApiTestServerApplication();
    await Task.CompletedTask;
}

public static async Task CleanUpOnce()
{
    // Runs after the class only if SetupOnce ran
    if (Host is IAsyncDisposable d)
        await d.DisposeAsync();
    Host = null;
}
```

**Rules:**

- `Setup`, `CleanUp`, `SetupOnce`, and `CleanUpOnce` must be `public static Task` parameterless. The runner resolves each name once per class. A near-miss fails the class as Error and names the declaring type. why: task 044
- Lazy: all-`[Skip]` or all method-tag-filtered classes never pay the fixture cost
- `CleanUpOnce` only if `SetupOnce` was invoked; guaranteed via try/finally even when tests fail
- `SetupOnce` failure → remaining tests Failed with hook exception; bodies do not run. Fixture creation from that hook is Error, and a timeout is Timeout
- `CleanUpOnce` failure → synthetic failed node `{ClassFullName}.CleanUpOnce`; test results kept. When the caller token has fired, that throw is traced and the run still returns 1
- `RunSingleTestAsync` bypasses class hooks (per-test `Setup`/`CleanUp` only)
- Dispose shared fixtures explicitly in `CleanUpOnce` (no auto field scan)
- A timed-out task is observed and its later fault is traced. It may still touch the fixture after dispose; prefer cooperative cancellation when the body must stop. why: task 045

Use `Setup`/`CleanUp` for per-test state. Use `SetupOnce`/`CleanUpOnce` for shared hosts and other expensive fixtures that need deterministic teardown. Static/`Lazy` remains fine when no dispose is needed.

## Session fixtures (cross-class)

Share one expensive fixture across multiple test classes (e.g. one Aspire host for a suite).

```csharp
public sealed class AppHostFixture : IAsyncDisposable
{
    public static async Task<AppHostFixture> CreateAsync() => new();
    public async ValueTask DisposeAsync() { /* tear down */ }
}

[ModuleInitializer]
internal static void Register()
{
    RegisterTests<SuiteA>();
    RegisterTests<SuiteB>();
    RegisterSessionFixture<AppHostFixture>();
}

public static async Task SetupOnce()
{
    Host = await SessionFixture.GetAsync<AppHostFixture>();
}

public static async Task CleanUpOnce()
{
    // Do NOT dispose session fixtures — session owns dispose.
    Host = null;
}
```

**Rules:**

- Register with `RegisterSessionFixture<T>()` — `T` needs `public static Task<T> CreateAsync()` + `IAsyncDisposable`
- Resolve with `SessionFixture.GetAsync<T>()` (lazy; unregistered → teaching error)
- A create failure stays for the session. A create timeout does not: the next class retries under its own hook budget
- Register fixture types once per process. Each session owns its instances. Every run keeps its session alive until cleanup finishes.
- Use `await using TestSession session = TestRunner.BeginTestSession();` to share across runs. Independent standalone runs have separate sessions. For cancellable cleanup use `await TestRunner.EndTestSessionAsync(session, cancellationToken);`.
- The last release awaits disposal in reverse creation order. Cancellation starts the remaining disposals without waiting.
<!-- why: task 112 replaced the process-wide session counters and reset API. -->
- Double-register fails fast; never create if no class calls GetAsync
- Prefer class SetupOnce when the fixture is per-class only

why: task 046

## Data-Driven Tests

```csharp
[Input("value1")]
[Input("value2")]
[Input("value3")]
public static async Task Should_handle_input(string input)
{
    // Runs once per [Input] attribute
    await Task.CompletedTask;
}
```

## Attributes

| Attribute | Purpose |
|-----------|---------|
| `[TestTag("Name")]` | Tag for filtering (class or method) |
| `[Skip("reason")]` | Skip test with reason |
| `[Timeout(ms)]` | Positive budget. Method: that test. Class or `TestRunner.DefaultHookTimeout`: Setup, CleanUp, once-hooks, and session fixture creation. `DefaultHookTimeout` under 1ms is rejected |
| `[Input("value")]` | Data-driven test input |
| `[Proves(typeof(T), nameof(T.M))]` | Production member this test claims to prove. Ignored unless prove mode is on |
| `[KnownTautology("reason")]` | Legitimate smoke or compile-only test. Still listed in the tautology report |
| `[ModuleInitializer]` | Register class for multi-mode |
| `[ClearRunfileCache]` | Clear cache (standalone only, removed) |

## Shouldly Assertions

```csharp
result.ShouldBe(expected);
result.ShouldNotBe(unexpected);
result.ShouldBeNull();
result.ShouldNotBeNull();
flag.ShouldBeTrue();
flag.ShouldBeFalse();
count.ShouldBeGreaterThan(0);
text.ShouldContain("substring");
text.ShouldStartWith("prefix");
text.ShouldBeEmpty();
list.ShouldContain(item);
Should.Throw<Exception>(() => ThrowingMethod());
```

## File Naming

Format: `{sut}.{action}.cs` (kebab-case)

This aligns with the naming convention - one file per Action keeps files small and token-efficient.

**Examples:**
```
shell-builder.capture-async.cs    # ShellBuilder_.CaptureAsync_Given_.*
shell-builder.to-command-string.cs # ShellBuilder_.ToCommandString_Given_.*
shell-builder.pipe.cs             # ShellBuilder_.Pipe_Given_.*
shell-builder.run-async.cs        # ShellBuilder_.RunAsync_Given_.*
```

**Why one file per Action?**
- **Token efficiency:** Small, focused files reduce context when AI reads them
- **Organization:** Easy to find tests for specific functionality
- **Maintainability:** Changes to one action don't require reading unrelated tests

## Running Tests

```bash
# Make executable and run (Runfile Mode)
chmod +x my-test.cs
./my-test.cs

# Or with dotnet
dotnet run my-test.cs
```

While working, run only the test files you added or edited (or the files that cover the code you changed), one `dotnet run --file <file>` each; the full suite is the CI gate.
why: Steven 2026-11-18, timewarp-ganda task 666 ("You can run one file at a time")

```bash
# Filter by tag (standalone / env)
JARIBU_FILTER_TAG=ci,smoke JARIBU_EXCLUDE_TAG=slow ./my-test.cs
```

To accept Jaribu command-line options in a standalone program, register the test classes and then pass the arguments to the runner.

```csharp
return await TestRunner.RunAllTests(TestRunOptions.FromArgs(args));
```

`FromArgs` throws `ArgumentException` for unknown options. Remove any program-specific options and their values first.
If `--filter-class` or `--filter-method` selects no tests across all classes, `RunAllTests` exits 1 even with `--allow-empty`. Skipped tests count as matches.
why: task 110 review round 1 M2

A standalone run whose tag filter executes no test exits 1 even with `TestRunOptions.AllowEmpty`. MTP reports Skipped and does not apply that rule.
why: task 075 review round 1

```bash
# M.T.P. Mode (IDE integration, dotnet test)
dotnet test

# List discovered tests
dotnet run -- --list-tests

# Jaribu M.T.P. filters
dotnet run -- --filter-tag Integration
dotnet run -- --filter-tag ci --filter-tag smoke
dotnet run -- --exclude-tag slow
dotnet run -- --filter-class SpaSuite
dotnet run -- --filter-method Login
```

Tags are free-form. The repository decides its vocabulary.

| Option | Match | Semantics |
|--------|-------|-----------|
| `--filter-tag` | Any listed tag; repeat the option. `JARIBU_FILTER_TAG` is a comma list and CLI wins when set. A blank variable is ignored and each entry is trimmed | A class or method whose tags exist and none match is one **Skipped** node per method. Discovery lists it and the run reports Skipped. A rejected attribute on that method is an **Error** node, and the run fails. A standalone run whose tag filter executes no test exits 1 even with `TestRunOptions.AllowEmpty`. MTP reports Skipped and does not apply that rule. |
| `--exclude-tag` | Any listed tag, after include. `JARIBU_EXCLUDE_TAG` is a comma list | A carrier is one **Skipped** node. The message names the tag (`excluded by tag "slow"`) |
| `--filter-class` | Class FullName substring | Non-match → **omitted** |
| `--filter-method` | Method name substring | Non-match → **omitted** |
| `--strict-signatures` | Flag | Near-miss signatures fail the run. The default warns |
| `--allow-empty` | Flag | A class with no discoverable tests succeeds |

<!-- why: task 109 runner API migration, 2026-12-27 -->
Pass `TestRunOptions` to discovery and execution. Method-name and predicate filters omit nonmatches. Each entry in `IncludeTags` or `ExcludeTags` is one literal tag. Any include matches, then exclusions apply. A tag miss or an exclude at class or method level emits one Skipped node per method. A null filter inside a run does not read the environment. A rejected attribute on that method is an Error node, and the run fails.
why: task 043; task 053, a class tag miss does not hide a rejected attribute; task 073, multi-tag include and exclude

## Sink-Based API

```csharp
// Simple usage - returns exit code (backward compatible)
int exitCode = await TestRunner.RunTests<MyTests>();

// Sink-based - get stats with console output
using TerminalSink sink = new();
TestRunStats stats = await TestRunner.RunTestsAsync<MyTests>(sink);

// Silent execution - for programmatic use
TestRunStats stats = await TestRunner.RunTestsAsync<MyTests>(NullSink.Instance);

// Non-generic - for reflection-based execution
TestRunStats stats = await TestRunner.RunTestsAsync(typeof(MyTests), sink);
```

## Directory.Build.props Dependencies

```xml
<ItemGroup>
  <PackageReference Include="TimeWarp.Jaribu" />
  <PackageReference Include="Shouldly" />
</ItemGroup>

<ItemGroup>
  <Using Include="Shouldly" />
  <Using Include="System.Console" Static="true" />
  <Using Include="TimeWarp.Jaribu" />
  <Using Include="TimeWarp.Jaribu.TestRunner" Static="true" />
</ItemGroup>
```

## Temporary Test Files

- Do NOT write to `/tmp` directory
- Use local `tests/` directory in the project
- Prefix temporary files with `temp-` (e.g., `temp-test-which.cs`)

## Testing Philosophy

Tests exist to **expose bugs**. A failing test is doing its job.

**NEVER:**
- Skip a failing test to make CI green - that hides bugs
- Work around test failures - fix the actual bug
- Delete tests because they fail - they're telling you something is broken

**When a test fails:**
1. Keep the test - it documents expected behavior
2. Create a kanban task - track the bug it exposed
3. Fix the bug - in the source code, not the test

**Valid reasons to skip:**
- Test requires unavailable infrastructure
- Feature intentionally not yet implemented (mark with issue #)
- Flaky due to timing - but prefer fixing the flakiness

## Best Practices

**DO:**
- Use descriptive `Should_` names
- Put `[Proves(typeof(Subject), nameof(Subject.Method))]` on a test that claims a production member
- Follow Arrange-Act-Assert pattern
- One behavior per test
- Use Setup/CleanUp for per-test state
- Use SetupOnce/CleanUpOnce for shared fixtures that need dispose (hosts, ports)
- Use RegisterSessionFixture + SessionFixture.GetAsync when one fixture spans classes
- Use static initializers / `Lazy` only when no dispose is needed
- Dispose **class** fixtures explicitly in CleanUpOnce; never dispose session fixtures there

**DON'T:**
- Use xUnit/NUnit/MSTest
- Make tests depend on each other
- Put expensive operations in Setup (runs per test)
- Rely on process exit to free fixed ports / shared hosts
- Expect SetupOnce/CleanUpOnce when calling RunSingleTestAsync directly
- Dispose session fixtures in CleanUpOnce (session owns dispose)
