#!/usr/bin/env -S dotnet --

#region Purpose
// Entry point for the dev CLI
#endregion
#region Design
// Thin wrapper around TimeWarp.Nuru to execute development commands.
// UseTelemetry is on so a CI job or a ganda walk that shells out to dev
// exports one command span per route, including the DevCli routes. The OTLP
// endpoint stays unset here: a non-literal OtlpEndpoint is ignored, and an
// unset OTEL_EXPORTER_OTLP_ENDPOINT exports nothing. ServiceName is the
// literal timewarp-jaribu-dev. OTEL_SERVICE_NAME overrides it.
// The dev process does not register an ActivitySource. Test processes
// register TimeWarp.Jaribu and export when OTEL_EXPORTER_OTLP_ENDPOINT is set.
// dev test copies the command span into the child's TRACEPARENT.
// IncomingTraceContext restores TRACEPARENT before RunAsync because
// TelemetryBehavior parents its span to Activity.Current.
// Bootstrap the CLI with dotnet run tools/dev-cli/dev.cs -- self-install.
// Run ./bin/dev --help for the installed commands.
#endregion

NuruApp nuruApp = NuruApp.CreateBuilder()
  .WithName("dev")
  .WithDescription("Development CLI for timewarp-jaribu")
  .UseTelemetry(nuruTelemetryOptions => nuruTelemetryOptions.ServiceName = "timewarp-jaribu-dev")
  .ConfigureServices(serviceCollection =>
  {
    serviceCollection.AddSingleton<IRepoCleanService, RepoCleanService>();
    serviceCollection.AddSingleton<NuGetVersionService>();
    serviceCollection.AddSingleton<IRepoConfigService, RepoConfigService>();
    serviceCollection.AddSingleton<IPackableProjectService, PackableProjectService>();
  })
  .DiscoverEndpoints()
  .Build();

using IDisposable? disposable = IncomingTraceContext.Restore();
return await nuruApp.RunAsync(args);
