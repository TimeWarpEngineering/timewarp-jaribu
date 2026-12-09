namespace TimeWarp.Jaribu.TestingPlatform;

#region Purpose
// Publishes Jaribu test nodes onto the Microsoft.Testing.Platform message bus.
#endregion

#region Design
// Failed, Timeout, and Error carry both the exception and TestNodeInfo.Message.
// A throwing CleanUp after a failing body keeps the body exception and puts the
// cleanup text only in Message. The explanation argument is what dotnet test shows,
// so dropping Message hides that cleanup failure.
// Cancelled maps to CancelledTestNodeStateProperty. MTP 2.3.3 still has that
// type and counts it toward the failed-test exit code. The type is obsolete
// (MTP0001): the platform text says to throw OperationCanceledException instead.
// Publishing the node is the report. The adapter does not also throw, because
// a throw would add a second Error node.
// Parameter keys use MtpTreeFilter.ParameterKeyPrefix. Parameter text and the
// metadata type name come from MtpNodeMetadata, the same helpers the filter uses.
// TimingProperty uses TestNodeInfo.StartTime and EndTime. A duration alone is
// not enough: the sink does not subtract it from the publish clock.
// Failed, Timeout, and Error with a null exception use one message that says
// the core supplied no exception. That message is the exception text.
// A resolved PDB path is also written onto the current Jaribu span.

// Always publish InProgress on start so skip/fail short-circuits are not
// double-counted as terminal states (start + complete both Skipped → #22).
// MTP0001 marks this property obsolete and prefers a thrown OperationCanceledException.
// The 2.3.3 host still reads the property for the summary and the exit code.
#endregion

internal sealed class MtpSink : ITestResultSink
{
  private readonly IDataProducer DataProducer;
  private readonly IMessageBus MessageBus;
  private readonly SessionUid SessionUid;

  public MtpSink
  (
    IDataProducer dataProducer,
    IMessageBus messageBus,
    SessionUid sessionUid
  )
  {
    ArgumentNullException.ThrowIfNull(dataProducer);
    ArgumentNullException.ThrowIfNull(messageBus);
    DataProducer = dataProducer;
    MessageBus = messageBus;
    SessionUid = sessionUid;
  }

  public Task OnTestDiscoveredAsync(TestNodeInfo node)
  {
    ArgumentNullException.ThrowIfNull(node);
    return PublishNodeAsync(node);
  }

  public Task OnTestStartedAsync(TestNodeInfo node)
  {
    ArgumentNullException.ThrowIfNull(node);
    TestNodeInfo testNodeInfo = node with
    {
      State = TestNodeState.InProgress,
      Duration = null,
      Exception = null,
      Message = null
    };
    return PublishNodeAsync(testNodeInfo);
  }

  public Task OnTestCompletedAsync(TestNodeInfo node)
  {
    ArgumentNullException.ThrowIfNull(node);
    return PublishNodeAsync(node);
  }

  public Task OnRunStartedAsync(string className, string? filterTag = null)
  {
    ArgumentNullException.ThrowIfNull(className);
    return Task.CompletedTask;
  }

  public Task OnRunCompletedAsync(TestRunStats stats, IReadOnlyList<TestNodeInfo> results)
  {
    ArgumentNullException.ThrowIfNull(stats);
    ArgumentNullException.ThrowIfNull(results);
    return Task.CompletedTask;
  }

  private async Task PublishNodeAsync(TestNodeInfo testNodeInfo)
  {
    TestNodeStateProperty testNodeStateProperty = MapStateToProperty(testNodeInfo);
    PropertyBag propertyBag = new(testNodeStateProperty);

    if (testNodeInfo.StartTime is DateTimeOffset startTime &&
        testNodeInfo.EndTime is DateTimeOffset endTime &&
        testNodeInfo.Duration is TimeSpan duration)
    {
      propertyBag.Add(new TimingProperty(new TimingInfo(startTime, endTime, duration)));
    }

    if (testNodeInfo.Method is MethodInfo methodInfo)
    {
      propertyBag.Add(CreateMethodIdentifier(methodInfo));
      TestFileLocationProperty? testFileLocationProperty = MethodSourceLocation.TryCreate(methodInfo);
      if (testFileLocationProperty is not null)
      {
        propertyBag.Add(testFileLocationProperty);
        JaribuTelemetry.SetSourceFile(testFileLocationProperty.FilePath);
      }
    }

    if (testNodeInfo.Tautology is TautologyFinding tautologyFinding)
    {
      AddTautology(propertyBag, tautologyFinding);
    }

    if (testNodeInfo.Parameters is { Count: > 0 } parameters)
    {
      for (int index = 0; index < parameters.Count; index++)
      {
        string key = string.Concat(
          MtpTreeFilter.ParameterKeyPrefix,
          index.ToString(CultureInfo.InvariantCulture));
        propertyBag.Add(new TestMetadataProperty(key, MtpNodeMetadata.FormatParameter(parameters[index])));
      }
    }

    await MessageBus.PublishAsync
    (
      DataProducer,
      new TestNodeUpdateMessage
      (
        sessionUid: SessionUid,
        testNode: new TestNode
        {
          Uid = new TestNodeUid(testNodeInfo.Uid),
          DisplayName = testNodeInfo.DisplayName,
          Properties = propertyBag
        }
      )
    ).ConfigureAwait(false);
  }

  private static void AddTautology(PropertyBag propertyBag, TautologyFinding tautologyFinding)
  {
    propertyBag.Add(new TestMetadataProperty("jaribu.tautology.covered", tautologyFinding.Covered.ToString(CultureInfo.InvariantCulture)));
    propertyBag.Add(new TestMetadataProperty("jaribu.tautology.proven", tautologyFinding.Proven.ToString(CultureInfo.InvariantCulture)));
    propertyBag.Add(new TestMetadataProperty(
      "jaribu.tautology.seconds",
      tautologyFinding.Seconds.ToString("F3", CultureInfo.InvariantCulture)));
    propertyBag.Add(new TestMetadataProperty(
      "jaribu.tautology.killsPerSecond",
      tautologyFinding.KillsPerSecond.ToString("F2", CultureInfo.InvariantCulture)));
    propertyBag.Add(new TestMetadataProperty("jaribu.tautology.rule", tautologyFinding.Rule));
    propertyBag.Add(new TestMetadataProperty("jaribu.tautology.reason", tautologyFinding.Reason));
    propertyBag.Add(new TestMetadataProperty("jaribu.tautology.location", tautologyFinding.Location));
  }

  private static TestNodeStateProperty MapStateToProperty(TestNodeInfo testNodeInfo)
    => testNodeInfo.State switch
    {
      TestNodeState.Discovered => DiscoveredTestNodeStateProperty.CachedInstance,
      TestNodeState.InProgress => InProgressTestNodeStateProperty.CachedInstance,
      TestNodeState.Passed => PassedTestNodeStateProperty.CachedInstance,
      TestNodeState.Skipped => new SkippedTestNodeStateProperty(testNodeInfo.Message),
      TestNodeState.Failed => new FailedTestNodeStateProperty
      (
        testNodeInfo.Exception ?? MissingFailureException(testNodeInfo),
        testNodeInfo.Message
      ),
      TestNodeState.Timeout => new TimeoutTestNodeStateProperty
      (
        testNodeInfo.Exception ?? MissingFailureException(testNodeInfo),
        testNodeInfo.Message
      ),
      TestNodeState.Error => new ErrorTestNodeStateProperty
      (
        testNodeInfo.Exception ?? MissingFailureException(testNodeInfo),
        testNodeInfo.Message
      ),
      TestNodeState.Cancelled => CancelledProperty(testNodeInfo),
      _ => new ErrorTestNodeStateProperty
      (
        new InvalidOperationException($"Unknown test state: {testNodeInfo.State}")
      )
    };

#pragma warning disable MTP0001 // Publishing Cancelled is the report. A throw would add a second Error node.
  private static InvalidOperationException MissingFailureException(TestNodeInfo testNodeInfo)
  {
    string detail = string.IsNullOrWhiteSpace(testNodeInfo.Message)
      ? $"Jaribu reported {testNodeInfo.State} for '{testNodeInfo.Uid}' and supplied no exception."
      : $"Jaribu reported {testNodeInfo.State} for '{testNodeInfo.Uid}' and supplied no exception. {testNodeInfo.Message}";
    return new InvalidOperationException(detail);
  }

  private static CancelledTestNodeStateProperty CancelledProperty(TestNodeInfo testNodeInfo)
  {
    return new CancelledTestNodeStateProperty(
      testNodeInfo.Exception ?? new OperationCanceledException(
        testNodeInfo.Message ?? $"Jaribu reported Cancelled for '{testNodeInfo.Uid}' and supplied no exception."),
      testNodeInfo.Message);
  }
#pragma warning restore MTP0001

  private static TestMethodIdentifierProperty CreateMethodIdentifier(MethodInfo methodInfo)
  {
    Type? declaringType = methodInfo.DeclaringType;
    string assemblyFullName = declaringType?.Assembly.FullName
      ?? methodInfo.Module.Assembly.FullName
      ?? string.Empty;
    string namespaceName = declaringType?.Namespace ?? string.Empty;
    string typeName = declaringType is null ? string.Empty : MtpNodeMetadata.MetadataTypeName(declaringType);
    ParameterInfo[] parameters = methodInfo.GetParameters();
    string[] parameterTypeFullNames = new string[parameters.Length];
    for (int index = 0; index < parameters.Length; index++)
    {
      Type parameterType = parameters[index].ParameterType;
      parameterTypeFullNames[index] = parameterType.FullName ?? parameterType.Name;
    }

    string returnTypeFullName = methodInfo.ReturnType.FullName ?? methodInfo.ReturnType.Name;
    return new TestMethodIdentifierProperty(
      assemblyFullName,
      namespaceName,
      typeName,
      methodInfo.Name,
      methodInfo.GetGenericArguments().Length,
      parameterTypeFullNames,
      returnTypeFullName);
  }
}
