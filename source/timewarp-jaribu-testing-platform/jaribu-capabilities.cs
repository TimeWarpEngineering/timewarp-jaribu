namespace TimeWarp.Jaribu.TestingPlatform;

#region Purpose
// Names the MTP capabilities Jaribu implements and the ones it leaves out.
#endregion

#region Design
// Tree-node filtering is supported. TestingPlatformBuilderHook registers
// AddTreeNodeFilterService, MtpTreeFilter matches /Assembly/Namespace/Type/Method,
// and this collection carries TreeNodeFilterCapability.
// MTP's ITestNodesTreeFilterTestFrameworkCapability is internal to the platform
// assembly, so a framework outside that assembly cannot implement it. The host
// logs that interface and still sends TreeNodeFilter when the option is registered.
// Omitted IGracefulStopTestExecutionCapability. The request CancellationToken
// is honored. Advertising graceful stop turns on --maximum-failed-tests, which
// calls StopTestExecutionAsync. That is a separate stop from the request token.
// Omitted IBannerMessageOwnerCapability. The platform banner is the message.
// Omitted the VSTest provider. INamedFeatureCapability is internal, and Jaribu
// does not bridge VSTest.
#endregion

internal sealed class JaribuCapabilities : ITestFrameworkCapabilities
{
  private static readonly ITestFrameworkCapability[] Declared =
  [
    TreeNodeFilterCapability.InstanceTreeNodeFilterCapability
  ];

  public IReadOnlyCollection<ITestFrameworkCapability> Capabilities => Declared;

  internal sealed class TreeNodeFilterCapability : ITestFrameworkCapability
  {
    public static readonly TreeNodeFilterCapability InstanceTreeNodeFilterCapability = new();

    private TreeNodeFilterCapability()
    {
    }
  }
}
