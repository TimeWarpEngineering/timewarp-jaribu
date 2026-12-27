namespace TimeWarp.Jaribu;

#region Purpose
// ActivitySource and span contract for one test class, one test case, and one hook.
#endregion

#region Design
// The source name is TimeWarp.Jaribu. StartActivity is the only per-test work when
// nothing listens: the runtime returns null and the runner keeps going.
// Span names start with jaribu.class, jaribu.test, or jaribu.hook so a trace view
// can group them. Attributes carry the class, method, case, outcome, and hook name.
// An ambient activity is the parent. With no ambient activity, a valid TRACEPARENT
// (and TRACESTATE) is the parent, which is how a child test process joins dev test.
// An invalid header is ignored and the span is a root.
// Failed, timed out, error, and cancelled outcomes set status Error. Passed sets Ok.
// Skipped stays unset. code.filepath is set by the MTP adapter when a PDB path exists.
// Outcome and argument text are the same strings the durations file stores.
#endregion

public static partial class JaribuTelemetry
{
  public const string ActivitySourceName = "TimeWarp.Jaribu";

  public const string ClassSpanPrefix = "jaribu.class";

  public const string TestSpanPrefix = "jaribu.test";

  public const string HookSpanPrefix = "jaribu.hook";

  public const string ClassAttribute = "jaribu.test.class";

  public const string MethodAttribute = "jaribu.test.method";

  public const string CaseIndexAttribute = "jaribu.test.case.index";

  public const string CaseArgumentsAttribute = "jaribu.test.case.arguments";

  public const string FilteredCountAttribute = "jaribu.test.filtered_count";

  public const string SkippedCountAttribute = "jaribu.test.skipped_count";

  public const string OutcomeAttribute = "jaribu.test.outcome";

  public const string SourceFileAttribute = "code.filepath";

  public const string HookNameAttribute = "jaribu.hook.name";

  public const string OutcomePassed = "passed";

  public const string OutcomeFailed = "failed";

  public const string OutcomeSkipped = "skipped";

  public const string OutcomeTimedOut = "timed_out";

  public const string OutcomeError = "error";

  public const string OutcomeCancelled = "cancelled";

  public const string HookSetup = "Setup";

  public const string HookCleanUp = "CleanUp";

  public const string HookSetupOnce = "SetupOnce";

  public const string HookCleanUpOnce = "CleanUpOnce";

  private const int ArgumentLimit = 256;
  private const int StatusLimit = 256;

  public static ActivitySource ActivitySource { get; } = new(ActivitySourceName);

  public static void SetSourceFile(string? filePath)
  {
    if (string.IsNullOrEmpty(filePath))
    {
      return;
    }

    Activity? activity = Activity.Current;
    if (activity is null || activity.Source != ActivitySource)
    {
      return;
    }

    activity.SetTag(SourceFileAttribute, filePath);
  }

  internal static Activity? StartClass(Type type)
  {
    ArgumentNullException.ThrowIfNull(type);
    EnsureStarted();
    string className = ClassName(type);
    Activity? activity = Start(string.Concat(ClassSpanPrefix, " ", className));
    activity?.SetTag(ClassAttribute, className);
    return activity;
  }

  internal static Activity? StartTest(
    Type type,
    MethodInfo methodInfo,
    IReadOnlyList<object?>? parameters,
    int? inputOrdinal)
  {
    ArgumentNullException.ThrowIfNull(type);
    ArgumentNullException.ThrowIfNull(methodInfo);
    EnsureStarted();
    string className = ClassName(type);
    string spanName = inputOrdinal is int index
      ? string.Concat(
        TestSpanPrefix,
        " ",
        className,
        ".",
        methodInfo.Name,
        "[",
        index.ToString(CultureInfo.InvariantCulture),
        "]")
      : string.Concat(TestSpanPrefix, " ", className, ".", methodInfo.Name);
    Activity? activity = Start(spanName);
    if (activity is null)
    {
      return null;
    }

    activity.SetTag(ClassAttribute, className);
    activity.SetTag(MethodAttribute, methodInfo.Name);
    if (inputOrdinal is int caseIndex)
    {
      activity.SetTag(CaseIndexAttribute, caseIndex);
    }

    string? arguments = FormatCaseArguments(parameters);
    if (arguments is not null)
    {
      activity.SetTag(CaseArgumentsAttribute, arguments);
    }

    return activity;
  }

  internal static Activity? StartHook(string hookName)
  {
    ArgumentException.ThrowIfNullOrEmpty(hookName);
    EnsureStarted();
    Activity? activity = Start(string.Concat(HookSpanPrefix, " ", hookName));
    activity?.SetTag(HookNameAttribute, hookName);
    return activity;
  }

  internal static void Complete(Activity? activity, TestNodeState testNodeState, Exception? exception)
  {
    if (activity is null)
    {
      return;
    }

    string outcome = OutcomeFor(testNodeState);
    activity.SetTag(OutcomeAttribute, outcome);
    if (IsError(testNodeState))
    {
      activity.SetStatus(ActivityStatusCode.Error, StatusDescription(outcome, exception));
      return;
    }

    if (testNodeState == TestNodeState.Passed)
    {
      activity.SetStatus(ActivityStatusCode.Ok);
    }
  }

  internal static void CompleteClass(Activity? activity, IReadOnlyList<TestNodeInfo> results, int filteredCount)
  {
    if (activity is null)
    {
      return;
    }

    bool failed = false;
    bool passed = false;
    int skippedCount = 0;
    foreach (TestNodeInfo testNodeInfo in results)
    {
      switch (testNodeInfo.State)
      {
        case TestNodeState.Passed:
          passed = true;
          break;
        case TestNodeState.Skipped:
          skippedCount++;
          break;
        case TestNodeState.Failed:
        case TestNodeState.Timeout:
        case TestNodeState.Error:
        case TestNodeState.Cancelled:
          failed = true;
          break;
      }
    }

    activity.SetTag(FilteredCountAttribute, filteredCount);
    activity.SetTag(SkippedCountAttribute, skippedCount);
    TestNodeState testNodeState = failed
      ? TestNodeState.Failed
      : passed
        ? TestNodeState.Passed
        : skippedCount > 0 || (results.Count == 0 && filteredCount > 0)
          ? TestNodeState.Skipped
          : TestNodeState.Passed;
    Complete(activity, testNodeState, exception: null);
  }

  private static Activity? Start(string name)
  {
    return ActivitySource.StartActivity(name, ActivityKind.Internal, ParentContext());
  }

  private static ActivityContext ParentContext()
  {
    Activity? activity = Activity.Current;
    if (activity is not null)
    {
      return activity.Context;
    }

    string? traceparent = Environment.GetEnvironmentVariable("TRACEPARENT");
    if (string.IsNullOrWhiteSpace(traceparent))
    {
      return default;
    }

    string? tracestate = Environment.GetEnvironmentVariable("TRACESTATE");
    if (!ActivityContext.TryParse(traceparent, tracestate, isRemote: true, out ActivityContext activityContext))
    {
      return default;
    }

    if (activityContext.TraceId == default || activityContext.SpanId == default)
    {
      return default;
    }

    return activityContext;
  }

  private static string ClassName(Type type)
  {
    return type.FullName ?? type.Name;
  }

  internal static string? FormatCaseArguments(IReadOnlyList<object?>? parameters)
  {
    if (parameters is null || parameters.Count == 0)
    {
      return null;
    }

    string formatted = TestCaseIdentity.FormatDisplayName("case", parameters);
    if (formatted.Length < 6 || formatted[^1] != ')')
    {
      return Limit(formatted, ArgumentLimit);
    }

    return Limit(formatted[5..^1], ArgumentLimit);
  }

  internal static string OutcomeFor(TestNodeState testNodeState)
  {
    return testNodeState switch
    {
      TestNodeState.Passed => OutcomePassed,
      TestNodeState.Failed => OutcomeFailed,
      TestNodeState.Skipped => OutcomeSkipped,
      TestNodeState.Timeout => OutcomeTimedOut,
      TestNodeState.Error => OutcomeError,
      TestNodeState.Cancelled => OutcomeCancelled,
      _ => testNodeState.ToString().ToLowerInvariant()
    };
  }

  private static bool IsError(TestNodeState testNodeState)
  {
    return testNodeState is TestNodeState.Failed
      or TestNodeState.Timeout
      or TestNodeState.Error
      or TestNodeState.Cancelled;
  }

  private static string StatusDescription(string outcome, Exception? exception)
  {
    string? message = exception?.Message;
    string description = string.IsNullOrEmpty(message) ? outcome : message;
    return Limit(description, StatusLimit);
  }

  private static string Limit(string value, int max)
  {
    if (value.Length <= max)
    {
      return value;
    }

    return string.Concat(value.AsSpan(0, max), "...");
  }
}
