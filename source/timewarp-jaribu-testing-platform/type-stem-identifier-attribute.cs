#region Purpose
// Reasoned opt-out from TWA0023 for a shipped name this package keeps.
#endregion

#region Design
// TimeWarp.SourceGenerators matches the opt-out attribute by simple name, so this internal
// copy needs no package reference. The analyzer honors it only when the reason is non-empty.
// Public fields, properties, and parameters keep their names.
#endregion

namespace TimeWarp.Jaribu.TestingPlatform;

[AttributeUsage(
  AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Parameter,
  AllowMultiple = false,
  Inherited = false)]
internal sealed class TypeStemIdentifierAttribute : Attribute
{
  public TypeStemIdentifierAttribute(string reason)
  {
    Reason = reason;
  }

  public string Reason { get; }
}