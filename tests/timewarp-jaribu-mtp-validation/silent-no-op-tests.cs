namespace TimeWarp.Jaribu.MtpValidation;

#region Purpose
// A real test beside two near-misses exercises MTP warning output and strict mode.
#endregion

[TestTag("SignatureWarning")]
public class SignatureWarningTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<SignatureWarningTests>();

  [KnownTautology("signature-warning companion")]
  public static async Task Real()
  {
    await Task.CompletedTask;
  }

  public static void Void_Should_Warn() { }

  public static Task<int> ReturnsTaskOfInt() => Task.FromResult(1);
}

[TestTag("AllowEmptyProbe")]
public class AllowEmptyProbeTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<AllowEmptyProbeTests>();
}
