#region Purpose
// Exercise the packed analyzer and instrumenter before CI uploads the packages.
#endregion

#region Design
// A fresh restore cache and an exact source mapping keep published Jaribu versions
// out of the smoke build. The production method has the same shape as the test.
// Only the test should emit JARIBU1002. Run the consumer to check the weave too.
#endregion

namespace DevCli.Commands;

internal static class PackageConsumer
{
  public static async Task CheckAsync(string feed, string version, CancellationToken cancellationToken)
  {
    string sandbox = Path.Combine(Path.GetDirectoryName(feed)!, $"consumer-{Guid.NewGuid():N}");
    string production = Path.Combine(sandbox, "production");
    string tests = Path.Combine(sandbox, "tests");
    try
    {
      Directory.CreateDirectory(production);
      Directory.CreateDirectory(tests);
      File.WriteAllText(Path.Combine(sandbox, "Directory.Build.props"), "<Project />");
      File.WriteAllText(Path.Combine(sandbox, "Directory.Packages.props"), "<Project />");
      File.WriteAllText(Path.Combine(sandbox, "nuget.config"), $"""
        <configuration>
          <packageSources>
            <clear />
            <add key="local" value="{System.Security.SecurityElement.Escape(feed)}" />
            <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
          </packageSources>
          <packageSourceMapping>
            <clear />
            <packageSource key="local"><package pattern="TimeWarp.Jaribu" /></packageSource>
            <packageSource key="nuget.org"><package pattern="*" /></packageSource>
          </packageSourceMapping>
        </configuration>
        """);
      File.WriteAllText(Path.Combine(production, "production.csproj"), $"""
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net11.0</TargetFramework>
            <JaribuInstrument>true</JaribuInstrument>
            <WarningsAsErrors>JARIBU1002</WarningsAsErrors>
          </PropertyGroup>
          <ItemGroup>
            <PackageReference Include="TimeWarp.Jaribu" Version="[{version}]" PrivateAssets="all" ExcludeAssets="analyzers" />
          </ItemGroup>
          <Target Name="ExcludeJaribuTestAnalyzer" BeforeTargets="CoreCompile" Condition="'$(JaribuInstrument)' == 'true'">
            <ItemGroup>
              <Analyzer Remove="@(Analyzer)" Condition="'%(Analyzer.Filename)' == 'timewarp-jaribu-analyzers'" />
            </ItemGroup>
          </Target>
        </Project>
        """);
      File.WriteAllText(Path.Combine(production, "worker.cs"), """
        using System.Threading.Tasks;
        public static class Worker
        {
          public static Task Work() => Task.CompletedTask;
        }
        """);
      File.WriteAllText(Path.Combine(tests, "consumer.csproj"), $"""
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net11.0</TargetFramework>
            <OutputType>Exe</OutputType>
          </PropertyGroup>
          <ItemGroup>
            <PackageReference Include="TimeWarp.Jaribu" Version="[{version}]" />
            <ProjectReference Include="../production/production.csproj" />
          </ItemGroup>
          <Target Name="CheckInstrumentation" AfterTargets="Build">
            <Exec Command="dotnet &quot;$(TargetPath)&quot;" />
          </Target>
        </Project>
        """);
      File.WriteAllText(Path.Combine(tests, "consumer.cs"), """
        using System.Threading.Tasks;
        if (!typeof(Worker).Assembly.IsDefined(typeof(TimeWarp.Jaribu.InstrumentedAssemblyAttribute), false))
          throw new System.InvalidOperationException("Production assembly was not instrumented.");

        public static class ConsumerTests
        {
          public static Task MissingAssertion() => Task.CompletedTask;
        }
        """);

      CommandOutput commandOutput = await DotNet.Build(Path.Combine(tests, "consumer.csproj"))
        .WithProperty("RestorePackagesPath", Path.Combine(sandbox, "cache"))
        .WithProperty("RestoreConfigFile", Path.Combine(sandbox, "nuget.config"))
        .WithWorkingDirectory(sandbox)
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);
      if (commandOutput.ExitCode != 0 || !commandOutput.Stdout.Contains("JARIBU1002:", StringComparison.Ordinal))
      {
        throw new InvalidOperationException($"Expected a successful instrumented build with JARIBU1002. {commandOutput.Stdout} {commandOutput.Stderr}");
      }
    }
    finally
    {
      if (Directory.Exists(sandbox))
      {
        Directory.Delete(sandbox, recursive: true);
      }
    }
  }
}
