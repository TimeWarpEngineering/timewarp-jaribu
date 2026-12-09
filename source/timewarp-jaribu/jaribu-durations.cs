namespace TimeWarp.Jaribu;

#region Purpose
// Writes one JSON file of executed test-case durations at the end of a run.
#endregion

#region Design
// The file is the local input to dev slow-tests. A span export is not required.
// EnterRun on the outermost scope owns the file. Class depth is an AsyncLocal,
// the same way run depth is, so each flow has its own copy. Only depth 1 is
// recorded. A runner call from inside a test, including one started on another
// thread, does not join the outer file or write one of its own. Those flows
// share the session object, so rows are appended under its lock.
// A skipped case stores outcome skipped and a null duration. JARIBU_DURATIONS=0
// skips the write. JARIBU_DURATIONS_PATH replaces the file. An existing directory,
// or a path that ends with a separator, receives durations-<utc>.json. Otherwise
// the default path is artifacts/jaribu/durations-<utc>.json relative to the process
// working directory. A write failure is traced and does not fail the run.
#endregion

internal static class JaribuDurations
{
  internal const string OptOutVariable = "JARIBU_DURATIONS";
  internal const string PathVariable = "JARIBU_DURATIONS_PATH";
  internal const string DirectoryName = "artifacts/jaribu";

  private static readonly AsyncLocal<Session?> CurrentAsyncLocal = new();
  private static readonly AsyncLocal<int> ClassDepthAsyncLocal = new();

  internal static void BeginOuter()
  {
    if (CurrentAsyncLocal.Value is null)
    {
      CurrentAsyncLocal.Value = new Session();
    }
  }

  internal static void EndOuter()
  {
    Session? session = CurrentAsyncLocal.Value;
    CurrentAsyncLocal.Value = null;
    if (session is null || OptOut())
    {
      return;
    }

    List<Row> records;
    lock (session.Gate)
    {
      if (!session.SawClass)
      {
        return;
      }

      records = [.. session.Records];
    }

    try
    {
      Write(records);
    }
    catch (ArgumentException argumentException)
    {
      TraceWrite(argumentException);
    }
    catch (IOException iOException)
    {
      TraceWrite(iOException);
    }
    catch (NotSupportedException notSupportedException)
    {
      TraceWrite(notSupportedException);
    }
    catch (UnauthorizedAccessException unauthorizedAccessException)
    {
      TraceWrite(unauthorizedAccessException);
    }
  }

  internal static void EnterClass()
  {
    Session session = CurrentAsyncLocal.Value ?? new Session();
    CurrentAsyncLocal.Value = session;
    ClassDepthAsyncLocal.Value++;
    lock (session.Gate)
    {
      session.SawClass = true;
    }
  }

  internal static void ExitClass()
  {
    if (ClassDepthAsyncLocal.Value == 0)
    {
      return;
    }

    ClassDepthAsyncLocal.Value--;
  }

  internal static void Record(
    Type type,
    MethodInfo methodInfo,
    int? caseIndex,
    IReadOnlyList<object?>? parameters,
    TestNodeState testNodeState,
    TimeSpan? duration)
  {
    ArgumentNullException.ThrowIfNull(type);
    ArgumentNullException.ThrowIfNull(methodInfo);
    Session? session = CurrentAsyncLocal.Value;
    if (session is null || ClassDepthAsyncLocal.Value != 1)
    {
      return;
    }

    bool skipped = testNodeState == TestNodeState.Skipped;
    Row row = new(
      type.FullName ?? type.Name,
      methodInfo.Name,
      caseIndex,
      JaribuTelemetry.FormatCaseArguments(parameters),
      JaribuTelemetry.OutcomeFor(testNodeState),
      skipped ? null : duration?.TotalMilliseconds,
      Tags(type, methodInfo));
    lock (session.Gate)
    {
      session.Records.Add(row);
    }
  }

  internal static void Record(
    Type type,
    ReportedTestCase reportedTestCase,
    TestNodeState testNodeState,
    TimeSpan? duration)
  {
    Record(
      type,
      reportedTestCase.Method,
      reportedTestCase.InputOrdinal,
      reportedTestCase.Parameters,
      testNodeState,
      duration);
  }

  private static bool OptOut()
  {
    string? value = Environment.GetEnvironmentVariable(OptOutVariable);
    return value is not null && value.Trim().Equals("0", StringComparison.Ordinal);
  }

  private static void Write(List<Row> rows)
  {
    string path = ResolvePath();
    string? directory = Path.GetDirectoryName(path);
    if (!string.IsNullOrEmpty(directory))
    {
      Directory.CreateDirectory(directory);
    }

    JsonWriterOptions jsonWriterOptions = new()
    {
      Indented = true
    };
    using MemoryStream memoryStream = new();
    using (Utf8JsonWriter utf8JsonWriter = new(memoryStream, jsonWriterOptions))
    {
      utf8JsonWriter.WriteStartObject();
      utf8JsonWriter.WriteStartArray("records");
      foreach (Row row in rows)
      {
        utf8JsonWriter.WriteStartObject();
        utf8JsonWriter.WriteString("class", row.ClassName);
        utf8JsonWriter.WriteString("method", row.Method);
        if (row.CaseIndex is int caseIndex)
        {
          utf8JsonWriter.WriteNumber("caseIndex", caseIndex);
        }
        else
        {
          utf8JsonWriter.WriteNull("caseIndex");
        }

        if (row.Arguments is null)
        {
          utf8JsonWriter.WriteNull("arguments");
        }
        else
        {
          utf8JsonWriter.WriteString("arguments", row.Arguments);
        }

        utf8JsonWriter.WriteString("outcome", row.Outcome);
        if (row.DurationMilliseconds is double milliseconds)
        {
          utf8JsonWriter.WriteNumber("durationMilliseconds", milliseconds);
        }
        else
        {
          utf8JsonWriter.WriteNull("durationMilliseconds");
        }

        utf8JsonWriter.WriteStartArray("tags");
        foreach (string tag in row.Tags)
        {
          utf8JsonWriter.WriteStringValue(tag);
        }

        utf8JsonWriter.WriteEndArray();
        utf8JsonWriter.WriteEndObject();
      }

      utf8JsonWriter.WriteEndArray();
      utf8JsonWriter.WriteEndObject();
    }

    File.WriteAllBytes(path, memoryStream.ToArray());
  }

  private static string ResolvePath()
  {
    string? overridePath = Environment.GetEnvironmentVariable(PathVariable);
    if (!string.IsNullOrWhiteSpace(overridePath))
    {
      if (IsDirectoryOverride(overridePath))
      {
        return UniqueFile(Path.GetFullPath(overridePath));
      }

      return Path.GetFullPath(overridePath);
    }

    return UniqueFile(Path.Combine("artifacts", "jaribu"));
  }

  private static bool IsDirectoryOverride(string overridePath)
  {
    char last = overridePath[^1];
    if (last == Path.DirectorySeparatorChar || last == Path.AltDirectorySeparatorChar)
    {
      return true;
    }

    return Directory.Exists(overridePath);
  }

  private static string UniqueFile(string directory)
  {
    string stamp = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmssfff'Z'", CultureInfo.InvariantCulture);
    string path = Path.Combine(directory, "durations-" + stamp + ".json");
    int suffix = 2;
    while (File.Exists(path))
    {
      path = Path.Combine(
        directory,
        "durations-" + stamp + "-" + suffix.ToString(CultureInfo.InvariantCulture) + ".json");
      suffix++;
    }

    return path;
  }

  private static string[] Tags(Type type, MethodInfo methodInfo)
  {
    List<string> tags = [];
    Add(tags, SafeClassTags(type));
    Add(tags, SafeMethodTags(methodInfo));
    return tags.Count == 0 ? [] : [.. tags];
  }

  private static void Add(List<string> tags, string[] values)
  {
    foreach (string tag in values)
    {
      bool seen = false;
      foreach (string existing in tags)
      {
        if (existing.Equals(tag, StringComparison.Ordinal))
        {
          seen = true;
          break;
        }
      }

      if (!seen)
      {
        tags.Add(tag);
      }
    }
  }

  private static string[] SafeClassTags(Type type)
  {
    TestRunner.ClassMetadata classMetadata = TestRunner.GetClassMetadata(type);
    if (classMetadata.TryReject(out _))
    {
      return [];
    }

    return classMetadata.Tags();
  }

  private static string[] SafeMethodTags(MethodInfo methodInfo)
  {
    TestRunner.MethodMetadata methodMetadata = TestRunner.GetMethodMetadata(methodInfo);
    if (methodMetadata.TryReject(out _))
    {
      return [];
    }

    return methodMetadata.Tags();
  }

  private static void TraceWrite(Exception exception)
  {
    System.Diagnostics.Trace.TraceError(
      "TimeWarp.Jaribu did not write the durations file: {0}",
      exception.Message);
  }

  private sealed class Session
  {
    public object Gate { get; } = new();

    public bool SawClass { get; set; }

    public List<Row> Records { get; } = [];
  }

  private readonly record struct Row(
    string ClassName,
    string Method,
    int? CaseIndex,
    string? Arguments,
    string Outcome,
    double? DurationMilliseconds,
    string[] Tags);
}
