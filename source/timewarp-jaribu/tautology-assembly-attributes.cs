namespace TimeWarp.Jaribu;

#region Purpose
// Markers an instrumented build and an MSBuild property leave on an assembly.
#endregion

[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]
public sealed class InstrumentedAssemblyAttribute : Attribute;

[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]
public sealed class PerTestCoverageAttribute : Attribute;

[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]
public sealed class StrictTautologyAttribute : Attribute;

[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]
public sealed class RequireClaimsAttribute : Attribute;
