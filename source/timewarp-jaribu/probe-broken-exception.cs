namespace TimeWarp.Jaribu;

#region Purpose
// The exception an instrumented member throws while prove mode is breaking it.
#endregion

public sealed class ProbeBrokenException : Exception
{
  public ProbeBrokenException()
    : base("Jaribu broke a production member.")
  {
    Token = string.Empty;
  }

  public ProbeBrokenException(string token)
    : base($"Jaribu broke '{token}'.")
  {
    ArgumentNullException.ThrowIfNull(token);
    Token = token;
  }

  public ProbeBrokenException(string message, Exception innerException)
    : base(message, innerException)
  {
    ArgumentNullException.ThrowIfNull(message);
    ArgumentNullException.ThrowIfNull(innerException);
    Token = string.Empty;
  }

  public string Token { get; }
}
