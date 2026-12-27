namespace TimeWarp.Jaribu.MtpValidation;

#region Purpose
// Record the lifetime of one fixture across two classes in the real MTP host.
#endregion

#region Design
// Only the session probe supplies a log path. Other validation runs assert
// exact discovery lists and must not register these two classes.
#endregion

public sealed class SharedSessionFixture(string logPath) : IAsyncDisposable
{
  private static readonly string? LogPath = Environment.GetEnvironmentVariable("JARIBU_VALIDATION_SESSION_LOG");

  [ModuleInitializer]
  internal static void Register()
  {
    if (!string.IsNullOrEmpty(LogPath))
    {
      RegisterSessionFixture<SharedSessionFixture>();
      RegisterTests<FirstSessionTests>();
      RegisterTests<SecondSessionTests>();
    }
  }

  public static Task<SharedSessionFixture> CreateAsync()
  {
    File.AppendAllText(LogPath!, "create\n");
    return Task.FromResult(new SharedSessionFixture(LogPath!));
  }

  public void RecordUse(string name) => File.AppendAllText(logPath, name + "\n");

  public ValueTask DisposeAsync()
  {
    File.AppendAllText(logPath, "dispose\n");
    return ValueTask.CompletedTask;
  }
}

public class FirstSessionTests
{
  public static async Task FirstUse()
  {
    SharedSessionFixture sharedSessionFixture = await SessionFixture.GetAsync<SharedSessionFixture>();
    sharedSessionFixture.RecordUse(nameof(FirstUse));
  }
}

public class SecondSessionTests
{
  public static async Task SecondUse()
  {
    SharedSessionFixture sharedSessionFixture = await SessionFixture.GetAsync<SharedSessionFixture>();
    sharedSessionFixture.RecordUse(nameof(SecondUse));
  }
}
