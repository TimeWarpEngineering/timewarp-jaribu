namespace TimeWarp.Jaribu;

#region Purpose
// Decodes an [Input] custom-attribute blob into argument values.
#endregion

#region Design
// The blob is the ECMA-335 custom-attribute format for one params object?[]
// argument. A length of -1 is the compiler's lone null and becomes one null
// argument. Element tags cover the primitives, strings, typeof, enums, and
// single-dimensional arrays the C# compiler emits. Anything else throws so
// the caller keeps reflection order.
#endregion

internal static partial class InputRowOrder
{
  private static object?[] ReadArguments(ref BlobReader blobReader, MethodInfo methodInfo)
  {
    if (blobReader.ReadUInt16() != 1)
    {
      throw new InvalidOperationException("Custom attribute prolog is not 1.");
    }

    int length = blobReader.ReadInt32();
    object?[] values;
    if (length == -1)
    {
      values = [null];
    }
    else if (length < 0)
    {
      throw new InvalidOperationException("Custom attribute array length is negative.");
    }
    else
    {
      values = new object?[length];
      for (int index = 0; index < length; index++)
      {
        values[index] = ReadBoxed(ref blobReader, methodInfo);
      }
    }

    if (blobReader.ReadUInt16() != 0 || blobReader.RemainingBytes != 0)
    {
      throw new InvalidOperationException("Custom attribute has unsupported trailing data.");
    }

    return values;
  }

  private static object? ReadBoxed(ref BlobReader blobReader, MethodInfo methodInfo)
  {
    byte code = blobReader.ReadByte();
    if (code == 0xFF)
    {
      return null;
    }

    return ReadTyped(ref blobReader, code, methodInfo);
  }

  private static object? ReadTyped(ref BlobReader blobReader, byte code, MethodInfo methodInfo)
  {
    switch (code)
    {
      case 0x02:
        return blobReader.ReadByte() != 0;
      case 0x03:
        return (char)blobReader.ReadUInt16();
      case 0x04:
        return blobReader.ReadSByte();
      case 0x05:
        return blobReader.ReadByte();
      case 0x06:
        return blobReader.ReadInt16();
      case 0x07:
        return blobReader.ReadUInt16();
      case 0x08:
        return blobReader.ReadInt32();
      case 0x09:
        return blobReader.ReadUInt32();
      case 0x0A:
        return blobReader.ReadInt64();
      case 0x0B:
        return blobReader.ReadUInt64();
      case 0x0C:
        return blobReader.ReadSingle();
      case 0x0D:
        return blobReader.ReadDouble();
      case 0x0E:
        return ReadSerString(ref blobReader);
      case 0x1D:
        return ReadSzArray(ref blobReader, methodInfo);
      case 0x50:
        string? typeName = ReadSerString(ref blobReader);
        if (typeName is null)
        {
          throw new InvalidOperationException("Attribute type name is null.");
        }

        return ResolveType(typeName, methodInfo);
      case 0x55:
        return ReadEnum(ref blobReader, methodInfo);
      default:
        throw new InvalidOperationException($"Unsupported attribute element 0x{code:X2}.");
    }
  }

  private static Array ReadSzArray(ref BlobReader blobReader, MethodInfo methodInfo)
  {
    byte elementCode = blobReader.ReadByte();
    Type? enumType = null;
    if (elementCode == 0x55)
    {
      string? enumName = ReadSerString(ref blobReader);
      if (enumName is null)
      {
        throw new InvalidOperationException("Enum array type name is null.");
      }

      enumType = ResolveType(enumName, methodInfo);
    }

    int length = blobReader.ReadInt32();
    if (length < 0)
    {
      throw new InvalidOperationException("Attribute array length is negative.");
    }

    Type elementType = enumType ?? ElementType(elementCode);
    Array array = Array.CreateInstance(elementType, length);
    for (int index = 0; index < length; index++)
    {
      object? value = elementCode == 0x1C
        ? ReadBoxed(ref blobReader, methodInfo)
        : ReadRawElement(ref blobReader, elementCode, enumType);
      array.SetValue(value, index);
    }

    return array;
  }

  private static object? ReadRawElement(ref BlobReader blobReader, byte code, Type? enumType)
  {
    if (enumType is not null)
    {
      return ReadEnumValue(ref blobReader, enumType);
    }

    return code switch
    {
      0x02 => blobReader.ReadByte() != 0,
      0x03 => (char)blobReader.ReadUInt16(),
      0x04 => blobReader.ReadSByte(),
      0x05 => blobReader.ReadByte(),
      0x06 => blobReader.ReadInt16(),
      0x07 => blobReader.ReadUInt16(),
      0x08 => blobReader.ReadInt32(),
      0x09 => blobReader.ReadUInt32(),
      0x0A => blobReader.ReadInt64(),
      0x0B => blobReader.ReadUInt64(),
      0x0C => blobReader.ReadSingle(),
      0x0D => blobReader.ReadDouble(),
      0x0E => ReadSerString(ref blobReader),
      _ => throw new InvalidOperationException($"Unsupported attribute array element 0x{code:X2}.")
    };
  }

  private static object ReadEnum(ref BlobReader blobReader, MethodInfo methodInfo)
  {
    string? name = ReadSerString(ref blobReader);
    if (name is null)
    {
      throw new InvalidOperationException("Enum type name is null.");
    }

    return ReadEnumValue(ref blobReader, ResolveType(name, methodInfo));
  }

  private static object ReadEnumValue(ref BlobReader blobReader, Type enumType)
  {
    Type type = Enum.GetUnderlyingType(enumType);
    object raw;
    if (type == typeof(byte))
    {
      raw = blobReader.ReadByte();
    }
    else if (type == typeof(sbyte))
    {
      raw = blobReader.ReadSByte();
    }
    else if (type == typeof(short))
    {
      raw = blobReader.ReadInt16();
    }
    else if (type == typeof(ushort))
    {
      raw = blobReader.ReadUInt16();
    }
    else if (type == typeof(int))
    {
      raw = blobReader.ReadInt32();
    }
    else if (type == typeof(uint))
    {
      raw = blobReader.ReadUInt32();
    }
    else if (type == typeof(long))
    {
      raw = blobReader.ReadInt64();
    }
    else if (type == typeof(ulong))
    {
      raw = blobReader.ReadUInt64();
    }
    else
    {
      throw new InvalidOperationException($"Unsupported enum underlying type '{type}'.");
    }

    return Enum.ToObject(enumType, raw);
  }

  private static Type ElementType(byte code)
  {
    return code switch
    {
      0x02 => typeof(bool),
      0x03 => typeof(char),
      0x04 => typeof(sbyte),
      0x05 => typeof(byte),
      0x06 => typeof(short),
      0x07 => typeof(ushort),
      0x08 => typeof(int),
      0x09 => typeof(uint),
      0x0A => typeof(long),
      0x0B => typeof(ulong),
      0x0C => typeof(float),
      0x0D => typeof(double),
      0x0E => typeof(string),
      0x1C => typeof(object),
      _ => throw new InvalidOperationException($"Unsupported attribute array type 0x{code:X2}.")
    };
  }

  private static string? ReadSerString(ref BlobReader blobReader)
  {
    byte first = blobReader.ReadByte();
    if (first == 0xFF)
    {
      return null;
    }

    int length;
    if ((first & 0x80) == 0)
    {
      length = first;
    }
    else if ((first & 0xC0) == 0x80)
    {
      length = ((first & 0x3F) << 8) | blobReader.ReadByte();
    }
    else if ((first & 0xE0) == 0xC0)
    {
      length = ((first & 0x1F) << 24) |
        (blobReader.ReadByte() << 16) |
        (blobReader.ReadByte() << 8) |
        blobReader.ReadByte();
    }
    else
    {
      throw new InvalidOperationException("Custom attribute string length is invalid.");
    }

    byte[] bytes = blobReader.ReadBytes(length);
    return Encoding.UTF8.GetString(bytes);
  }

  private static Type ResolveType(string name, MethodInfo methodInfo)
  {
    Type? type = Type.GetType(name, throwOnError: false);
    if (type is not null)
    {
      return type;
    }

    Assembly assembly = methodInfo.Module.Assembly;
    type = assembly.GetType(name, throwOnError: false, ignoreCase: false);
    if (type is not null)
    {
      return type;
    }

    int comma = name.IndexOf(',', StringComparison.Ordinal);
    if (comma > 0)
    {
      string typeName = name[..comma].Trim();
      type = Type.GetType(typeName, throwOnError: false) ??
        assembly.GetType(typeName, throwOnError: false, ignoreCase: false);
      if (type is not null)
      {
        return type;
      }
    }

    throw new InvalidOperationException($"Attribute type '{name}' was not found.");
  }

}
