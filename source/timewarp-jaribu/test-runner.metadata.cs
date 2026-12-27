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
      InputAttribute[] inputs,
      Exception? inputErrorException,
      TimeoutAttribute? timeoutAttribute,
      Exception? timeoutErrorException)
    {
      SkipValueSkipAttribute = skipAttribute;
      SkipErrorException = skipErrorException;
      TagValues = tags;
      TagErrorException = tagErrorException;
      InputValues = inputs;
      InputErrorException = inputErrorException;
      TimeoutValueTimeoutAttribute = timeoutAttribute;
      TimeoutErrorException = timeoutErrorException;
    }

    private SkipAttribute? SkipValueSkipAttribute { get; }
    private Exception? SkipErrorException { get; }
    private string[] TagValues { get; }
    private Exception? TagErrorException { get; }
    private InputAttribute[] InputValues { get; }
    private Exception? InputErrorException { get; }
    private TimeoutAttribute? TimeoutValueTimeoutAttribute { get; }
    private Exception? TimeoutErrorException { get; }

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

    public InputAttribute[] Inputs()
    {
      Rethrow(InputErrorException);
      return InputValues;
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
      ReadAttribute(
        () => methodInfo.GetCustomAttributes<InputAttribute>().ToArray(),
        out InputAttribute[]? inputs,
        out Exception? inputErrorException);
      ReadAttribute(
        () => methodInfo.GetCustomAttribute<TimeoutAttribute>(inherit: false),
        out TimeoutAttribute? timeoutAttribute,
        out Exception? timeoutErrorException);
      return new MethodMetadata(
        skipAttribute,
        skipErrorException,
        tags,
        tagErrorException,
        inputs ?? [],
        inputErrorException,
        timeoutAttribute,
        timeoutErrorException);
    }
  }
}
