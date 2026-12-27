#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj
#:include test-runner.session-fixture.lifecycle.cs
#:include test-runner.session-fixture.failure.cs
#:include test-runner.session-fixture.fixtures.cs
#:include test-runner.session-fixture.concurrency.cs

#region Purpose
// Tests session-scoped fixtures: RegisterSessionFixture + SessionFixture.GetAsync,
// lazy create, nesting (outerCountingSessionFixture session share), dispose at session end, fail-fast
// registration validation, and teaching errors for unregistered types.
#endregion

#region Design
// Naming convention: SUT_Action_Given_Should_Result
// - Namespace = SUT (TestRunner_)
// - Class = Action + Given (SessionFixture_Given_)
// - Method = Given condition + Should + Result
//
// Register fixture types once. Each meta-test owns its instances.
// Failure cases and fixture types live in sibling files so each file stays
// within the line cap. Single-file runs include those siblings.
// Multi-class share uses BeginTestSession + two RunTestsAsync without mutating
// global RegisteredTestClasses.

#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  sealed class SessionFixtureCollectingSink : ITestResultSink
  {
    public List<TestNodeInfo> Results { get; } = [];

    public Task OnTestDiscoveredAsync(TestNodeInfo node) => Task.CompletedTask;
    public Task OnTestStartedAsync(TestNodeInfo node) => Task.CompletedTask;

    public Task OnTestCompletedAsync(TestNodeInfo node)
    {
      Results.Add(node);
      return Task.CompletedTask;
    }

    public Task OnRunStartedAsync(string className, string? filterTag = null) => Task.CompletedTask;
    public Task OnRunCompletedAsync(TestRunStats stats, IReadOnlyList<TestNodeInfo> results) => Task.CompletedTask;
  }

  sealed class SessionDisposeThrowingSink : ITestResultSink
  {
    public Task OnTestDiscoveredAsync(TestNodeInfo node) => Task.CompletedTask;
    public Task OnTestStartedAsync(TestNodeInfo node) => Task.CompletedTask;

    public Task OnTestCompletedAsync(TestNodeInfo node)
    {
      throw new InvalidOperationException("sink boom");
    }

    public Task OnRunStartedAsync(string className, string? filterTag = null) => Task.CompletedTask;
    public Task OnRunCompletedAsync(TestRunStats stats, IReadOnlyList<TestNodeInfo> results) => Task.CompletedTask;
  }

  [TestTag("Jaribu")]
  public partial class SessionFixture_Given_
  {
    [ModuleInitializer]
    internal static void Register()
    {
      RegisterTests<SessionFixture_Given_>();
      RegisterSessionFixture<BlockedCreateSessionFixture>();
      RegisterSessionFixture<CountingSessionFixture>();
      RegisterSessionFixture<FailingCreateSessionFixture>();
      RegisterSessionFixture<FailingDisposeSessionFixture>();
      RegisterSessionFixture<FirstOrderFixture>();
      RegisterSessionFixture<HostStressFixture>();
      RegisterSessionFixture<LoneStressFixture>();
      RegisterSessionFixture<OtherSessionFixture>();
      RegisterSessionFixture<OverlapSessionFixture>();
      RegisterSessionFixture<SecondOrderFixture>();
      RegisterSessionFixture<ThirdOrderFixture>();
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RegisterSessionFixture))]
    public static async Task DoubleRegister_Should_Throw()
    {
      InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(
        TestRunner.RegisterSessionFixture<CountingSessionFixture>);
      invalidOperationException.Message.ShouldContain("already registered");

      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RegisterSessionFixture))]
    public static async Task MissingCreateAsync_Should_FailRegistration()
    {
      InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(
        TestRunner.RegisterSessionFixture<MissingCreateAsyncFixture>);
      invalidOperationException.Message.ShouldContain("CreateAsync");

      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RegisterSessionFixture))]
    public static async Task BadCreateAsyncSignature_Should_FailRegistration()
    {
      InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(
        TestRunner.RegisterSessionFixture<BadCreateAsyncSignatureFixture>);
      invalidOperationException.Message.ShouldContain("CreateAsync");

      await Task.CompletedTask;
    }

    [Proves(typeof(SessionFixture), nameof(SessionFixture.GetAsync))]
    public static async Task UnregisteredGetAsync_Should_ThrowTeachingError()
    {
      await using TestSession testSession = TestRunner.BeginTestSession();
      try
      {
        InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>(
          async () => await SessionFixture.GetAsync<UnregisteredFixture>());
        invalidOperationException.Message.ShouldContain("is not registered");
        invalidOperationException.Message.ShouldContain("RegisterSessionFixture");
      }
      finally
      {
        await TestRunner.EndTestSessionAsync(testSession);
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.BeginTestSession))]
    public static async Task NestedSession_Should_RestoreTheOuterFixture()
    {
      CountingSessionFixture.Reset();
      await using TestSession outerTestSession = TestRunner.BeginTestSession();
      CountingSessionFixture outerCountingSessionFixture = await SessionFixture.GetAsync<CountingSessionFixture>();
      await using (TestSession innerTestSession = TestRunner.BeginTestSession())
      {
        CountingSessionFixture innerCountingSessionFixture = await SessionFixture.GetAsync<CountingSessionFixture>();
        innerCountingSessionFixture.ShouldNotBeSameAs(outerCountingSessionFixture);
      }

      CountingSessionFixture.DisposeCount.ShouldBe(1);
      (await SessionFixture.GetAsync<CountingSessionFixture>()).ShouldBeSameAs(outerCountingSessionFixture);
      await outerTestSession.DisposeAsync();
      CountingSessionFixture.DisposeCount.ShouldBe(2);
    }
  }

  public sealed class UnregisteredFixture : IAsyncDisposable
  {
    public static Task<UnregisteredFixture> CreateAsync() => Task.FromResult(new UnregisteredFixture());
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
  }
}
