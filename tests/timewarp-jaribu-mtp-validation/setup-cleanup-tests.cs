namespace TimeWarp.Jaribu.MtpValidation;

#region Purpose
// Setup and CleanUp lifecycle cases for the MTP harness.
#endregion

#region Design
// Setup has run for this test and CleanUp for it has not.
// How many earlier tests ran depends on order, so the check is only
// that setup ran and that cleanup still trails setup by one.
#endregion

[TestTag("Lifecycle")]
public class SetupCleanupTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<SetupCleanupTests>();

  private static int SetupCallCount;
  private static int CleanupCallCount;
  private static bool SetupWasCalled;

  public static async Task Setup()
  {
    SetupCallCount++;
    SetupWasCalled = true;
    await Task.CompletedTask;
  }

  public static async Task CleanUp()
  {
    CleanupCallCount++;
    await Task.CompletedTask;
  }

  public static async Task SetupWasCalledTest()
  {
    SetupWasCalled.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task SetupCalledMultipleTimesTest()
  {
    SetupCallCount.ShouldBeGreaterThan(0);
    CleanupCallCount.ShouldBe(SetupCallCount - 1);
    await Task.CompletedTask;
  }
}
