namespace TimeWarp.Jaribu.TestingPlatform;

#region Purpose
// Reads a method span from a portable PDB so MTP can navigate to the test.
#endregion

#region Design
// Sequence points are optional. A missing assembly path, a missing PDB, or an unreadable
// image yields no property and does not fail the run. ArgumentException from a bad
// metadata token is the same miss. A side-by-side portable PDB wins. When that file
// is absent, an embedded portable PDB in the PE debug directory is used.
// Each miss is written to trace under the Jaribu.Pdb category.
// PDB lines and columns are 1-based; LinePosition is 0-based, matching Roslyn.
// Async and iterator methods store sequence points on the generated MoveNext. A method
// row with none uses the portable PDB state-machine kickoff map to read that MoveNext.
// The resolved span, including a miss, is cached per MethodInfo so discovery, in-progress,
// and completion do not reopen the portable PDB for every [Input] row.
// The move-next map key includes the module MVID, so a rebuilt assembly does not
// reuse a map read from an older PDB at the same path. Clear drops both caches.
// The MTP adapter calls it when the outermost test session closes.

// Async and iterator sequence points live on the generated MoveNext.
// FromPortablePdbStream owns the stream after it returns. A throw before that
// still owns the stream here, so the finally disposes only that failure path.
#endregion

internal static class MethodSourceLocation
{
  private static readonly ConcurrentDictionary<MethodInfo, LocationCacheEntry> LocationCache = new();
  private static readonly ConcurrentDictionary<string, IReadOnlyDictionary<int, int>> MoveNextTokenByKickoffToken = new();

  public static TestFileLocationProperty? TryCreate(MethodInfo currentMethodInfo)
  {
    ArgumentNullException.ThrowIfNull(currentMethodInfo);
    LocationCacheEntry locationCacheEntry = LocationCache.GetOrAdd(
      currentMethodInfo,
      static methodInfo => new LocationCacheEntry(Read(methodInfo)));
    return locationCacheEntry.testFileLocationProperty;
  }

  public static void Clear()
  {
    LocationCache.Clear();
    MoveNextTokenByKickoffToken.Clear();
  }

  private readonly record struct PdbSource(MetadataReaderProvider metadataReaderProvider, string CacheKey);

  private static TestFileLocationProperty? Read(MethodInfo methodInfo)
  {
    try
    {
      string? assemblyPath = methodInfo.Module.Assembly.Location;
      if (string.IsNullOrEmpty(assemblyPath))
      {
        return Miss(methodInfo, "assembly location is empty");
      }

      PdbSource? pdbSource = OpenPdb(assemblyPath);
      if (pdbSource is null)
      {
        return Miss(methodInfo, "no side-by-side or embedded portable PDB");
      }

      using MetadataReaderProvider metadataReaderProvider = pdbSource.Value.metadataReaderProvider;
      MetadataReader currentMetadataReader = metadataReaderProvider.GetMetadataReader();
      MethodDefinitionHandle methodDefinitionHandle = MetadataTokens.MethodDefinitionHandle(methodInfo.MetadataToken);
      TestFileLocationProperty? locationTestFileLocationProperty = TryReadSpan(currentMetadataReader, methodDefinitionHandle);
      if (locationTestFileLocationProperty is not null)
      {
        return locationTestFileLocationProperty;
      }

      IReadOnlyDictionary<int, int> moveNextTokenByKickoffToken = MoveNextTokenByKickoffToken.GetOrAdd(
        MoveNextCacheKey(pdbSource.Value.CacheKey, methodInfo),
        static (_, metadataReader) => BuildMoveNextMap(metadataReader),
        currentMetadataReader);
      if (!moveNextTokenByKickoffToken.TryGetValue(methodInfo.MetadataToken, out int moveNextToken))
      {
        return Miss(methodInfo, "no sequence points for the method");
      }

      TestFileLocationProperty? moveNextTestFileLocationProperty = TryReadSpan(
        currentMetadataReader,
        MetadataTokens.MethodDefinitionHandle(moveNextToken));
      return moveNextTestFileLocationProperty ?? Miss(methodInfo, "state-machine MoveNext has no sequence points");
    }
    catch (Exception exception) when (exception is BadImageFormatException
      or IOException
      or InvalidOperationException
      or UnauthorizedAccessException
      or ArgumentException
      or NotSupportedException)
    {
      return Miss(methodInfo, exception.GetType().Name);
    }
  }

  private static string MoveNextCacheKey(string pdbKey, MethodInfo methodInfo)
  {
    return $"{pdbKey}\n{methodInfo.Module.ModuleVersionId:N}";
  }

  private static PdbSource? OpenPdb(string assemblyPath)
  {
    string pdbPath = Path.ChangeExtension(assemblyPath, ".pdb");
    if (File.Exists(pdbPath))
    {
      FileStream? fileStream = File.OpenRead(pdbPath);
      try
      {
        MetadataReaderProvider currentMetadataReaderProvider = MetadataReaderProvider.FromPortablePdbStream(fileStream);
        fileStream = null;
        return new PdbSource(currentMetadataReaderProvider, pdbPath);
      }
      finally
      {
        fileStream?.Dispose();
      }
    }

    MetadataReaderProvider? metadataReaderProvider = TryOpenEmbedded(assemblyPath);
    if (metadataReaderProvider is null)
    {
      return null;
    }

    return new PdbSource(metadataReaderProvider, assemblyPath + "#embedded");
  }

  private static MetadataReaderProvider? TryOpenEmbedded(string assemblyPath)
  {
    using FileStream fileStream = File.OpenRead(assemblyPath);
    using PEReader peReader = new(fileStream, PEStreamOptions.LeaveOpen);
    foreach (DebugDirectoryEntry debugDirectoryEntry in peReader.ReadDebugDirectory())
    {
      if (debugDirectoryEntry.Type != DebugDirectoryEntryType.EmbeddedPortablePdb)
      {
        continue;
      }

      return peReader.ReadEmbeddedPortablePdbDebugDirectoryData(debugDirectoryEntry);
    }

    return null;
  }

  private static TestFileLocationProperty? Miss(MethodInfo methodInfo, string reason)
  {
    Trace.WriteLine(
      $"Jaribu PDB lookup miss for {methodInfo.DeclaringType?.FullName}.{methodInfo.Name}: {reason}",
      "Jaribu.Pdb");
    return null;
  }

  private static Dictionary<int, int> BuildMoveNextMap(MetadataReader metadataReader)
  {
    Dictionary<int, int> map = [];
    foreach (MethodDebugInformationHandle methodDebugInformationHandle in metadataReader.MethodDebugInformation)
    {
      MethodDebugInformation methodDebugInformation = metadataReader.GetMethodDebugInformation(methodDebugInformationHandle);
      MethodDefinitionHandle methodDefinitionHandle = methodDebugInformation.GetStateMachineKickoffMethod();
      if (methodDefinitionHandle.IsNil)
      {
        continue;
      }

      map[MetadataTokens.GetToken(methodDefinitionHandle)] = MetadataTokens.GetToken(methodDebugInformationHandle.ToDefinitionHandle());
    }

    return map;
  }

  private static TestFileLocationProperty? TryReadSpan(MetadataReader metadataReader, MethodDefinitionHandle methodDefinitionHandle)
  {
    MethodDebugInformation methodDebugInformation = metadataReader.GetMethodDebugInformation(methodDefinitionHandle);
    SequencePointCollection sequencePointCollection = methodDebugInformation.GetSequencePoints();
    DocumentHandle documentHandle = default;
    int startLine = int.MaxValue;
    int startColumn = 0;
    int endLine = 0;
    int endColumn = 0;
    foreach (SequencePoint sequencePoint in sequencePointCollection)
    {
      if (sequencePoint.IsHidden || sequencePoint.StartLine <= 0)
      {
        continue;
      }

      if (documentHandle.IsNil && !sequencePoint.Document.IsNil)
      {
        documentHandle = sequencePoint.Document;
      }

      if (sequencePoint.StartLine < startLine)
      {
        startLine = sequencePoint.StartLine;
        startColumn = sequencePoint.StartColumn;
      }

      if (sequencePoint.EndLine > endLine)
      {
        endLine = sequencePoint.EndLine;
        endColumn = sequencePoint.EndColumn;
      }
    }

    if (documentHandle.IsNil || startLine == int.MaxValue)
    {
      return null;
    }

    string path = metadataReader.GetString(metadataReader.GetDocument(documentHandle).Name);
    if (string.IsNullOrEmpty(path))
    {
      return null;
    }

    int startLineZero = Math.Max(0, startLine - 1);
    int startColumnZero = Math.Max(0, startColumn - 1);
    int endLineZero = Math.Max(startLineZero, endLine - 1);
    int endColumnZero = Math.Max(0, endColumn - 1);
    return new TestFileLocationProperty(
      path,
      new LinePositionSpan(
        new LinePosition(startLineZero, startColumnZero),
        new LinePosition(endLineZero, endColumnZero)));
  }

  private sealed record LocationCacheEntry(TestFileLocationProperty? testFileLocationProperty);
}
