namespace TimeWarp.Jaribu;

#region Purpose
// Caches hook methods and Jaribu attribute values for each loaded class and method.
#endregion

#region Design
// A loaded test class does not gain hooks or attributes. The first read is kept
// for later runs of that type, including a constructor rejection.
// DefaultHookTimeout is applied when the timeout is read, not when it is cached,
// because a host can change that default between runs.
// Method attributes are keyed by MethodInfo. Inherited methods keep one entry.
// Input row order stays in InputRowOrder, which already caches per method.
// An exception that is not an attribute rejection is not cached.
#endregion

public static partial class TestRunner
{
  private static readonly ConcurrentDictionary<Type, ClassMetadata> ClassMetadataCache = new();
  private static readonly ConcurrentDictionary<MethodInfo, MethodMetadata> MethodMetadataCache = new();

  internal static ClassMetadata GetClassMetadata(Type testClassType)
  {
    ArgumentNullException.ThrowIfNull(testClassType);
    return ClassMetadataCache.GetOrAdd(testClassType, static type => ClassMetadata.Create(type));
  }

  internal static MethodMetadata GetMethodMetadata(MethodInfo currentMethodInfo)
  {
    ArgumentNullException.ThrowIfNull(currentMethodInfo);
    return MethodMetadataCache.GetOrAdd(currentMethodInfo, static methodInfo => MethodMetadata.Create(methodInfo));
  }

  private static void ReadAttribute<T>(Func<T?> read, out T? value, out Exception? errorException)
    where T : class
  {
    try
    {
      value = read();
      errorException = null;
    }
    catch (Exception exception) when (exception is ArgumentException or CustomAttributeFormatException)
    {
      value = null;
      errorException = exception;
    }
  }

  private static string[] ReadTags(MemberInfo memberInfo, out Exception? errorException)
  {
    try
    {
      List<string> tags = [];
      foreach (TestTagAttribute testTagAttribute in memberInfo.GetCustomAttributes<TestTagAttribute>(inherit: true))
      {
        tags.Add(testTagAttribute.Tag);
      }

      errorException = null;
      return tags.Count == 0 ? [] : [.. tags];
    }
    catch (Exception exception) when (exception is ArgumentException or CustomAttributeFormatException)
    {
      errorException = exception;
      return [];
    }
  }

  private static Exception? ReadInputAttributes(MethodInfo methodInfo)
  {
    try
    {
      _ = InputRowOrder.Ordered(methodInfo);
      return null;
    }
    catch (Exception exception) when (exception is ArgumentException or CustomAttributeFormatException)
    {
      return exception;
    }
  }

  private static void Rethrow(Exception? exception)
  {
    if (exception is not null)
    {
      ExceptionDispatchInfo.Capture(exception).Throw();
    }
  }

  internal sealed class ClassMetadata
  {
    private ClassMetadata(
      HookResolveResult setupHookResolveResult,
      HookResolveResult cleanUpHookResolveResult,
      HookResolveResult setupOnceHookResolveResult,
      HookResolveResult cleanUpOnceHookResolveResult,
      TimeoutAttribute? timeoutAttribute,
      Exception? timeoutErrorException,
      string[] tags,
      Exception? tagErrorException)
    {
      SetupHookResolveResult = setupHookResolveResult;
      CleanUpHookResolveResult = cleanUpHookResolveResult;
      SetupOnceHookResolveResult = setupOnceHookResolveResult;
      CleanUpOnceHookResolveResult = cleanUpOnceHookResolveResult;
      TimeoutValueTimeoutAttribute = timeoutAttribute;
      TimeoutErrorException = timeoutErrorException;
      TagValues = tags;
      TagErrorException = tagErrorException;
    }

    public HookResolveResult SetupHookResolveResult { get; }
    public HookResolveResult CleanUpHookResolveResult { get; }
    public HookResolveResult SetupOnceHookResolveResult { get; }
    public HookResolveResult CleanUpOnceHookResolveResult { get; }

    private TimeoutAttribute? TimeoutValueTimeoutAttribute { get; }
    private Exception? TimeoutErrorException { get; }
    private string[] TagValues { get; }
    private Exception? TagErrorException { get; }

    public TimeoutAttribute? CurrentTimeoutAttribute
    {
      get
      {
        Rethrow(TimeoutErrorException);
        return TimeoutValueTimeoutAttribute;
      }
    }

    public string[] Tags()
    {
      Rethrow(TagErrorException);
      return TagValues;
    }

    public bool TryReject(out JaribuAttributeRead.Rejection rejection)
    {
      if (TimeoutErrorException is not null)
      {
        rejection = new(nameof(TimeoutAttribute), "the class", TimeoutErrorException);
        return true;
      }

      if (TagErrorException is not null)
      {
        rejection = new(nameof(TestTagAttribute), "the class", TagErrorException);
        return true;
      }

      rejection = default;
      return false;
    }

    public static ClassMetadata Create(Type type)
    {
      ReadAttribute(
        () => type.GetCustomAttribute<TimeoutAttribute>(inherit: true),
        out TimeoutAttribute? timeoutAttribute,
        out Exception? timeoutErrorException);
      string[] tags = ReadTags(type, out Exception? tagErrorException);
      return new ClassMetadata(
        ResolveHook(type, "Setup"),
        ResolveHook(type, "CleanUp"),
        ResolveHook(type, "SetupOnce"),
        ResolveHook(type, "CleanUpOnce"),
        timeoutAttribute,
        timeoutErrorException,
        tags,
        tagErrorException);
    }
  }

  internal sealed class MethodMetadata
  {
    private MethodMetadata(
      SkipAttribute? skipAttribute,
      Exception? skipErrorException,
      string[] tags,
      Exception? tagErrorException,
      Exception? inputErrorException,
      TimeoutAttribute? timeoutAttribute,
      Exception? timeoutErrorException,
      ProvesAttribute[] proves,
      Exception? provesErrorException,
      KnownTautologyAttribute? knownTautologyAttribute,
      Exception? knownTautologyErrorException)
    {
      SkipValueSkipAttribute = skipAttribute;
      SkipErrorException = skipErrorException;
      TagValues = tags;
      TagErrorException = tagErrorException;
      InputErrorException = inputErrorException;
      TimeoutValueTimeoutAttribute = timeoutAttribute;
      TimeoutErrorException = timeoutErrorException;
      ProvesValues = proves;
      ProvesErrorException = provesErrorException;
      KnownTautologyValueKnownTautologyAttribute = knownTautologyAttribute;
      KnownTautologyErrorException = knownTautologyErrorException;
    }

    private SkipAttribute? SkipValueSkipAttribute { get; }
    private Exception? SkipErrorException { get; }
    private string[] TagValues { get; }
    private Exception? TagErrorException { get; }
    private Exception? InputErrorException { get; }
    private TimeoutAttribute? TimeoutValueTimeoutAttribute { get; }
    private Exception? TimeoutErrorException { get; }
    private ProvesAttribute[] ProvesValues { get; }
    private Exception? ProvesErrorException { get; }
    private KnownTautologyAttribute? KnownTautologyValueKnownTautologyAttribute { get; }
    private Exception? KnownTautologyErrorException { get; }

    public SkipAttribute? CurrentSkipAttribute
    {
      get
      {
        Rethrow(SkipErrorException);
        return SkipValueSkipAttribute;
      }
    }

    public TimeoutAttribute? CurrentTimeoutAttribute
    {
      get
      {
        Rethrow(TimeoutErrorException);
        return TimeoutValueTimeoutAttribute;
      }
    }

    public string[] Tags()
    {
      Rethrow(TagErrorException);
      return TagValues;
    }

    public ProvesAttribute[] Proves()
    {
      Rethrow(ProvesErrorException);
      return ProvesValues;
    }

    public KnownTautologyAttribute? CurrentKnownTautologyAttribute
    {
      get
      {
        Rethrow(KnownTautologyErrorException);
        return KnownTautologyValueKnownTautologyAttribute;
      }
    }

    public bool TryReject(out JaribuAttributeRead.Rejection rejection)
    {
      if (SkipErrorException is not null)
      {
        rejection = new(nameof(SkipAttribute), "the method", SkipErrorException);
        return true;
      }

      if (TagErrorException is not null)
      {
        rejection = new(nameof(TestTagAttribute), "the method", TagErrorException);
        return true;
      }

      if (InputErrorException is not null)
      {
        rejection = new(nameof(InputAttribute), "the method", InputErrorException);
        return true;
      }

      if (TimeoutErrorException is not null)
      {
        rejection = new(nameof(TimeoutAttribute), "the method", TimeoutErrorException);
        return true;
      }

      if (ProvesErrorException is not null)
      {
        rejection = new(nameof(ProvesAttribute), "the method", ProvesErrorException);
        return true;
      }

      if (KnownTautologyErrorException is not null)
      {
        rejection = new(nameof(KnownTautologyAttribute), "the method", KnownTautologyErrorException);
        return true;
      }

      rejection = default;
      return false;
    }

    public static MethodMetadata Create(MethodInfo methodInfo)
    {
      ReadAttribute(
        () => methodInfo.GetCustomAttribute<SkipAttribute>(),
        out SkipAttribute? skipAttribute,
        out Exception? skipErrorException);
      string[] tags = ReadTags(methodInfo, out Exception? tagErrorException);
      Exception? inputErrorException = ReadInputAttributes(methodInfo);
      ReadAttribute(
        () => methodInfo.GetCustomAttribute<TimeoutAttribute>(inherit: false),
        out TimeoutAttribute? timeoutAttribute,
        out Exception? timeoutErrorException);
      ProvesAttribute[] proves = ReadProves(methodInfo, out Exception? provesErrorException);
      ReadAttribute(
        () => methodInfo.GetCustomAttribute<KnownTautologyAttribute>(inherit: false),
        out KnownTautologyAttribute? knownTautologyAttribute,
        out Exception? knownErrorException);
      return new MethodMetadata(
        skipAttribute,
        skipErrorException,
        tags,
        tagErrorException,
        inputErrorException,
        timeoutAttribute,
        timeoutErrorException,
        proves,
        provesErrorException,
        knownTautologyAttribute,
        knownErrorException);
    }
  }

  private static ProvesAttribute[] ReadProves(MethodInfo methodInfo, out Exception? errorException)
  {
    try
    {
      ProvesAttribute[] claims = [.. methodInfo.GetCustomAttributes<ProvesAttribute>(inherit: false)];
      errorException = null;
      return claims;
    }
    catch (Exception exception) when (exception is ArgumentException or CustomAttributeFormatException)
    {
      errorException = exception;
      return [];
    }
  }
}
