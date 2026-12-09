namespace TimeWarp.Jaribu.MtpValidation;

#region Purpose
// Passing, failing, skipped, and timeout cases for the out-of-process MTP harness.
#endregion

#region Design
// The runner does not pass its token into the method. Bound the abandoned
// wait so it ends shortly after the 50ms timeout instead of running on.
#endregion

[TestTag("MtpValidation")]
public class BasicTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<BasicTests>();

  #region Passing Tests

  [KnownTautology("MTP pass path")]
  public static async Task PassingTest()
  {
    await Task.CompletedTask;
  }

  public static async Task AssertionPassingTest()
  {
    int result = 2 + 2;
    result.ShouldBe(4);
    await Task.CompletedTask;
  }

  [KnownTautology("MTP async delay path")]
  public static async Task AsyncWithDelayTest()
  {
    await Task.Delay(10);
  }

  #endregion

  #region Failing Tests

  public static async Task FailingWithExceptionTest()
  {
    await Task.CompletedTask;
    throw new InvalidOperationException("This test intentionally fails");
  }

  public static async Task FailingWithAssertionTest()
  {
    int result = 2 + 2;
    result.ShouldBe(5);
    await Task.CompletedTask;
  }

  #endregion

  #region Skipped Tests

  [Skip("Demonstrating skip functionality")]
  public static async Task SkippedTest()
  {
    await Task.CompletedTask;
    throw new InvalidOperationException("This should never execute");
  }

  [KnownTautology("MTP skip path")]
  [Skip("Feature not yet implemented")]
  public static async Task SkippedFeatureTest()
  {
    await Task.CompletedTask;
  }

  #endregion

  #region Timeout Tests

  [Timeout(50)]
  public static async Task TimeoutExceededTest()
  {
    using CancellationTokenSource cancellationTokenSource = new(TimeSpan.FromMilliseconds(200));
    try
    {
      await Task.Delay(Timeout.InfiniteTimeSpan, cancellationTokenSource.Token);
    }
    catch (OperationCanceledException) when (cancellationTokenSource.IsCancellationRequested)
    {
    }
  }

  [KnownTautology("MTP timeout budget path")]
  [Timeout(5000)]
  public static async Task TimeoutNotExceededTest()
  {
    await Task.Delay(10);
  }

  #endregion
}
