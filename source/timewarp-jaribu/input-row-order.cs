namespace TimeWarp.Jaribu;

#region Purpose
// Reads [Input] rows in metadata-table order.
#endregion

#region Design
// GetCustomAttributes does not promise declaration order. The custom-attribute
// table does: the C# compiler writes [Input] rows in source order. Each blob
// is decoded only far enough to match it to the attribute instance reflection
// already built, and that instance is what the runner invokes. A lone null
// array matches the one-null row the InputAttribute constructor stores.
// A missing location, a dynamic method, or an unrecognized blob keeps the
// reflection order. The null-array rule still applies through the constructor.
#endregion

internal static partial class InputRowOrder
{
  private static readonly ConditionalWeakTable<MethodInfo, InputList> ConditionalWeakTable = [];

  public static InputAttribute[] Ordered(MethodInfo currentMethodInfo)
  {
    ArgumentNullException.ThrowIfNull(currentMethodInfo);
    return ConditionalWeakTable.GetValue(currentMethodInfo, static methodInfo => new InputList(Read(methodInfo))).Inputs;
  }

  private static InputAttribute[] Read(MethodInfo methodInfo)
  {
    InputAttribute[] reflected = [.. methodInfo.GetCustomAttributes<InputAttribute>()];
    if (reflected.Length <= 1)
    {
      return reflected;
    }

    try
    {
      if (TryOrderByMetadata(methodInfo, reflected, out InputAttribute[] ordered))
      {
        return ordered;
      }
    }
    catch (BadImageFormatException)
    {
      return reflected;
    }
    catch (IOException)
    {
      return reflected;
    }
    catch (UnauthorizedAccessException)
    {
      return reflected;
    }
    catch (InvalidOperationException)
    {
      return reflected;
    }
    catch (ArgumentException)
    {
      return reflected;
    }

    return reflected;
  }

  private static bool TryOrderByMetadata(
    MethodInfo methodInfo,
    InputAttribute[] reflected,
    out InputAttribute[] ordered)
  {
    ordered = reflected;
    if (!TryReadDecodedArguments(methodInfo, out List<object?[]> decoded) ||
        decoded.Count != reflected.Length)
    {
      return false;
    }

    bool[] used = new bool[reflected.Length];
    InputAttribute[] result = new InputAttribute[reflected.Length];
    for (int index = 0; index < decoded.Count; index++)
    {
      int match = -1;
      for (int candidate = 0; candidate < reflected.Length; candidate++)
      {
        if (used[candidate])
        {
          continue;
        }

        if (SameArguments(reflected[candidate].Parameters, decoded[index]))
        {
          match = candidate;
          break;
        }
      }

      if (match < 0)
      {
        return false;
      }

      used[match] = true;
      result[index] = reflected[match];
    }

    ordered = result;
    return true;
  }

  private static bool TryReadDecodedArguments(MethodInfo methodInfo, out List<object?[]> decoded)
  {
    decoded = [];
#pragma warning disable IL3000 // Single-file hosts have an empty Location. The caller keeps reflection order.
    string location = methodInfo.Module.Assembly.Location;
#pragma warning restore IL3000
    if (string.IsNullOrEmpty(location) || !File.Exists(location))
    {
      return false;
    }

    using FileStream fileStream = new(location, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
    using PEReader peReader = new(fileStream, PEStreamOptions.LeaveOpen);
    if (!peReader.HasMetadata)
    {
      return false;
    }

    MetadataReader metadataReader = peReader.GetMetadataReader();
    MethodDefinitionHandle methodDefinitionHandle = MetadataTokens.MethodDefinitionHandle(methodInfo.MetadataToken);
    MethodDefinition methodDefinition = metadataReader.GetMethodDefinition(methodDefinitionHandle);
    foreach (CustomAttributeHandle customAttributeHandle in methodDefinition.GetCustomAttributes())
    {
      CustomAttribute customAttribute = metadataReader.GetCustomAttribute(customAttributeHandle);
      if (!IsInputAttribute(metadataReader, customAttribute.Constructor))
      {
        continue;
      }

      BlobReader blobReader = metadataReader.GetBlobReader(customAttribute.Value);
      decoded.Add(ReadArguments(ref blobReader, methodInfo));
    }

    return true;
  }

  private static bool IsInputAttribute(MetadataReader metadataReader, EntityHandle entityHandle)
  {
    switch (entityHandle.Kind)
    {
      case HandleKind.MethodDefinition:
        MethodDefinition methodDefinition = metadataReader.GetMethodDefinition((MethodDefinitionHandle)entityHandle);
        TypeDefinition typeDefinition = metadataReader.GetTypeDefinition(methodDefinition.GetDeclaringType());
        return IsInputName(metadataReader, typeDefinition.Namespace, typeDefinition.Name);
      case HandleKind.MemberReference:
        MemberReference memberReference = metadataReader.GetMemberReference((MemberReferenceHandle)entityHandle);
        return memberReference.Parent.Kind switch
        {
          HandleKind.TypeReference => IsTypeReference(metadataReader, (TypeReferenceHandle)memberReference.Parent),
          HandleKind.TypeDefinition => IsTypeDefinition(metadataReader, (TypeDefinitionHandle)memberReference.Parent),
          _ => false
        };
      default:
        return false;
    }
  }

  private static bool IsTypeReference(MetadataReader metadataReader, TypeReferenceHandle typeReferenceHandle)
  {
    TypeReference typeReference = metadataReader.GetTypeReference(typeReferenceHandle);
    return IsInputName(metadataReader, typeReference.Namespace, typeReference.Name);
  }

  private static bool IsTypeDefinition(MetadataReader metadataReader, TypeDefinitionHandle typeDefinitionHandle)
  {
    TypeDefinition typeDefinition = metadataReader.GetTypeDefinition(typeDefinitionHandle);
    return IsInputName(metadataReader, typeDefinition.Namespace, typeDefinition.Name);
  }

  private static bool IsInputName(MetadataReader metadataReader, StringHandle namespaceHandleStringHandle, StringHandle nameHandleStringHandle)
  {
    return metadataReader.StringComparer.Equals(nameHandleStringHandle, nameof(InputAttribute)) &&
      metadataReader.StringComparer.Equals(namespaceHandleStringHandle, "TimeWarp.Jaribu");
  }

  private static bool SameArguments(object?[] left, object?[] right)
  {
    if (left.Length != right.Length)
    {
      return false;
    }

    for (int index = 0; index < left.Length; index++)
    {
      if (!SameValue(left[index], right[index]))
      {
        return false;
      }
    }

    return true;
  }

  private static bool SameValue(object? left, object? right)
  {
    if (left is null || right is null)
    {
      return left is null && right is null;
    }

    if (left is Array leftArray && right is Array rightArray)
    {
      if (leftArray.Rank != rightArray.Rank ||
          leftArray.Length != rightArray.Length ||
          leftArray.GetType() != rightArray.GetType())
      {
        return false;
      }

      int index = 0;
      foreach (object? item in leftArray)
      {
        if (!SameValue(item, rightArray.GetValue(index)))
        {
          return false;
        }

        index++;
      }

      return true;
    }

    return left.Equals(right);
  }

  private sealed class InputList(InputAttribute[] inputs)
  {
    public InputAttribute[] Inputs { get; } = inputs;
  }
}
