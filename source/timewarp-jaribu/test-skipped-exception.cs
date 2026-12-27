namespace TimeWarp.Jaribu;

#region Purpose
// Carries the reason from TestRunner.Skip out of the test body.
#endregion

#region Design
// The runner recognizes the exception type after unwrapping reflection calls.
// The completed node exposes the reason without reporting a failure exception.
#endregion

public sealed class TestSkippedException : Exception
{
  public TestSkippedException() { }

  public TestSkippedException(string message) : base(message) { }

  public TestSkippedException(string message, Exception innerException) : base(message, innerException) { }
}
