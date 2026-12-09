namespace TimeWarp.Jaribu;

#region Purpose
// Tag on a test class or method so a run can filter by category.
#endregion

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
public sealed class TestTagAttribute : Attribute
{
  public string Tag { get; }

  public TestTagAttribute(string tag)
  {
    ArgumentNullException.ThrowIfNull(tag);
    Tag = tag;
  }
}
