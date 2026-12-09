namespace TimeWarp.Jaribu.TestingPlatform;

#region Purpose
// Registers Jaribu with the Microsoft.Testing.Platform application builder.
#endregion

#region Design
// AddTreeNodeFilterService publishes --treenode-filter. Without that provider
// the host rejects the option before Jaribu can match a tree path.
#endregion

public static class TestingPlatformBuilderHook
{
  public static void AddExtensions
  (
    [global::TimeWarp.Jaribu.TestingPlatform.TypeStemIdentifier("Shipped name")] ITestApplicationBuilder builder,
    string[] args
  )
  {
    ArgumentNullException.ThrowIfNull(builder);
    ArgumentNullException.ThrowIfNull(args);

    JaribuExtension jaribuExtension = new();

    builder.CommandLine.AddProvider(() => new JaribuCommandLineOptionsProvider());
    builder.AddTreeNodeFilterService(jaribuExtension);

    builder.RegisterTestFramework
    (
      _ => new JaribuCapabilities(),
      (_, serviceProvider) => new JaribuTestFramework(jaribuExtension, serviceProvider)
    );
  }
}
