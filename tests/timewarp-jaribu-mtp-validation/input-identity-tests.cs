namespace TimeWarp.Jaribu.MtpValidation;

#region Purpose
// One failing input row and one passing row, so discovery and the run both report two nodes.
#endregion

[TestTag("InputIdentity")]
public class InputIdentityTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<InputIdentityTests>();

  [Input("fail")]
  [Input("pass")]
  public static async Task FailThenPass(string value)
  {
    if (value == "fail")
    {
      throw new InvalidOperationException("first input fails");
    }

    await Task.CompletedTask;
  }
}
