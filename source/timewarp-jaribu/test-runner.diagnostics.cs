namespace TimeWarp.Jaribu;

#region Purpose
// Reports tests and hooks that will not run, empty runs, and the displayed class name.
#endregion

#region Design
// A discoverable test is public static non-generic Task and is not a lifecycle hook.
// Task<T>, ValueTask, ValueTask<T>, async void, and open generic Task are near-misses.
// Ordinary void warns only for X_Should_Y names, including on base classes.
// Tests declared on a base class are near-misses
// because selecting a derived class runs only its own tests.
// ResolveHook validates hook signatures. We report a valid CleanUpOnce as a
// near-miss when the hierarchy has no SetupOnce. An invalid SetupOnce keeps
// its validation error and does not count as missing.
// TestRunOptions.StrictSignatures turns each near-miss into an Error node. The node carries
// that MethodInfo, and its uid always includes the near-miss index, so an
// overload does not go through GetMethod. Otherwise the text is stored on
// TestRunStats.SignatureWarnings and the run still succeeds when real tests
// passed. A method predicate or case predicate that selected no nodes omits
// those Error nodes. The warning text stays on SignatureWarnings. A method-name
// filter still reports the Error nodes. No discoverable tests fails unless
// TestRunOptions.AllowEmpty is set. A method filter, method predicate, or case predicate
// skips that empty-run node.
// A tag filter that selects nothing is not an empty class: the caller passes
// classHadTests from discovery before selection. The displayed class name
// drops one trailing "Tests" only when characters remain before that suffix.
#endregion

public static partial class TestRunner
{
  private readonly record struct NearMiss(MethodInfo MethodInfo, string Message);

  private static string ReportedClassName(Type type)
  {
    const string Suffix = "Tests";
    string name = type.Name;
    if (name.Length > Suffix.Length && name.EndsWith(Suffix, StringComparison.Ordinal))
    {
      return name[..^Suffix.Length];
    }

    return name;
  }

  private static List<NearMiss> DescribeNearMissTests(Type type, ClassMetadata classMetadata)
  {
    List<NearMiss> nearMisses = [];
    AddSignatureWarnings(type, nearMisses, baseClass: false);

    for (Type? baseType = type.BaseType; baseType is not null && baseType != typeof(object); baseType = baseType.BaseType)
    {
      AddSignatureWarnings(baseType, nearMisses, baseClass: true);
      foreach (MethodInfo methodInfo in DiscoverTests(baseType))
      {
        nearMisses.Add(new NearMiss(
          methodInfo,
          $"Near-miss test '{baseType.FullName}.{methodInfo.Name}' is declared on a base class. " +
          $"Only tests declared on '{type.FullName}' run when that class is selected."));
      }
    }

    if (classMetadata.SetupOnceHookResolveResult is { MethodInfo: null, ValidationErrorException: null } &&
        classMetadata.CleanUpOnceHookResolveResult.MethodInfo is MethodInfo cleanUpOnceMethodInfo)
    {
      nearMisses.Add(new NearMiss(
        cleanUpOnceMethodInfo,
        $"Near-miss hook '{cleanUpOnceMethodInfo.DeclaringType?.FullName}.CleanUpOnce' never runs " +
        $"because '{type.FullName}' has no SetupOnce."));
    }

    return nearMisses;
  }

  private static async Task ApplySignatureDiagnosticsAsync(
    Type type,
    IReadOnlyList<NearMiss> nearMisses,
    bool classHadTests,
    bool strictSignatures,
    bool allowEmpty,
    bool selectionFilterActive,
    bool predicateFilterActive,
    bool cancellationRequested,
    ITestResultSink testResultSink,
    List<TestNodeInfo> results)
  {
    bool skipUnselectedStrictNodes = predicateFilterActive && results.Count == 0;
    if (!cancellationRequested && strictSignatures && !skipUnselectedStrictNodes)
    {
      for (int index = 0; index < nearMisses.Count; index++)
      {
        NearMiss nearMiss = nearMisses[index];
        string indexText = index.ToString(CultureInfo.InvariantCulture);
        string displayName = nearMiss.MethodInfo.Name;
        if (results.Exists(testNodeInfo => testNodeInfo.DisplayName == displayName))
        {
          displayName = $"{displayName}#{indexText}";
        }

        string uid = $"{type.FullName}.{nearMiss.MethodInfo.Name}#near-miss-{indexText}";
        await EmitSyntheticHookFailureAsync(
          type,
          displayName,
          new InvalidOperationException(nearMiss.Message),
          testResultSink,
          results,
          nearMiss.Message,
          TestNodeState.Error,
          methodInfo: nearMiss.MethodInfo,
          uid: uid).ConfigureAwait(false);
      }
    }

    bool alreadyFailing = results.Exists(testNodeInfo => TestRunStats.IsFailingState(testNodeInfo.State));
    if (classHadTests || allowEmpty || cancellationRequested || alreadyFailing || selectionFilterActive)
    {
      return;
    }

    InvalidOperationException invalidOperationException = new(
      $"No tests executed. Set {nameof(TestRunOptions)}.{nameof(TestRunOptions.AllowEmpty)} to true " +
      "or use --allow-empty with dotnet test.");
    await EmitSyntheticHookFailureAsync(
      type,
      "NoTests",
      invalidOperationException,
      testResultSink,
      results,
      invalidOperationException.Message,
      TestNodeState.Error).ConfigureAwait(false);
  }

  private static void AddSignatureWarnings(Type type, List<NearMiss> nearMisses, bool baseClass)
  {
    foreach (MethodInfo methodInfo in type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
    {
      if (!IsNearMissTest(methodInfo, baseClass))
      {
        continue;
      }

      string declaringType = methodInfo.DeclaringType?.FullName ?? type.FullName ?? type.Name;
      string returned = DescribeNearMissReturn(methodInfo);
      nearMisses.Add(new NearMiss(
        methodInfo,
        $"Near-miss test '{declaringType}.{methodInfo.Name}' returns '{returned}'. " +
        "Tests must be public static non-generic methods that return Task."));
    }
  }

  private static bool IsNearMissTest(MethodInfo methodInfo, bool baseClass)
  {
    if (methodInfo.IsSpecialName || !methodInfo.IsPublic || !methodInfo.IsStatic || IsHookName(methodInfo.Name))
    {
      return false;
    }

    if (methodInfo.ReturnType == typeof(void))
    {
      const string Separator = "_Should_";
      string name = methodInfo.Name;
      bool testName = name.Length > Separator.Length + 1 &&
        name.AsSpan(1, name.Length - 2).Contains(Separator, StringComparison.Ordinal);
      return testName || (!baseClass && IsAsyncVoid(methodInfo));
    }

    if (baseClass)
    {
      return false;
    }

    if (methodInfo.ReturnType == typeof(Task))
    {
      return methodInfo.IsGenericMethodDefinition;
    }

    if (methodInfo.ReturnType == typeof(ValueTask))
    {
      return true;
    }

    if (!methodInfo.ReturnType.IsGenericType)
    {
      return false;
    }

    Type type = methodInfo.ReturnType.GetGenericTypeDefinition();
    return type == typeof(Task<>) || type == typeof(ValueTask<>);
  }

  private static bool IsHookName(string name)
  {
    return name is "Setup" or "CleanUp" or "SetupOnce" or "CleanUpOnce";
  }

  private static bool IsAsyncVoid(MethodInfo methodInfo)
  {
    return methodInfo.ReturnType == typeof(void) &&
      methodInfo.GetCustomAttribute<AsyncStateMachineAttribute>() is not null;
  }

  private static string DescribeNearMissReturn(MethodInfo methodInfo)
  {
    if (methodInfo.ReturnType == typeof(void))
    {
      return IsAsyncVoid(methodInfo) ? "async void" : "void";
    }

    if (methodInfo.IsGenericMethodDefinition && methodInfo.ReturnType == typeof(Task))
    {
      return "open generic Task";
    }

    return FormatReturnType(methodInfo.ReturnType);
  }

  private static string FormatReturnType(Type returnType)
  {
    if (!returnType.IsGenericType)
    {
      return returnType.Name;
    }

    Type type = returnType.GetGenericTypeDefinition();
    string name = type == typeof(Task<>) ? "Task"
      : type == typeof(ValueTask<>) ? "ValueTask"
      : type.Name;
    string arguments = string.Join(
      ", ",
      returnType.GetGenericArguments().Select(FormatReturnType));
    return $"{name}<{arguments}>";
  }
}
