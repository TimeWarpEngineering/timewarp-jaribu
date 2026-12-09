namespace TimeWarp.Jaribu;

#region Purpose
// file:line for a tautology finding, from the test method's portable PDB.
#endregion

#region Design
// A missing PDB, a missing sequence point, or an unreadable image yields the
// method name and line 0. The report still has a location column. This reader
// does not cache. Coverage and prove mode are not the inner loop.
#endregion

internal static class TautologyLocation
{
  public static string Format(MethodInfo methodInfo)
  {
    ArgumentNullException.ThrowIfNull(methodInfo);
    string fallback = Fallback(methodInfo);
    try
    {
      string? assemblyPath = methodInfo.Module.Assembly.Location;
      if (string.IsNullOrEmpty(assemblyPath))
      {
        return fallback;
      }

      using MetadataReaderProvider? metadataReaderProvider = Open(assemblyPath);
      if (metadataReaderProvider is null)
      {
        return fallback;
      }

      MetadataReader metadataReader = metadataReaderProvider.GetMetadataReader();
      MethodDefinitionHandle methodDefinitionHandle = MetadataTokens.MethodDefinitionHandle(methodInfo.MetadataToken);
      return TrySpan(metadataReader, methodDefinitionHandle) ?? fallback;
    }
    catch (Exception exception) when (exception is BadImageFormatException
      or IOException
      or InvalidOperationException
      or UnauthorizedAccessException
      or ArgumentException
      or NotSupportedException)
    {
      return fallback;
    }
  }

  private static string Fallback(MethodInfo methodInfo)
  {
    string typeName = methodInfo.DeclaringType?.Name ?? "method";
    return typeName + "." + methodInfo.Name + ":0";
  }

  private static MetadataReaderProvider? Open(string assemblyPath)
  {
    string pdbPath = Path.ChangeExtension(assemblyPath, ".pdb");
    if (File.Exists(pdbPath))
    {
      FileStream? currentFileStream = File.OpenRead(pdbPath);
      try
      {
        MetadataReaderProvider metadataReaderProvider = MetadataReaderProvider.FromPortablePdbStream(currentFileStream);
        currentFileStream = null;
        return metadataReaderProvider;
      }
      finally
      {
        currentFileStream?.Dispose();
      }
    }

    using FileStream fileStream = File.OpenRead(assemblyPath);
    using PEReader peReader = new(fileStream, PEStreamOptions.LeaveOpen);
    foreach (DebugDirectoryEntry debugDirectoryEntry in peReader.ReadDebugDirectory())
    {
      if (debugDirectoryEntry.Type == DebugDirectoryEntryType.EmbeddedPortablePdb)
      {
        return peReader.ReadEmbeddedPortablePdbDebugDirectoryData(debugDirectoryEntry);
      }
    }

    return null;
  }

  private static string? TrySpan(MetadataReader metadataReader, MethodDefinitionHandle methodDefinitionHandle)
  {
    MethodDebugInformation methodDebugInformation = metadataReader.GetMethodDebugInformation(methodDefinitionHandle);
    string? path = null;
    int line = 0;
    foreach (SequencePoint sequencePoint in methodDebugInformation.GetSequencePoints())
    {
      if (sequencePoint.IsHidden || sequencePoint.StartLine <= 0)
      {
        continue;
      }

      if (path is null && !sequencePoint.Document.IsNil)
      {
        path = metadataReader.GetString(metadataReader.GetDocument(sequencePoint.Document).Name);
      }

      if (line == 0 || sequencePoint.StartLine < line)
      {
        line = sequencePoint.StartLine;
      }
    }

    if (string.IsNullOrEmpty(path) || line == 0)
    {
      return null;
    }

    return path + ":" + line.ToString(System.Globalization.CultureInfo.InvariantCulture);
  }
}
