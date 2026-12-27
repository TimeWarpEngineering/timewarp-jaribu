#region Purpose
// Checks packages after CI packs them and again before the release job pushes them.
#endregion

#region Design
// After pack, artifacts/packages must contain exactly one nupkg per freshly packed
// id. A glob would also push leftovers that dotnet clean does not delete.
// Each packed lib assembly must carry no InternalsVisibleTo attribute. The testing
// platform compiles test grants unless JaribuExposeInternals is false, and the
// release pack sets that property. This check is what stops those grants shipping.
#endregion

namespace DevCli.Commands;

using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

internal static class ReleaseGate
{
  public static readonly string[] ReleasePackageIds =
  [
    "TimeWarp.Jaribu",
    "TimeWarp.Jaribu.TestingPlatform"
  ];

  public static void RequirePackageIds(IReadOnlyList<string> packageIds)
  {
    ArgumentNullException.ThrowIfNull(packageIds);

    HashSet<string> actual = new(packageIds, StringComparer.Ordinal);
    HashSet<string> expected = new(ReleasePackageIds, StringComparer.Ordinal);
    if (actual.SetEquals(expected))
    {
      return;
    }

    string derived = string.Join(", ", actual.OrderBy(id => id, StringComparer.Ordinal));
    throw new InvalidOperationException(
      $"Release packs exactly {string.Join(" and ", ReleasePackageIds)}. Derived set: {derived}.");
  }

  public static void ClearPackageDirectory(string artifactsDirectory)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(artifactsDirectory);

    if (Directory.Exists(artifactsDirectory))
    {
      Directory.Delete(artifactsDirectory, recursive: true);
    }

    Directory.CreateDirectory(artifactsDirectory);
  }

  public static IReadOnlyList<string> RequireFreshPackagePaths
  (
    string artifactsDirectory,
    IReadOnlyList<string> packageIds,
    string version
  )
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(artifactsDirectory);
    ArgumentNullException.ThrowIfNull(packageIds);
    ArgumentException.ThrowIfNullOrWhiteSpace(version);

    if (packageIds.Count == 0)
    {
      throw new InvalidOperationException("Release produced no packages to push.");
    }

    List<string> expectedNames = [];
    foreach (string packageId in packageIds)
    {
      ArgumentException.ThrowIfNullOrWhiteSpace(packageId);
      expectedNames.Add($"{packageId}.{version}.nupkg");
    }

    HashSet<string> expected = new(expectedNames, StringComparer.Ordinal);
    if (expected.Count != expectedNames.Count)
    {
      throw new InvalidOperationException("Release package ids are not unique.");
    }

    HashSet<string> actualNames = [];
    foreach (string path in Directory.GetFiles(artifactsDirectory, "*.nupkg"))
    {
      actualNames.Add(Path.GetFileName(path));
    }

    List<string> missing = [.. expected.Where(name => !actualNames.Contains(name)).OrderBy(name => name, StringComparer.Ordinal)];
    List<string> unexpected = [.. actualNames.Where(name => !expected.Contains(name)).OrderBy(name => name, StringComparer.Ordinal)];
    if (missing.Count > 0 || unexpected.Count > 0)
    {
      throw new InvalidOperationException(
        $"Fresh package set mismatch. Missing: {Join(missing)}. Unexpected: {Join(unexpected)}.");
    }

    return [.. expectedNames.Select(name => Path.Combine(artifactsDirectory, name))];
  }

  public static IReadOnlyList<string> ReadInternalsVisibleTo(string assemblyPath)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(assemblyPath);
    using FileStream fileStream = File.OpenRead(assemblyPath);
    return ReadInternalsVisibleTo(fileStream, Path.GetFileName(assemblyPath));
  }

  public static void RequireNoInternalsVisibleTo(string assemblyPath)
  {
    IReadOnlyList<string> friends = ReadInternalsVisibleTo(assemblyPath);
    if (friends.Count == 0)
    {
      return;
    }

    throw new InvalidOperationException(
      $"{Path.GetFileName(assemblyPath)} grants internals to {string.Join(", ", friends)}.");
  }

  public static void RequirePackageGrantsNoInternals(string packagePath)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(packagePath);

    int checkedAssemblies = 0;
    using ZipArchive zipArchive = ZipFile.OpenRead(packagePath);
    foreach (ZipArchiveEntry zipArchiveEntry in zipArchive.Entries)
    {
      if (!IsPackedLibAssembly(zipArchiveEntry.FullName))
      {
        continue;
      }

      using Stream entryStream = zipArchiveEntry.Open();
      using MemoryStream memoryStream = new();
      entryStream.CopyTo(memoryStream);
      memoryStream.Position = 0;
      List<string> friends = ReadInternalsVisibleTo(memoryStream, zipArchiveEntry.Name);
      checkedAssemblies++;
      if (friends.Count > 0)
      {
        throw new InvalidOperationException(
          $"{zipArchiveEntry.Name} in {Path.GetFileName(packagePath)} grants internals to {string.Join(", ", friends)}.");
      }
    }

    if (checkedAssemblies == 0)
    {
      throw new InvalidOperationException(
        $"{Path.GetFileName(packagePath)} contains no lib assembly to check.");
    }
  }

  private static bool IsPackedLibAssembly(string entryName)
  {
    string name = entryName.Replace('\\', '/');
    return name.StartsWith("lib/", StringComparison.OrdinalIgnoreCase) &&
      name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) &&
      !name.EndsWith(".resources.dll", StringComparison.OrdinalIgnoreCase);
  }

  private static List<string> ReadInternalsVisibleTo(Stream stream, string displayName)
  {
    try
    {
      using PEReader peReader = new(stream, PEStreamOptions.LeaveOpen);
      if (!peReader.HasMetadata)
      {
        throw new InvalidOperationException($"{displayName} has no CLI metadata.");
      }

      MetadataReader metadataReader = peReader.GetMetadataReader();
      List<string> friends = [];
      foreach (CustomAttributeHandle customAttributeHandle in metadataReader.GetAssemblyDefinition().GetCustomAttributes())
      {
        string? friend = ReadFriendName(metadataReader, metadataReader.GetCustomAttribute(customAttributeHandle));
        if (friend is not null)
        {
          friends.Add(friend);
        }
      }

      return friends;
    }
    catch (BadImageFormatException badImageFormatException)
    {
      throw new InvalidOperationException($"{displayName} is not a managed assembly.", badImageFormatException);
    }
  }

  private static string? ReadFriendName(MetadataReader metadataReader, CustomAttribute customAttribute)
  {
    if (!IsInternalsVisibleToConstructor(metadataReader, customAttribute.Constructor))
    {
      return null;
    }

    BlobReader blobReader = metadataReader.GetBlobReader(customAttribute.Value);
    if (blobReader.ReadUInt16() != 1)
    {
      throw new InvalidOperationException("InternalsVisibleTo attribute prolog is not 0x0001.");
    }

    return blobReader.ReadSerializedString() ?? string.Empty;
  }

  private static bool IsInternalsVisibleToConstructor(MetadataReader metadataReader, EntityHandle entityHandle)
  {
    if (entityHandle.Kind != HandleKind.MemberReference)
    {
      return false;
    }

    MemberReference memberReference = metadataReader.GetMemberReference((MemberReferenceHandle)entityHandle);
    if (memberReference.Parent.Kind != HandleKind.TypeReference)
    {
      return false;
    }

    TypeReference typeReference = metadataReader.GetTypeReference((TypeReferenceHandle)memberReference.Parent);
    MetadataStringComparer metadataStringComparer = metadataReader.StringComparer;
    return metadataStringComparer.Equals(typeReference.Namespace, "System.Runtime.CompilerServices") &&
      metadataStringComparer.Equals(typeReference.Name, "InternalsVisibleToAttribute");
  }

  private static string Join(List<string> names) =>
    names.Count == 0 ? "(none)" : string.Join(", ", names);
}
