namespace TimeWarp.Jaribu;

#region Purpose
// Registers test classes and session fixtures, and begins or ends a host-owned session.
#endregion

public static partial class TestRunner
{
  public static void RegisterTests<T>() => RegisterTests(typeof(T));

  public static void RegisterTests(Type testType)
  {
    ArgumentNullException.ThrowIfNull(testType);

    lock (RegistrationGate)
    {
      if (!InternalRegisteredTestClasses.Contains(testType))
      {
        InternalRegisteredTestClasses.Add(testType);
      }
    }
  }

  public static void ClearRegisteredTests()
  {
    lock (RegistrationGate)
    {
      InternalRegisteredTestClasses.Clear();
    }
  }

  public static void RegisterSessionFixture<T>() where T : class, IAsyncDisposable
  {
    SessionFixture.Register(typeof(T));
  }

  public static TestSession BeginTestSession() => TestSession.Begin();

  public static Task EndTestSessionAsync(
    TestSession testSession,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(testSession);
    return testSession.EndAsync(cancellationToken);
  }
}
