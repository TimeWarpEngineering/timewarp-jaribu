namespace TimeWarp.Jaribu.TestingPlatform;

#region Purpose
// Bridges Jaribu discovery and execution to Microsoft.Testing.Platform.
#endregion

#region Design
// ExecuteRequestAsync copies RegisteredTestClasses before the loop.
// A class may call ClearRegisteredTests or RegisterTests while it runs.
// Enumerating the live list throws Collection was modified and drops every
// later class. RunAllTestsCore uses the same snapshot.
// DiscoverTestExecutionRequest and RunTestExecutionRequest are the only
// requests that select or run cases. Any other request type throws, and the
// handler publishes an error node for that failure and then returns. The Error
// node is the report. Rethrowing would also crash the framework. A throw from
// the publish is an AggregateException that keeps the original exception and
// the publish failure.
// Tree and uid filters go
// through MtpTreeFilter; a filter this adapter does not recognize throws too.
//
// context.CancellationToken is passed into the class run and into session
// close. A fired token stops the class loop. Cooperative cancellation is not
// republished as an Error node.
// CreateTestSessionAsync keeps the clear epoch BeginTestSession returns.
// CloseTestSessionAsync ends that epoch. A clear since the begin makes the
// close return without a session failure. A close with no stored epoch uses
// the parameterless end, which throws when no host session is active.
// The outermost close clears MethodSourceLocation caches after that attempt,
// including when dispose fails, so a long-lived host drops PDB maps.
// The adapter passes the raw --filter-tag argument, or null when that option
// is unset, into DiscoverTestCases and RunTestsAsync as filterTags. --exclude-tag
// is the same for excludeTags. A set list is explicit, so that side does not also
// read the environment. An unset option passes null and the outer run reads
// JARIBU_FILTER_TAG or JARIBU_EXCLUDE_TAG. Core trims each argument. A class or
// method whose tags exist and none match is one method-level node.
// Discovery lists that node. The run reports it as Skipped. Uid-list
// equality stays in MtpTreeFilter. This assembly does not call core internals.
// The skipped-node message is the property dotnet test and the IDE show.
// TestTag on the tree-filter bag stays the property an IDE filter already matches.
// A run request holds JaribuTelemetry.BeginRun across the class loop.
// The scope disposes in the request finally, so the exporter flushes once.
// --strict-signatures and --allow-empty are passed to RunTestsAsync.
// Signature warnings go to the output device when the class produced nodes,
// or when the MTP filter is NopFilter and no method filter is set.
// A uid or tree filter passes a case predicate, so an empty class that was
// not selected does not emit NoTests. The same predicate omits strict
// near-miss Error nodes when that class produced no selected nodes. The
// warning display already hides that class.
// The dotnet test pipe replaces the terminal device. Protocol 1.3.0 and
// later forward WarningMessageOutputDeviceData. SDK 10.0.403 speaks only
// 1.0.0 and drops that message, so a passing run would hide the near-miss.
// HostDropsOutputDeviceWarnings reads ProxyOutputDevice.OriginalOutputDevice,
// DotnetTestPassthroughOutputDevice, and
// IPushOnlyProtocol.IsDisplayMessageForwardingSupported.
// An unresolved IPushOnlyProtocol counts as a host that drops the warning.
// An exception that escapes the request publishes one Error node and then returns.
// That node's uid is Jaribu.Error.{ExceptionType.FullName}. One request publishes
// at most one such node, so the exception type is enough to keep the uid stable.
// When the host drops it, and strict mode did not already publish an Error,
// the same text is published as a skipped node. That is the line the SDK 10
// reporter prints. A host that forwards the warning does not get the node.

// Snapshot so RegisterTests / ClearRegisteredTests during a class cannot tear the list.
// Same helper and the same arguments as the run below, so the listed
// nodes are the nodes the run will produce.
// Selection filters omit methods (no Skipped nodes). Tag filter keeps Skipped semantics.
// MTP uid/tree filters select reported cases, including individual [Input] rows.
// NopFilter stays null so a full run still fails an empty class.
// Strict mode already published an Error for this method.
// The in-flight node is already Cancelled. Do not publish a synthetic Error.
// GetOutputDevice returns a proxy. The pipe host sits on OriginalOutputDevice.
#endregion

internal sealed class JaribuTestFramework : ITestFramework, IDataProducer, IOutputDeviceDataProducer
{
  private readonly IExtension Extension;
  private readonly IServiceProvider ServiceProvider;
  private readonly Lock Lock = new();
  private readonly Stack<long> SessionClearEpochs = new();

  public JaribuTestFramework
  (
    IExtension extension,
    IServiceProvider serviceProvider
  )
  {
    Extension = extension;
    ServiceProvider = serviceProvider;
  }

  public string Uid => Extension.Uid;
  public string Version => Extension.Version;
  public string DisplayName => Extension.DisplayName;
  public string Description => Extension.Description;

  public Type[] DataTypesProduced =>
  [
    typeof(TestNodeUpdateMessage)
  ];

  public Task<bool> IsEnabledAsync() => Extension.IsEnabledAsync();

  public Task<CreateTestSessionResult> CreateTestSessionAsync(CreateTestSessionContext context)
  {
    if (context.CancellationToken.IsCancellationRequested)
    {
      return Task.FromResult(new CreateTestSessionResult
      {
        IsSuccess = false,
        ErrorMessage = "Test session creation was cancelled."
      });
    }

    long clearEpoch = TestRunner.BeginTestSession();
    lock (Lock)
    {
      SessionClearEpochs.Push(clearEpoch);
    }

    return Task.FromResult(new CreateTestSessionResult { IsSuccess = true });
  }

  public async Task<CloseTestSessionResult> CloseTestSessionAsync(CloseTestSessionContext context)
  {
    bool clearLocations = false;
    try
    {
      long? clearEpoch;
      lock (Lock)
      {
        clearEpoch = SessionClearEpochs.Count == 0
          ? null
          : SessionClearEpochs.Pop();
        clearLocations = SessionClearEpochs.Count == 0;
      }

      if (clearEpoch is long epoch)
      {
        await TestRunner.EndTestSessionAsync(epoch, context.CancellationToken).ConfigureAwait(false);
      }
      else
      {
        await TestRunner.EndTestSessionAsync(context.CancellationToken).ConfigureAwait(false);
      }

      if (context.CancellationToken.IsCancellationRequested)
      {
        return new CloseTestSessionResult
        {
          IsSuccess = false,
          ErrorMessage = "Test session close was cancelled."
        };
      }

      return new CloseTestSessionResult { IsSuccess = true };
    }
    catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
    {
      return new CloseTestSessionResult
      {
        IsSuccess = false,
        ErrorMessage = "Test session close was cancelled."
      };
    }
#pragma warning disable CA1031 // Host boundary: any dispose failure must become IsSuccess=false
    catch (Exception exception)
#pragma warning restore CA1031
    {
      return new CloseTestSessionResult
      {
        IsSuccess = false,
        ErrorMessage = $"Session fixture dispose failed: {exception.Message}"
      };
    }
    finally
    {
      if (clearLocations)
      {
        MethodSourceLocation.Clear();
      }
    }
  }

  public async Task ExecuteRequestAsync(ExecuteRequestContext context)
  {
    IDisposable? disposable = null;
    try
    {
      bool isDiscovery;
      ITestExecutionFilter testExecutionFilter;
      switch (context.Request)
      {
        case DiscoverTestExecutionRequest discoverTestExecutionRequest:
          isDiscovery = true;
          testExecutionFilter = discoverTestExecutionRequest.Filter;
          break;
        case RunTestExecutionRequest runTestExecutionRequest:
          isDiscovery = false;
          testExecutionFilter = runTestExecutionRequest.Filter;
          break;
        default:
          throw new NotSupportedException(
            $"Unsupported MTP request type '{context.Request.GetType().FullName}'.");
      }

      MtpSink mtpSink = new(this, context.MessageBus, context.Request.Session.SessionUid);

      ICommandLineOptions commandLineOptions = ServiceProvider.GetCommandLineOptions();
      string[]? filterTags = GetOptionArguments(commandLineOptions, JaribuCommandLineOptionsProvider.FilterTagOption);
      string[]? excludeTags = GetOptionArguments(commandLineOptions, JaribuCommandLineOptionsProvider.ExcludeTagOption);
      string? filterClass = GetOptionArgument(commandLineOptions, JaribuCommandLineOptionsProvider.FilterClassOption);
      string? filterMethod = GetOptionArgument(commandLineOptions, JaribuCommandLineOptionsProvider.FilterMethodOption);
      bool strictSignatures = commandLineOptions.IsOptionSet(JaribuCommandLineOptionsProvider.StrictSignaturesOption);
      bool allowEmpty = commandLineOptions.IsOptionSet(JaribuCommandLineOptionsProvider.AllowEmptyOption);
      TautologyOptions resolvedTautologyOptions = TautologyOptions.Resolve();
      TautologyOptions currentTautologyOptions = resolvedTautologyOptions with
      {
        CollectCoverage = resolvedTautologyOptions.CollectCoverage ||
          commandLineOptions.IsOptionSet(JaribuCommandLineOptionsProvider.PerTestCoverageOption),
        Prove = resolvedTautologyOptions.Prove ||
          commandLineOptions.IsOptionSet(JaribuCommandLineOptionsProvider.ProveOption),
        Strict = resolvedTautologyOptions.Strict ||
          commandLineOptions.IsOptionSet(JaribuCommandLineOptionsProvider.StrictTautologyOption),
        RequireClaims = resolvedTautologyOptions.RequireClaims ||
          commandLineOptions.IsOptionSet(JaribuCommandLineOptionsProvider.RequireClaimsOption)
      };
      currentTautologyOptions = currentTautologyOptions.Normalize();
      List<TautologyFinding> tautologyFindings = [];
      IOutputDevice outputDevice = ServiceProvider.GetOutputDevice();
      bool hostDropsWarnings = HostDropsOutputDeviceWarnings(outputDevice);

      Type[] registeredClasses = [.. TestRunner.RegisteredTestClasses];
      CancellationToken cancellationToken = context.CancellationToken;
      if (!isDiscovery)
      {
        disposable = JaribuTelemetry.BeginRun();
      }

      foreach (Type type in registeredClasses)
      {
        if (cancellationToken.IsCancellationRequested)
        {
          break;
        }

        if (filterClass is not null &&
            type.FullName?.Contains(filterClass, StringComparison.OrdinalIgnoreCase) != true)
        {
          continue;
        }

        if (isDiscovery)
        {
          Func<ReportedTestCase, bool>? discoveryPredicate = testExecutionFilter is NopFilter
            ? null
            : reportedTestCase => MtpTreeFilter.Matches(type, reportedTestCase, testExecutionFilter);
          foreach (ReportedTestCase reportedTestCase in TestRunner.DiscoverTestCases(
            type,
            filterTag: null,
            methodNameContains: filterMethod,
            casePredicate: discoveryPredicate,
            filterTags: filterTags,
            excludeTags: excludeTags))
          {
            if (cancellationToken.IsCancellationRequested)
            {
              break;
            }

            TestNodeInfo testNodeInfo = new
            (
              Uid: reportedTestCase.Uid,
              DisplayName: reportedTestCase.DisplayName,
              State: TestNodeState.Discovered,
              Parameters: reportedTestCase.Parameters,
              Method: reportedTestCase.Method
            );
            await mtpSink.OnTestDiscoveredAsync(testNodeInfo).ConfigureAwait(false);
          }
        }
        else
        {
          Func<ReportedTestCase, bool>? casePredicate = testExecutionFilter is NopFilter
            ? null
            : reportedTestCase => MtpTreeFilter.Matches(type, reportedTestCase, testExecutionFilter);
          bool selectionFilter = casePredicate is not null || filterMethod is not null;
          TestRunStats testRunStats = await TestRunner.RunTestsAsync(
            type,
            mtpSink,
            filterTag: null,
            methodNameContains: filterMethod,
            casePredicate: casePredicate,
            strictSignatures: strictSignatures,
            allowEmpty: allowEmpty,
            cancellationToken: cancellationToken,
            tautology: currentTautologyOptions,
            filterTags: filterTags,
            excludeTags: excludeTags
          ).ConfigureAwait(false);
          tautologyFindings.AddRange(testRunStats.TautologyFindings);
          if (testRunStats.SignatureWarnings.Count > 0 && (!selectionFilter || testRunStats.TotalTests > 0))
          {
            for (int index = 0; index < testRunStats.SignatureWarnings.Count; index++)
            {
              string warning = testRunStats.SignatureWarnings[index];
              await outputDevice.DisplayAsync(
                this,
                new WarningMessageOutputDeviceData(warning),
                cancellationToken).ConfigureAwait(false);

              if (hostDropsWarnings && !strictSignatures)
              {
                string owner = type.FullName ?? type.Name;
                string indexText = index.ToString(CultureInfo.InvariantCulture);
                await mtpSink.OnTestCompletedAsync(new TestNodeInfo(
                  Uid: $"{owner}#signature-warning-{indexText}",
                  DisplayName: WarningDisplayName(warning),
                  State: TestNodeState.Skipped,
                  Message: warning)).ConfigureAwait(false);
              }
            }
          }
        }
      }

      if (!isDiscovery && tautologyFindings.Count > 0)
      {
        foreach (TautologyFinding tautologyFinding in TautologyReport.Rank(tautologyFindings))
        {
          string line = TautologyReport.Format(tautologyFinding);
          IOutputDeviceData outputDeviceData = tautologyFinding.Violation
            ? new WarningMessageOutputDeviceData(line)
            : new TextOutputDeviceData(line);
          await outputDevice.DisplayAsync(this, outputDeviceData, cancellationToken).ConfigureAwait(false);
        }
      }
    }
    catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
    {
    }
#pragma warning disable CA1031 // Host boundary: the Error node is the report for any other failure.
    catch (Exception exception)
    {
      try
      {
        await ReportUnhandledExceptionAsync(context, exception).ConfigureAwait(false);
      }
      catch (Exception publishFailureException)
      {
        throw new AggregateException(
          "Jaribu could not publish the unhandled-exception node.",
          exception,
          publishFailureException);
      }
    }
#pragma warning restore CA1031
    finally
    {
      disposable?.Dispose();
      context.Complete();
    }
  }

  private static string? GetOptionArgument(ICommandLineOptions commandLineOptions, string optionName)
  {
    if (!commandLineOptions.IsOptionSet(optionName))
    {
      return null;
    }

    if (!commandLineOptions.TryGetOptionArgumentList(optionName, out string[]? args) ||
        args is null ||
        args.Length == 0)
    {
      return null;
    }

    string value = args[0];
    return string.IsNullOrWhiteSpace(value) ? null : value;
  }

  private static string[]? GetOptionArguments(ICommandLineOptions commandLineOptions, string optionName)
  {
    if (!commandLineOptions.IsOptionSet(optionName))
    {
      return null;
    }

    if (!commandLineOptions.TryGetOptionArgumentList(optionName, out string[]? args) ||
        args is null ||
        args.Length == 0)
    {
      return null;
    }

    return args;
  }

  private static string WarningDisplayName(string warning)
  {
    const string Prefix = "Near-miss test '";
    if (!warning.StartsWith(Prefix, StringComparison.Ordinal))
    {
      return warning;
    }

    int end = warning.IndexOf('\'', Prefix.Length, StringComparison.Ordinal);
    if (end <= Prefix.Length)
    {
      return warning;
    }

    string qualified = warning[Prefix.Length..end];
    int dot = qualified.LastIndexOf('.', StringComparison.Ordinal);
    return dot >= 0 && dot < qualified.Length - 1
      ? qualified[(dot + 1)..]
      : qualified;
  }

  private bool HostDropsOutputDeviceWarnings(IOutputDevice outputDevice)
  {
    object device = outputDevice;
    if (string.Equals(device.GetType().Name, "ProxyOutputDevice", StringComparison.Ordinal))
    {
      PropertyInfo? originalPropertyInfo = device.GetType().GetProperty(
        "OriginalOutputDevice",
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
      if (originalPropertyInfo?.GetValue(device) is object inner)
      {
        device = inner;
      }
    }

    const string PassthroughName = "DotnetTestPassthroughOutputDevice";
    if (!string.Equals(device.GetType().Name, PassthroughName, StringComparison.Ordinal))
    {
      return false;
    }

    Type? protocolType = device.GetType().Assembly.GetType(
      "Microsoft.Testing.Platform.ServerMode.IPushOnlyProtocol");
    object? protocol = protocolType is null ? null : ServiceProvider.GetService(protocolType);
    if (protocol is null)
    {
      return true;
    }

    PropertyInfo? propertyInfo = protocol.GetType().GetProperty("IsDisplayMessageForwardingSupported");
    return propertyInfo?.GetValue(protocol) is not true;
  }

  internal static string UnhandledErrorUid(Exception exception)
  {
    ArgumentNullException.ThrowIfNull(exception);
    Type type = exception.GetType();
    string typeName = type.FullName ?? type.Name;
    return $"Jaribu.Error.{typeName}";
  }

  private async Task ReportUnhandledExceptionAsync(ExecuteRequestContext executeRequestContext, Exception exception)
  {
    await executeRequestContext.MessageBus.PublishAsync
    (
      this,
      new TestNodeUpdateMessage
      (
        sessionUid: executeRequestContext.Request.Session.SessionUid,
        testNode: new TestNode
        {
          Uid = new TestNodeUid(UnhandledErrorUid(exception)),
          DisplayName = $"Unhandled: {exception.GetType().Name}",
          Properties = new PropertyBag(new ErrorTestNodeStateProperty(exception))
        }
      )
    ).ConfigureAwait(false);
  }

}
