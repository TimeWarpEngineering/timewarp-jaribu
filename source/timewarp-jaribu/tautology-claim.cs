namespace TimeWarp.Jaribu;

#region Purpose
// Turns a [Proves] pair, or a covered token, into the prefixes Enter matches.
#endregion

internal readonly record struct TautologyClaim(string Display, IReadOnlyList<string> Prefixes)
{
  private const BindingFlags BindingFlags =
    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

  public static bool TryFrom(Type type, string methodName, out TautologyClaim tautologyClaim, out string error)
  {
    ArgumentNullException.ThrowIfNull(type);
    ArgumentException.ThrowIfNullOrWhiteSpace(methodName);
    Type declaredType = OpenType(type);
    List<string> prefixes = [];
    AddMethods(declaredType, methodName, prefixes);
    if (prefixes.Count == 0)
    {
      AddProperties(declaredType, methodName, prefixes);
    }

    if (prefixes.Count == 0)
    {
      AddEvents(declaredType, methodName, prefixes);
    }

    if (prefixes.Count == 0)
    {
      tautologyClaim = default;
      string typeName = declaredType.FullName ?? declaredType.Name;
      error = "'" + typeName + "." + methodName + "' matches no method, property, or event.";
      return false;
    }

    string displayType = declaredType.FullName ?? declaredType.Name;
    tautologyClaim = new TautologyClaim(displayType + "." + methodName, prefixes);
    error = string.Empty;
    return true;
  }

  public static TautologyClaim? FromToken(string token)
  {
    ArgumentNullException.ThrowIfNull(token);
    int bar = token.IndexOf('|', StringComparison.Ordinal);
    int paren = token.IndexOf('(', StringComparison.Ordinal);
    if (bar <= 0 || paren <= bar + 1)
    {
      return null;
    }

    return new TautologyClaim(token[(bar + 1)..paren], [token[..(paren + 1)]]);
  }

  private static void AddMethods(Type type, string methodName, List<string> prefixes)
  {
    foreach (MethodInfo methodInfo in type.GetMethods(BindingFlags))
    {
      if (methodInfo.Name != methodName)
      {
        continue;
      }

      AddPrefix(prefixes, methodInfo.DeclaringType ?? type, methodInfo.Name);
    }
  }

  private static void AddProperties(Type type, string methodName, List<string> prefixes)
  {
    foreach (PropertyInfo propertyInfo in type.GetProperties(BindingFlags))
    {
      if (propertyInfo.Name != methodName)
      {
        continue;
      }

      MethodInfo? getterMethodInfo = propertyInfo.GetGetMethod(nonPublic: true);
      MethodInfo? setterMethodInfo = propertyInfo.GetSetMethod(nonPublic: true);
      if (getterMethodInfo is not null)
      {
        AddPrefix(prefixes, getterMethodInfo.DeclaringType ?? type, getterMethodInfo.Name);
      }

      if (setterMethodInfo is not null)
      {
        AddPrefix(prefixes, setterMethodInfo.DeclaringType ?? type, setterMethodInfo.Name);
      }
    }
  }

  private static void AddEvents(Type type, string methodName, List<string> prefixes)
  {
    foreach (EventInfo eventInfo in type.GetEvents(BindingFlags))
    {
      if (eventInfo.Name != methodName)
      {
        continue;
      }

      MethodInfo? addMethodInfo = eventInfo.GetAddMethod(nonPublic: true);
      MethodInfo? removeMethodInfo = eventInfo.GetRemoveMethod(nonPublic: true);
      if (addMethodInfo is not null)
      {
        AddPrefix(prefixes, addMethodInfo.DeclaringType ?? type, addMethodInfo.Name);
      }

      if (removeMethodInfo is not null)
      {
        AddPrefix(prefixes, removeMethodInfo.DeclaringType ?? type, removeMethodInfo.Name);
      }
    }
  }

  private static void AddPrefix(List<string> prefixes, Type type, string memberName)
  {
    string prefix = PrefixFor(type, memberName);
    if (!prefixes.Contains(prefix, StringComparer.Ordinal))
    {
      prefixes.Add(prefix);
    }
  }

  private static string PrefixFor(Type type, string memberName)
  {
    Type declaredType = OpenType(type);
    string assembly = declaredType.Assembly.GetName().Name ?? string.Empty;
    string typeName = declaredType.FullName ?? declaredType.Name;
    return assembly + "|" + typeName + "." + memberName + "(";
  }

  private static Type OpenType(Type type)
  {
    if (type.IsGenericType && !type.IsGenericTypeDefinition)
    {
      return type.GetGenericTypeDefinition();
    }

    return type;
  }
}
