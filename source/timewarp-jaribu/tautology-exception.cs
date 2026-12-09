namespace TimeWarp.Jaribu;

#region Purpose
// The failure strict tautology mode attaches to a test that proved nothing.
#endregion

public sealed class TautologyException : Exception
{
  public TautologyException()
    : base("The test proved nothing.")
  {
  }

  public TautologyException(string message)
    : base(message)
  {
    ArgumentNullException.ThrowIfNull(message);
  }

  public TautologyException(string message, Exception innerException)
    : base(message, innerException)
  {
    ArgumentNullException.ThrowIfNull(message);
    ArgumentNullException.ThrowIfNull(innerException);
  }
}
