namespace TimeWarp.Jaribu;

#region Purpose
// Registrations are process-wide. Each session owns its instances and failures.
#endregion

public static class SessionFixture
{
  private static readonly Lock RegistryLock = new();
  private static readonly Dictionary<Type, MethodInfo> Registry = [];

  public static Task<T> GetAsync<T>(CancellationToken cancellationToken = default)
    where T : class, IAsyncDisposable
  {
    return TestSession.CurrentTestSession?.GetAsync<T>(cancellationToken)
      ?? Task.FromException<T>(new InvalidOperationException(
        $"No active test session. SessionFixture.GetAsync<{typeof(T).Name}>() " +
        "requires BeginTestSession / RunTestsAsync / RunAllTests / MTP session."));
  }

  internal static MethodInfo Factory(Type fixtureType)
  {
    lock (RegistryLock)
    {
      if (Registry.TryGetValue(fixtureType, out MethodInfo? methodInfo))
      {
        return methodInfo;
      }
    }

    throw new InvalidOperationException(
      $"Session fixture '{fixtureType.Name}' is not registered.\n" +
      $"Call TestRunner.RegisterSessionFixture<{fixtureType.Name}>() from a [ModuleInitializer]\n" +
      "alongside RegisterTests. See Jaribu session fixtures docs.");
  }

  internal static void Register(Type fixtureType)
  {
    ArgumentNullException.ThrowIfNull(fixtureType);

    if (!typeof(IAsyncDisposable).IsAssignableFrom(fixtureType))
    {
      throw new InvalidOperationException(
        $"Session fixture '{fixtureType.FullName}' must implement IAsyncDisposable.");
    }

    if (fixtureType.IsAbstract || fixtureType.IsInterface)
    {
      throw new InvalidOperationException(
        $"Session fixture '{fixtureType.FullName}' must be a concrete class.");
    }

    MethodInfo methodInfo = ResolveCreateFactory(fixtureType);

    lock (RegistryLock)
    {
      if (Registry.ContainsKey(fixtureType))
      {
        throw new InvalidOperationException(
          $"Session fixture '{fixtureType.FullName}' is already registered. " +
          "Double-registration is not allowed; register once from a [ModuleInitializer].");
      }

      Registry[fixtureType] = methodInfo;
    }
  }

  private static MethodInfo ResolveCreateFactory(Type fixtureType)
  {
    const BindingFlags bindingFlags =
      BindingFlags.Public |
      BindingFlags.NonPublic |
      BindingFlags.Static |
      BindingFlags.Instance |
      BindingFlags.DeclaredOnly;

    List<MethodInfo> named = [];
    Type? currentType = fixtureType;
    while (currentType is not null && currentType != typeof(object))
    {
      foreach (MethodInfo currentMethodInfo in currentType.GetMethods(bindingFlags))
      {
        if (currentMethodInfo.Name == "CreateAsync")
        {
          named.Add(currentMethodInfo);
        }
      }

      if (named.Count > 0)
      {
        break;
      }

      currentType = currentType.BaseType;
    }

    if (named.Count == 0)
    {
      throw new InvalidOperationException(
        $"Session fixture '{fixtureType.FullName}' must declare " +
        $"'public static Task<{fixtureType.Name}> CreateAsync()' (parameterless).");
    }

    if (named.Count > 1)
    {
      throw new InvalidOperationException(
        $"Session fixture '{fixtureType.FullName}' has multiple methods named 'CreateAsync'. " +
        "Exactly one 'public static Task<T> CreateAsync()' is required.");
    }

    MethodInfo methodInfo = named[0];
    Type expectedReturnType = typeof(Task<>).MakeGenericType(fixtureType);

    if (!methodInfo.IsPublic ||
        !methodInfo.IsStatic ||
        methodInfo.IsGenericMethodDefinition ||
        methodInfo.GetParameters().Length != 0 ||
        methodInfo.ReturnType != expectedReturnType)
    {
      throw new InvalidOperationException(
        $"Session fixture '{fixtureType.FullName}' method 'CreateAsync' must be " +
        $"'public static Task<{fixtureType.Name}> CreateAsync()' " +
        "(parameterless, non-generic). Non-conforming signatures fail registration.");
    }

    return methodInfo;
  }
}
