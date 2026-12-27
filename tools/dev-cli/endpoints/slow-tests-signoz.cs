#region Purpose
// Builds and reads the SigNoz query behind dev slow-tests --signoz.
#endregion

#region Design
// SIGNOZ_API_KEY matches ganda. SIGNOZ_URL supplies the base URL for POST /api/v5/query_range.
// Both scalar queries filter TimeWarp.Jaribu jaribu.test spans by resource.jaribu.repository.name.
// SigNoz reuses names and group index zero, so read aggregates by columnType and aggregationIndex.
// A ranks count, p50, p95 and max by p50, then p95 and identity to discount one-off stalls.
// A null scalar data field means zero rows. Validate its columns before skipping it.
// B ignores --outcome. Failure rate is blank when --outcome is set. This type does not open a socket.
#endregion

namespace DevCli.Commands;

using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

internal static class SignozSlowTests
{
  internal const string UrlVariable = "SIGNOZ_URL";
  internal const string KeyVariable = "SIGNOZ_API_KEY";
  internal const string ServiceName = "TimeWarp.Jaribu";
  internal const int QueryLimit = 1000;

  internal static string? RequirementMessage(string? url, string? key)
  {
    bool missingUrl = string.IsNullOrWhiteSpace(url);
    bool missingKey = string.IsNullOrWhiteSpace(key);
    if (!missingUrl && !missingKey)
    {
      return null;
    }

    if (missingUrl && missingKey)
    {
      return "Set SIGNOZ_URL and SIGNOZ_API_KEY.";
    }

    return missingUrl ? "Set SIGNOZ_URL." : "Set SIGNOZ_API_KEY.";
  }

  internal static bool TryParseSince(string? text, out TimeSpan window, out string? error)
  {
    string value = string.IsNullOrWhiteSpace(text) ? "7d" : text.Trim();
    if (value.Length < 2 ||
        !int.TryParse(value[..^1], NumberStyles.None, CultureInfo.InvariantCulture, out int count) ||
        count < 1)
    {
      window = default;
      error = "slow-tests --since expects a window such as 7d, 24h, 30m, or 45s.";
      return false;
    }

    window = char.ToLowerInvariant(value[^1]) switch
    {
      'd' => TimeSpan.FromDays(count),
      'h' => TimeSpan.FromHours(count),
      'm' => TimeSpan.FromMinutes(count),
      's' => TimeSpan.FromSeconds(count),
      _ => default
    };
    if (window == default)
    {
      error = "slow-tests --since expects a window such as 7d, 24h, 30m, or 45s.";
      return false;
    }

    error = null;
    return true;
  }

  internal static string Endpoint(string url)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(url);
    string trimmed = url.Trim().TrimEnd('/');
    if (trimmed.EndsWith("/api/v5/query_range", StringComparison.OrdinalIgnoreCase))
    {
      return trimmed;
    }

    return trimmed + "/api/v5/query_range";
  }

  internal static string BuildRequestJson(long startMs, long endMs, string? outcome, string repository)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(repository);
    string escaped = repository.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("'", "\\'", StringComparison.Ordinal);
    string filter = "service.name = '" + ServiceName + "' AND name CONTAINS 'jaribu.test'"
      + " AND resource.jaribu.repository.name = '" + escaped + "'";
    string durations = filter;
    if (outcome is not null)
    {
      durations += " AND jaribu.test.outcome = '" + outcome + "'";
    }

    string failures = filter + " AND jaribu.test.outcome IN ('failed', 'timed_out', 'error', 'cancelled')";
    using MemoryStream memoryStream = new();
    JsonWriterOptions jsonWriterOptions = new()
    {
      Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
    using (Utf8JsonWriter utf8JsonWriter = new(memoryStream, jsonWriterOptions))
    {
      utf8JsonWriter.WriteStartObject();
      utf8JsonWriter.WriteNumber("start", startMs);
      utf8JsonWriter.WriteNumber("end", endMs);
      utf8JsonWriter.WriteString("requestType", "scalar");
      utf8JsonWriter.WriteStartObject("variables");
      utf8JsonWriter.WriteEndObject();
      utf8JsonWriter.WriteStartObject("compositeQuery");
      utf8JsonWriter.WriteStartArray("queries");
      WriteQuery(utf8JsonWriter, "A", durations, true);
      WriteQuery(utf8JsonWriter, "B", failures, false);
      utf8JsonWriter.WriteEndArray();
      utf8JsonWriter.WriteEndObject();
      utf8JsonWriter.WriteEndObject();
    }

    return Encoding.UTF8.GetString(memoryStream.ToArray());
  }

  internal static IReadOnlyList<SignozGroup> ParseResponse(string json)
  {
    ArgumentException.ThrowIfNullOrEmpty(json);
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    JsonElement results = FindResults(jsonDocument.RootElement);
    Dictionary<string, MutableGroup> groups = [];
    foreach (JsonElement result in results.EnumerateArray())
    {
      string query = result.TryGetProperty("queryName", out JsonElement name) && name.ValueKind == JsonValueKind.String
        ? name.GetString() ?? string.Empty
        : string.Empty;
      if (!result.TryGetProperty("columns", out JsonElement columns) ||
          columns.ValueKind != JsonValueKind.Array ||
          !result.TryGetProperty("data", out JsonElement data) ||
          data.ValueKind is not (JsonValueKind.Array or JsonValueKind.Null))
      {
        throw new InvalidOperationException($"SigNoz query {query} is missing columns or data.");
      }

      int classColumn = Column(columns, "jaribu.test.class");
      int methodColumn = Column(columns, "jaribu.test.method");
      int caseColumn = Column(columns, "jaribu.test.case.index");
      int count = Column(columns, null, 0);
      int p50 = query == "B" ? -1 : Column(columns, null, 1);
      int p95 = query == "B" ? -1 : Column(columns, null, 2);
      int max = query == "B" ? -1 : Column(columns, null, 3);
      if (data.ValueKind == JsonValueKind.Null)
      {
        continue;
      }

      foreach (JsonElement row in data.EnumerateArray())
      {
        if (row.ValueKind != JsonValueKind.Array || row.GetArrayLength() < columns.GetArrayLength())
        {
          throw new InvalidOperationException($"SigNoz query {query} has an incomplete row.");
        }

        string className = Cell(row[classColumn]);
        string method = Cell(row[methodColumn]);
        int? caseIndex = CaseIndex(row[caseColumn]);
        string key = className + "\n" + method + "\n" + caseIndex?.ToString(CultureInfo.InvariantCulture);
        if (!groups.TryGetValue(key, out MutableGroup? mutableGroup))
        {
          mutableGroup = new MutableGroup(className, method, caseIndex);
          groups.Add(key, mutableGroup);
        }

        if (query == "B")
        {
          mutableGroup.Failures = Number(row[count]);
          continue;
        }

        mutableGroup.Count = (long)Number(row[count]);
        mutableGroup.P50Milliseconds = NanosToMilliseconds(Number(row[p50]));
        mutableGroup.P95Milliseconds = NanosToMilliseconds(Number(row[p95]));
        mutableGroup.MaxMilliseconds = NanosToMilliseconds(Number(row[max]));
      }
    }

    List<SignozGroup> ranked = [];
    foreach (MutableGroup mutableGroup in groups.Values)
    {
      if (mutableGroup.Count <= 0)
      {
        continue;
      }

      double rate = mutableGroup.Failures / (double)mutableGroup.Count;
      ranked.Add(
        new SignozGroup(
          mutableGroup.ClassName,
          mutableGroup.Method,
          mutableGroup.CaseIndex,
          mutableGroup.Count,
          mutableGroup.P50Milliseconds,
          mutableGroup.P95Milliseconds,
          mutableGroup.MaxMilliseconds,
          rate));
    }

    ranked.Sort(static (leftSignozGroup, rightSignozGroup) =>
    {
      int p50 = rightSignozGroup.P50Milliseconds.CompareTo(leftSignozGroup.P50Milliseconds);
      if (p50 != 0)
      {
        return p50;
      }

      int p95 = rightSignozGroup.P95Milliseconds.CompareTo(leftSignozGroup.P95Milliseconds);
      if (p95 != 0)
      {
        return p95;
      }

      int className = string.CompareOrdinal(leftSignozGroup.ClassName, rightSignozGroup.ClassName);
      if (className != 0)
      {
        return className;
      }

      int method = string.CompareOrdinal(leftSignozGroup.Method, rightSignozGroup.Method);
      return method != 0 ? method : Nullable.Compare(leftSignozGroup.CaseIndex, rightSignozGroup.CaseIndex);
    });
    return ranked;
  }

  internal static string Format(
    IReadOnlyList<SignozGroup> groups,
    int top,
    bool markdown,
    string window,
    bool showFailureRate)
  {
    ArgumentNullException.ThrowIfNull(groups);
    ArgumentOutOfRangeException.ThrowIfLessThan(top, 1);

    int shown = Math.Min(top, groups.Count);
    StringBuilder stringBuilder = new();
    stringBuilder.Append("Source: SigNoz ").Append(ServiceName).Append(" jaribu.test since ").AppendLine(window);
    stringBuilder
      .Append("Showing ")
      .Append(shown.ToString(CultureInfo.InvariantCulture))
      .Append(" of ")
      .Append(groups.Count.ToString(CultureInfo.InvariantCulture))
      .AppendLine(" groups by p50.");
    if (!showFailureRate)
    {
      stringBuilder.AppendLine("Failure rate is blank because --outcome filters the group count.");
    }

    if (markdown)
    {
      stringBuilder.AppendLine("| Class | Method | Case | Count | p50 ms | p95 ms | Max ms | Failure rate |");
      stringBuilder.AppendLine("| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |");
    }
    else
    {
      stringBuilder.AppendLine("Class  Method  Case  Count  p50 ms  p95 ms  Max ms  Failure rate");
    }

    for (int index = 0; index < shown; index++)
    {
      SignozGroup signozGroup = groups[index];
      string rate = showFailureRate
        ? (signozGroup.FailureRate * 100).ToString("0.0", CultureInfo.InvariantCulture) + "%" : string.Empty;
      string caseText = signozGroup.CaseIndex is int caseIndex
        ? caseIndex.ToString(CultureInfo.InvariantCulture)
        : string.Empty;
      if (markdown)
      {
        stringBuilder
          .Append("| ")
          .Append(signozGroup.ClassName)
          .Append(" | ")
          .Append(signozGroup.Method)
          .Append(" | ")
          .Append(caseText)
          .Append(" | ")
          .Append(signozGroup.Count.ToString(CultureInfo.InvariantCulture))
          .Append(" | ")
          .Append(signozGroup.P50Milliseconds.ToString("0.0", CultureInfo.InvariantCulture))
          .Append(" | ")
          .Append(signozGroup.P95Milliseconds.ToString("0.0", CultureInfo.InvariantCulture))
          .Append(" | ")
          .Append(signozGroup.MaxMilliseconds.ToString("0.0", CultureInfo.InvariantCulture))
          .Append(" | ")
          .Append(rate)
          .AppendLine(" |");
      }
      else
      {
        stringBuilder
          .Append(signozGroup.ClassName)
          .Append("  ")
          .Append(signozGroup.Method)
          .Append("  ")
          .Append(caseText)
          .Append("  ")
          .Append(signozGroup.Count.ToString(CultureInfo.InvariantCulture))
          .Append("  ")
          .Append(signozGroup.P50Milliseconds.ToString("0.0", CultureInfo.InvariantCulture))
          .Append("  ")
          .Append(signozGroup.P95Milliseconds.ToString("0.0", CultureInfo.InvariantCulture))
          .Append("  ")
          .Append(signozGroup.MaxMilliseconds.ToString("0.0", CultureInfo.InvariantCulture))
          .Append("  ")
          .AppendLine(rate);
      }
    }

    return stringBuilder.ToString();
  }

  private static void WriteQuery(Utf8JsonWriter utf8JsonWriter, string name, string filter, bool durations)
  {
    utf8JsonWriter.WriteStartObject();
    utf8JsonWriter.WriteString("type", "builder_query");
    utf8JsonWriter.WriteStartObject("spec");
    utf8JsonWriter.WriteString("name", name);
    utf8JsonWriter.WriteString("signal", "traces");
    utf8JsonWriter.WriteBoolean("disabled", false);
    utf8JsonWriter.WriteStartArray("aggregations");
    if (durations)
    {
      WriteAggregation(utf8JsonWriter, "count()", "count");
      WriteAggregation(utf8JsonWriter, "p50(durationNano)", "p50");
      WriteAggregation(utf8JsonWriter, "p95(durationNano)", "p95");
      WriteAggregation(utf8JsonWriter, "max(durationNano)", "max");
    }
    else
    {
      WriteAggregation(utf8JsonWriter, "count()", "failures");
    }

    utf8JsonWriter.WriteEndArray();
    utf8JsonWriter.WriteStartObject("filter");
    utf8JsonWriter.WriteString("expression", filter);
    utf8JsonWriter.WriteEndObject();
    utf8JsonWriter.WriteStartArray("groupBy");
    WriteGroup(utf8JsonWriter, "jaribu.test.class", "string");
    WriteGroup(utf8JsonWriter, "jaribu.test.method", "string");
    WriteGroup(utf8JsonWriter, "jaribu.test.case.index", "int64");
    utf8JsonWriter.WriteEndArray();
    utf8JsonWriter.WriteStartArray("order");
    utf8JsonWriter.WriteStartObject();
    utf8JsonWriter.WriteStartObject("key");
    utf8JsonWriter.WriteString("name", durations ? "p50" : "failures");
    utf8JsonWriter.WriteEndObject();
    utf8JsonWriter.WriteString("direction", "desc");
    utf8JsonWriter.WriteEndObject();
    utf8JsonWriter.WriteEndArray();
    utf8JsonWriter.WriteNumber("limit", QueryLimit);
    utf8JsonWriter.WriteEndObject();
    utf8JsonWriter.WriteEndObject();
  }

  private static void WriteAggregation(Utf8JsonWriter utf8JsonWriter, string expression, string alias)
  {
    utf8JsonWriter.WriteStartObject();
    utf8JsonWriter.WriteString("expression", expression);
    utf8JsonWriter.WriteString("alias", alias);
    utf8JsonWriter.WriteEndObject();
  }

  private static void WriteGroup(Utf8JsonWriter utf8JsonWriter, string name, string dataType)
  {
    utf8JsonWriter.WriteStartObject();
    utf8JsonWriter.WriteString("name", name);
    utf8JsonWriter.WriteString("fieldContext", "attribute");
    utf8JsonWriter.WriteString("fieldDataType", dataType);
    utf8JsonWriter.WriteEndObject();
  }

  private static JsonElement FindResults(JsonElement root)
  {
    if (root.TryGetProperty("data", out JsonElement data))
    {
      if (data.TryGetProperty("data", out JsonElement inner) &&
          inner.TryGetProperty("results", out JsonElement nested) &&
          nested.ValueKind == JsonValueKind.Array)
      {
        return nested;
      }

      if (data.TryGetProperty("results", out JsonElement direct) && direct.ValueKind == JsonValueKind.Array)
      {
        return direct;
      }
    }

    throw new InvalidOperationException("SigNoz response has no results array.");
  }

  private static int Column(JsonElement columns, string? groupName, int aggregationIndex = 0)
  {
    for (int index = 0; index < columns.GetArrayLength(); index++)
    {
      JsonElement column = columns[index];
      if (!column.TryGetProperty("columnType", out JsonElement type))
      {
        continue;
      }

      if (groupName is null
        ? type.ValueEquals("aggregation") && column.TryGetProperty("aggregationIndex", out JsonElement position)
          && position.TryGetInt32(out int number) && number == aggregationIndex
        : type.ValueEquals("group") && column.TryGetProperty("name", out JsonElement name) && name.ValueEquals(groupName))
      {
        return index;
      }
    }

    string expected = groupName ?? $"aggregation {aggregationIndex}";
    throw new InvalidOperationException($"SigNoz response is missing column {expected}.");
  }

  private static string Cell(JsonElement value)
  {
    return value.ValueKind switch
    {
      JsonValueKind.String => value.GetString() ?? string.Empty,
      JsonValueKind.Number => value.GetRawText(),
      JsonValueKind.Null => string.Empty,
      _ => string.Empty
    };
  }

  private static int? CaseIndex(JsonElement value)
  {
    if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number))
    {
      return number;
    }

    if (value.ValueKind == JsonValueKind.String &&
        int.TryParse(value.GetString(), NumberStyles.None, CultureInfo.InvariantCulture, out int parsed))
    {
      return parsed;
    }

    return null;
  }

  private static double Number(JsonElement value)
  {
    if (value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out double number))
    {
      return number;
    }

    if (value.ValueKind == JsonValueKind.String &&
        double.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
    {
      return parsed;
    }

    return 0;
  }

  private static double NanosToMilliseconds(double nanos)
  {
    return nanos / 1_000_000d;
  }

  private sealed class MutableGroup(string className, string method, int? caseIndex)
  {
    public string ClassName { get; } = className;

    public string Method { get; } = method;

    public int? CaseIndex { get; } = caseIndex;

    public long Count { get; set; }

    public double Failures { get; set; }

    public double P50Milliseconds { get; set; }

    public double P95Milliseconds { get; set; }

    public double MaxMilliseconds { get; set; }
  }
}

internal readonly record struct SignozGroup(
  string ClassName,
  string Method,
  int? CaseIndex,
  long Count,
  double P50Milliseconds,
  double P95Milliseconds,
  double MaxMilliseconds,
  double FailureRate);
