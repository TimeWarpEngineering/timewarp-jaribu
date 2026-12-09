namespace TimeWarp.Jaribu.MtpValidation;

#region Purpose
// Exception and boundary cases the MTP harness launches out of process.
#endregion

#region Design
// Immediate completion - should pass well within timeout
#endregion

[TestTag("EdgeCases")]
public class EdgeCaseTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<EdgeCaseTests>();

  [KnownTautology("MTP null-reference failure fixture")]
  public static async Task NullReferenceExceptionTest()
  {
    await Task.CompletedTask;
    string? nullString = null;
    _ = nullString!.Length;
  }

  public static async Task ArgumentExceptionTest()
  {
    await Task.CompletedTask;
    throw new ArgumentException("Invalid argument provided", "testParam");
  }

  public static async Task WorkThenPassTest()
  {
    int sum = 0;
    for (int i = 0; i < 100; i++)
    {
      sum += i;
    }

    sum.ShouldBe(4950);
    await Task.CompletedTask;
  }

  public static async Task MultipleAssertionsPassTest()
  {
    int a = 5;
    int b = 10;

    a.ShouldBeLessThan(b);
    b.ShouldBeGreaterThan(a);
    (a + b).ShouldBe(15);

    await Task.CompletedTask;
  }

  [KnownTautology("MTP short timeout path")]
  [Timeout(1000)]
  public static async Task QuickOperationWithTimeoutTest()
  {
    await Task.CompletedTask;
  }
}
