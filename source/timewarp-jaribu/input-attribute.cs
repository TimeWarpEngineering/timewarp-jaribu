namespace TimeWarp.Jaribu;

#region Purpose
// Marks one argument row of a parameterized test.
#endregion

#region Design
// The constructor is params object?[]. The compiler binds a lone null as a
// null array, not as a one-element array. That row is one null argument.
// An empty [Input] stays an empty array and is a zero-argument row.
#endregion

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class InputAttribute : Attribute
{
  public InputAttribute(params object?[]? parameters)
  {
    Parameters = parameters ?? [null];
  }

  public object?[] Parameters { get; }
}
