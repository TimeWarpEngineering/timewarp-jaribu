namespace TimeWarp.Jaribu;

#region Purpose
// Records production methods a test enters and throws when prove mode breaks one.
#endregion

#region Design
// The instrumenter inserts Enter at the start of each production method and Leave
// in a finally, so depth tracks the call the test made directly.
// The runner ignores its wait and every method that wait calls. A timeout read
// of TimeProvider is not coverage for the test.
// Enter returns immediately when no scope is active, so an instrumented build
// stays quiet during a normal run. The runner pushes a scope only for coverage
// or prove mode, and it records only while the test body is running.
// A broken prefix matches every overload of the claimed member.
// The probe types themselves are not instrumented, so Enter cannot recurse.
// Seen and the entry list are guarded because a test may enter from several tasks.

// The runner awaits the test through one helper. That frame and everything
// it calls sit on the runner flow, so they must not become the claim.
// The test's continuations captured IgnoredDepth 0 before the push.
// An unrelated loaded assembly can fail reflection. It is not the probe signal.
#endregion

public static class TautologyProbe
{
  private static readonly AsyncLocal<Scope?> AmbientAsyncLocal = new();
  private static readonly AsyncLocal<int> FlowDepthAsyncLocal = new();
  private static readonly AsyncLocal<int> IgnoredDepthAsyncLocal = new();
  private static bool InstrumentedSeen;

  internal readonly record struct Hit(string Token, int Depth);

  public static void Enter(string token)
  {
    Scope? scope = AmbientAsyncLocal.Value;
    if (scope is null)
    {
      return;
    }

    int depth = FlowDepthAsyncLocal.Value + 1;
    FlowDepthAsyncLocal.Value = depth;
    if (token is null)
    {
      return;
    }

    int ignored = IgnoredDepthAsyncLocal.Value;
    if (ignored != 0 && depth >= ignored)
    {
      return;
    }

    lock (scope.Gate)
    {
      if (!scope.Recording)
      {
        return;
      }

      scope.Entries.Add(new Hit(token, depth));
      scope.Seen.Add(token);
      if (IsBroken(scope, token))
      {
        throw new ProbeBrokenException(token);
      }
    }
  }

  public static void Leave()
  {
    if (AmbientAsyncLocal.Value is null)
    {
      return;
    }

    int depth = FlowDepthAsyncLocal.Value;
    if (depth > 0)
    {
      FlowDepthAsyncLocal.Value = depth - 1;
    }
  }

  internal static bool IsActive => AmbientAsyncLocal.Value is not null;

  internal static bool IsRecording
  {
    get
    {
      if (AmbientAsyncLocal.Value is not Scope scope)
      {
        return false;
      }

      lock (scope.Gate)
      {
        return scope.Recording;
      }
    }
  }

  internal static int PushIgnoredFrame()
  {
    int previous = IgnoredDepthAsyncLocal.Value;
    IgnoredDepthAsyncLocal.Value = FlowDepthAsyncLocal.Value + 1;
    return previous;
  }

  internal static void PopIgnoredFrame(int previous) => IgnoredDepthAsyncLocal.Value = previous;

  internal static void SetRecording(bool recording)
  {
    if (AmbientAsyncLocal.Value is Scope scope)
    {
      lock (scope.Gate)
      {
        scope.Recording = recording;
      }
    }
  }

  internal static Scope Push(IReadOnlyList<string>? brokenPrefixes)
  {
    Scope scope = new()
    {
      PreviousScope = AmbientAsyncLocal.Value,
      BrokenPrefixes = brokenPrefixes
    };
    AmbientAsyncLocal.Value = scope;
    return scope;
  }

  internal static void Pop(Scope scope)
  {
    ArgumentNullException.ThrowIfNull(scope);
    AmbientAsyncLocal.Value = scope.PreviousScope;
  }

  internal static bool AnyInstrumented()
  {
    if (InstrumentedSeen)
    {
      return true;
    }

    foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
    {
      try
      {
        if (assembly.GetCustomAttributes(typeof(InstrumentedAssemblyAttribute), inherit: false).Length > 0)
        {
          InstrumentedSeen = true;
          return true;
        }
      }
      catch (Exception exception) when (exception is FileNotFoundException
        or FileLoadException
        or TypeLoadException
        or ReflectionTypeLoadException
        or BadImageFormatException)
      {
      }
    }

    return false;
  }

  internal sealed class Scope
  {
    public Scope? PreviousScope { get; init; }

    public bool Recording { get; set; }

    public IReadOnlyList<string>? BrokenPrefixes { get; init; }

    public List<Hit> Entries { get; } = [];

    public HashSet<string> Seen { get; } = [];

    internal object Gate { get; } = new();

    public IReadOnlyList<Hit> Snapshot()
    {
      lock (Gate)
      {
        return [.. Entries];
      }
    }
  }

  private static bool IsBroken(Scope scope, string token)
  {
    if (scope.BrokenPrefixes is null)
    {
      return false;
    }

    foreach (string prefix in scope.BrokenPrefixes)
    {
      if (token.StartsWith(prefix, StringComparison.Ordinal))
      {
        return true;
      }
    }

    return false;
  }
}
