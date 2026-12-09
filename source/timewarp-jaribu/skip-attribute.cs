namespace TimeWarp.Jaribu;

#region Purpose
// Marks a test method skipped and keeps the caller's reason.
#endregion

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class SkipAttribute : Attribute
{
  public string Reason { get; }

  public SkipAttribute(string reason)
  {
    ArgumentNullException.ThrowIfNull(reason);
    Reason = reason;
  }
}
