#region Purpose
// Session-fixture dispose order, unbalanced host end, captured-epoch end, and overlapping begin/end.
#endregion

#region Design
// Eight workers can nest a begin per iteration before a broken end returns.
// A broken EndTestSessionAsync leaves the instance live and the host depth nested.
// Dispose can throw after the instance is dropped; the next clear then succeeds.
// The instance is already dropped. The next clear finishes the reset.
#endregion

namespace TestRunner_;

public partial class SessionFixture_Given_
{
  [Proves(typeof(TestRunner), nameof(TestRunner.EndTestSessionAsync))]
  public static async Task CreatedOrder_Should_DisposeNewestFirst()
  {
    await ClearLiveSessionFixturesAsync();
    DisposeOrderLog.Reset();
    TestRunner.RegisterSessionFixture<FirstOrderFixture>();
    TestRunner.RegisterSessionFixture<SecondOrderFixture>();
    TestRunner.RegisterSessionFixture<ThirdOrderFixture>();
    TestRunner.BeginTestSession();
    try
    {
      _ = await SessionFixture.GetAsync<ThirdOrderFixture>();
      _ = await SessionFixture.GetAsync<FirstOrderFixture>();
      _ = await SessionFixture.GetAsync<SecondOrderFixture>();
      await TestRunner.EndTestSessionAsync();

      string[] events = DisposeOrderLog.Snapshot();
      events.ShouldBe(["dispose-second", "dispose-first", "dispose-third"]);
    }
    finally
    {
      await EndIfHostOpenAsync();
      TestRunner.ClearRegisteredSessionFixtures();
      DisposeOrderLog.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.EndTestSessionAsync))]
  public static async Task EndWithoutBegin_Should_Throw()
  {
    await ClearLiveSessionFixturesAsync();
    try
    {
      InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>(
        async () => await TestRunner.EndTestSessionAsync());
      invalidOperationException.Message.ShouldContain("no active host session");
    }
    finally
    {
      TestRunner.ClearRegisteredSessionFixtures();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.EndTestSessionAsync))]
  public static async Task SecondEnd_Should_Throw()
  {
    await ClearLiveSessionFixturesAsync();
    TestRunner.BeginTestSession();
    await TestRunner.EndTestSessionAsync();
    try
    {
      InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>(
        async () => await TestRunner.EndTestSessionAsync());
      invalidOperationException.Message.ShouldContain("no active host session");
    }
    finally
    {
      TestRunner.ClearRegisteredSessionFixtures();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task ConcurrentRuns_Should_KeepTheFixtureUntilEveryRunEnds()
  {
    LeaseOverlap.Reset();
    OverlapSessionFixture.Reset();
    TestRunner.ClearRegisteredSessionFixtures();
    TestRunner.RegisterSessionFixture<OverlapSessionFixture>();
    try
    {
      Task<TestRunStats> runA = TestRunner.RunTestsAsync<OverlapRunA>(new SessionFixtureCollectingSink());
      Task<TestRunStats> runB = TestRunner.RunTestsAsync<OverlapRunB>(new SessionFixtureCollectingSink());
      try
      {
        await runA.WaitAsync(TimeSpan.FromSeconds(5));
      }
      finally
      {
        LeaseOverlap.AFinishedTaskCompletionSource.TrySetResult();
      }

      await runB.WaitAsync(TimeSpan.FromSeconds(5));
      runA.Result.Success.ShouldBeTrue();
      runB.Result.Success.ShouldBeTrue();
      OverlapSessionFixture.CreateCount.ShouldBe(1);
      OverlapSessionFixture.DisposeCount.ShouldBe(1);
      LeaseOverlap.SawDisposed.ShouldBe(0);
    }
    finally
    {
      LeaseOverlap.ReleaseATaskCompletionSource.TrySetResult();
      LeaseOverlap.AFinishedTaskCompletionSource.TrySetResult();
      TestRunner.ClearRegisteredSessionFixtures();
      OverlapSessionFixture.Reset();
      LeaseOverlap.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.EndTestSessionAsync))]
  public static async Task CapturedEpoch_Should_EndQuietlyAfterClear()
  {
    await ClearLiveSessionFixturesAsync();
    HostStressFixture.Reset();
    TestRunner.RegisterSessionFixture<HostStressFixture>();
    long clearEpoch = TestRunner.BeginTestSession();
    try
    {
      TestRunner.ClearRegisteredSessionFixtures();
      await TestRunner.EndTestSessionAsync(clearEpoch);

      InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>(
        async () => await TestRunner.EndTestSessionAsync());
      invalidOperationException.Message.ShouldContain("no active host session");

      TestRunner.RegisterSessionFixture<HostStressFixture>();
      TestRunner.BeginTestSession();
      _ = await SessionFixture.GetAsync<HostStressFixture>();
      await TestRunner.EndTestSessionAsync();
      HostStressFixture.CreateCount.ShouldBe(1);
      HostStressFixture.DisposeCount.ShouldBe(1);
    }
    finally
    {
      await EndIfHostOpenAsync();
      TestRunner.ClearRegisteredSessionFixtures();
      HostStressFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.EndTestSessionAsync))]
  public static async Task ConcurrentBeginEnd_Should_DisposeEachCreatedInstance()
  {
    await ClearLiveSessionFixturesAsync();
    HostStressFixture.Reset();
    TestRunner.RegisterSessionFixture<HostStressFixture>();
    try
    {
      TaskCompletionSource taskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      Task[] workers = new Task[8];
      for (int index = 0; index < workers.Length; index++)
      {
        workers[index] = Task.Run(async () =>
        {
          await taskCompletionSource.Task.ConfigureAwait(false);
          await HostStressLoopAsync().ConfigureAwait(false);
        });
      }

      taskCompletionSource.SetResult();
      await Task.WhenAll(workers);
      HostStressFixture.CreateCount.ShouldBe(HostStressFixture.DisposeCount);
      HostStressFixture.CreateCount.ShouldBeGreaterThan(0);
    }
    finally
    {
      await EndIfHostOpenAsync();
      TestRunner.ClearRegisteredSessionFixtures();
      HostStressFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task ConcurrentLoneRuns_Should_NotDisposeUnderALiveRun()
  {
    LoneStressFixture.Reset();
    TestRunner.ClearRegisteredSessionFixtures();
    TestRunner.RegisterSessionFixture<LoneStressFixture>();
    try
    {
      TaskCompletionSource taskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      Task<TestRunStats>[] runs = new Task<TestRunStats>[8];
      for (int index = 0; index < runs.Length; index++)
      {
        runs[index] = Task.Run(async () =>
        {
          await taskCompletionSource.Task.ConfigureAwait(false);
          return await TestRunner.RunTestsAsync<LoneStressRun>(NullSink.Instance).ConfigureAwait(false);
        });
      }

      taskCompletionSource.SetResult();
      TestRunStats[] stats = await Task.WhenAll(runs);
      foreach (TestRunStats testRunStats in stats)
      {
        testRunStats.Success.ShouldBeTrue();
      }

      LoneStressFixture.SawDisposed.ShouldBe(0);
      LoneStressFixture.CreateCount.ShouldBe(LoneStressFixture.DisposeCount);
      LoneStressFixture.CreateCount.ShouldBeGreaterThan(0);
    }
    finally
    {
      TestRunner.ClearRegisteredSessionFixtures();
      LoneStressFixture.Reset();
    }
  }

  private static async Task HostStressLoopAsync()
  {
    for (int iteration = 0; iteration < 20; iteration++)
    {
      await Task.Yield();
      TestRunner.BeginTestSession();
      try
      {
        HostStressFixture hostStressFixture = await SessionFixture.GetAsync<HostStressFixture>();
        hostStressFixture.ShouldNotBeNull();
        await Task.Yield();
      }
      finally
      {
        await TestRunner.EndTestSessionAsync();
      }
    }
  }

  private static async Task EndIfHostOpenAsync()
  {
    try
    {
      await TestRunner.EndTestSessionAsync();
    }
    catch (InvalidOperationException invalidOperationException) when (invalidOperationException.Message.Contains(
      "no active host session",
      StringComparison.Ordinal))
    {
    }
  }

  private static async Task ClearLiveSessionFixturesAsync()
  {
    for (int attempt = 0; attempt < 512; attempt++)
    {
      try
      {
        TestRunner.ClearRegisteredSessionFixtures();
        return;
      }
      catch (InvalidOperationException invalidOperationException) when (invalidOperationException.Message.Contains(
        "live instance",
        StringComparison.Ordinal))
      {
        try
        {
          await TestRunner.EndTestSessionAsync();
        }
        catch (InvalidOperationException)
        {
        }
      }
    }

    TestRunner.ClearRegisteredSessionFixtures();
  }
}

public static class DisposeOrderLog
{
  private static readonly Lock Lock = new();
  private static readonly List<string> Events = [];

  public static void Reset()
  {
    lock (Lock)
    {
      Events.Clear();
    }
  }

  public static void Add(string name)
  {
    lock (Lock)
    {
      Events.Add(name);
    }
  }

  public static string[] Snapshot()
  {
    lock (Lock)
    {
      return [.. Events];
    }
  }
}

public sealed class FirstOrderFixture : IAsyncDisposable
{
  public static Task<FirstOrderFixture> CreateAsync()
  {
    return Task.FromResult(new FirstOrderFixture());
  }

  public ValueTask DisposeAsync()
  {
    DisposeOrderLog.Add("dispose-first");
    return ValueTask.CompletedTask;
  }
}

public sealed class SecondOrderFixture : IAsyncDisposable
{
  public static Task<SecondOrderFixture> CreateAsync()
  {
    return Task.FromResult(new SecondOrderFixture());
  }

  public ValueTask DisposeAsync()
  {
    DisposeOrderLog.Add("dispose-second");
    return ValueTask.CompletedTask;
  }
}

public sealed class ThirdOrderFixture : IAsyncDisposable
{
  public static Task<ThirdOrderFixture> CreateAsync()
  {
    return Task.FromResult(new ThirdOrderFixture());
  }

  public ValueTask DisposeAsync()
  {
    DisposeOrderLog.Add("dispose-third");
    return ValueTask.CompletedTask;
  }
}

public static class LeaseOverlap
{
  public static TaskCompletionSource AEnteredTaskCompletionSource { get; private set; } = NewSource();

  public static TaskCompletionSource ReleaseATaskCompletionSource { get; private set; } = NewSource();

  public static TaskCompletionSource AFinishedTaskCompletionSource { get; private set; } = NewSource();

  public static int SawDisposed;

  public static void Reset()
  {
    AEnteredTaskCompletionSource = NewSource();
    ReleaseATaskCompletionSource = NewSource();
    AFinishedTaskCompletionSource = NewSource();
    SawDisposed = 0;
  }

  private static TaskCompletionSource NewSource()
  {
    return new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
  }
}

public sealed class OverlapSessionFixture : IAsyncDisposable
{
  public static int CreateCount;
  public static int DisposeCount;
  private volatile bool DisposedFlag;

  public bool Disposed => DisposedFlag;

  public static void Reset()
  {
    Interlocked.Exchange(ref CreateCount, 0);
    Interlocked.Exchange(ref DisposeCount, 0);
  }

  public static Task<OverlapSessionFixture> CreateAsync()
  {
    Interlocked.Increment(ref CreateCount);
    return Task.FromResult(new OverlapSessionFixture());
  }

  public ValueTask DisposeAsync()
  {
    DisposedFlag = true;
    Interlocked.Increment(ref DisposeCount);
    return ValueTask.CompletedTask;
  }
}

public sealed class HostStressFixture : IAsyncDisposable
{
  public static int CreateCount;
  public static int DisposeCount;

  public static void Reset()
  {
    Interlocked.Exchange(ref CreateCount, 0);
    Interlocked.Exchange(ref DisposeCount, 0);
  }

  public static Task<HostStressFixture> CreateAsync()
  {
    Interlocked.Increment(ref CreateCount);
    return Task.FromResult(new HostStressFixture());
  }

  public ValueTask DisposeAsync()
  {
    Interlocked.Increment(ref DisposeCount);
    return ValueTask.CompletedTask;
  }
}

public sealed class LoneStressFixture : IAsyncDisposable
{
  public static int CreateCount;
  public static int DisposeCount;
  public static int SawDisposed;
  private volatile bool DisposedFlag;

  public bool Disposed => DisposedFlag;

  public static void Reset()
  {
    Interlocked.Exchange(ref CreateCount, 0);
    Interlocked.Exchange(ref DisposeCount, 0);
    Interlocked.Exchange(ref SawDisposed, 0);
  }

  public static Task<LoneStressFixture> CreateAsync()
  {
    Interlocked.Increment(ref CreateCount);
    return Task.FromResult(new LoneStressFixture());
  }

  public ValueTask DisposeAsync()
  {
    DisposedFlag = true;
    Interlocked.Increment(ref DisposeCount);
    return ValueTask.CompletedTask;
  }
}

public class LoneStressRun
{
  public static async Task OnlyTest()
  {
    LoneStressFixture loneStressFixture = await SessionFixture.GetAsync<LoneStressFixture>();
    await Task.Yield();
    if (loneStressFixture.Disposed)
    {
      Interlocked.Increment(ref LoneStressFixture.SawDisposed);
    }
  }
}

public class OverlapRunA
{
  public static async Task OnlyTest()
  {
    _ = await SessionFixture.GetAsync<OverlapSessionFixture>();
    LeaseOverlap.AEnteredTaskCompletionSource.TrySetResult();
    await LeaseOverlap.ReleaseATaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(5));
  }
}

public class OverlapRunB
{
  public static async Task OnlyTest()
  {
    OverlapSessionFixture overlapSessionFixture = await SessionFixture.GetAsync<OverlapSessionFixture>();
    await LeaseOverlap.AEnteredTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(5));
    LeaseOverlap.ReleaseATaskCompletionSource.TrySetResult();
    await LeaseOverlap.AFinishedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(5));
    if (overlapSessionFixture.Disposed)
    {
      LeaseOverlap.SawDisposed = 1;
    }
  }
}
