#!/usr/bin/env -S dotnet --
#:include workload-spec.cs
#:include emit-text.cs
#:include emit-jaribu.cs

#region Purpose
// Regenerate the six Jaribu workloads before the in-process project compiles.
#endregion

if (args is not ["--repo", string repo] || string.IsNullOrWhiteSpace(repo))
{
  throw new ArgumentException("Pass --repo followed by the repository root.");
}

string generated = Path.Combine(Path.GetFullPath(repo), "benchmarks", "generated", "jaribu");
if (Directory.Exists(generated))
{
  Directory.Delete(generated, recursive: true);
}

EmitText.WriteProbe(generated);
JaribuEmit.WriteTable(generated);
foreach (WorkloadSpec spec in WorkloadCatalog.All)
{
  JaribuEmit.Write(Path.Combine(generated, spec.Id), spec);
}

Console.WriteLine("generated " + generated);
