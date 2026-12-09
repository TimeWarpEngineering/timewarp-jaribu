namespace TimeWarp.Jaribu;

#region Purpose
// Names the production member a test claims to prove.
#endregion

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class ProvesAttribute : Attribute
{
  public Type Type { get; }

  public string MethodName { get; }

  public ProvesAttribute(Type type, string methodName)
  {
    ArgumentNullException.ThrowIfNull(type);
    ArgumentNullException.ThrowIfNull(methodName);
    if (string.IsNullOrWhiteSpace(methodName))
    {
      throw new ArgumentException("A [Proves] method name cannot be blank.", nameof(methodName));
    }

    Type = type;
    MethodName = methodName;
  }
}
