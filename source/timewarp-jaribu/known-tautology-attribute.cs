namespace TimeWarp.Jaribu;

#region Purpose
// Opts a smoke or compile-only test out of the tautology analyzer checks.
#endregion

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class KnownTautologyAttribute : Attribute
{
  public string Reason { get; }

  public KnownTautologyAttribute(string reason)
  {
    ArgumentNullException.ThrowIfNull(reason);
    Reason = reason;
  }
}
