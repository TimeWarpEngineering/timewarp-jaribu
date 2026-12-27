# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: a06ed88735547a8c42a1bfa9ea219ce8e4a98f50..add49c7cfe1f911d70a5ac2477f90f621db74d31
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: readme.md:82

Opportunity (documentation drift). The Basic Test File runfile sample has `using Shouldly;` and `1.ShouldBe(1)` but its only package line is `#:package TimeWarp.Jaribu@1.0.0-beta.17`. The M.T.P. mode sample has the same gap: the Project Setup csproj (around readme.md:328) references only TimeWarp.Jaribu.TestingPlatform, and the Test Class Example that follows it (readme.md:337) uses Shouldly. Trigger (produced): a reader copies either sample with the first Jaribu version that contains this change, or the pin is bumped. Both compile at beta.17 only because that package still brings Shouldly in transitively. Impact: the samples fail to compile because the Shouldly namespace is missing, and they contradict the new sentence at readme.md:18 that tells readers to reference Shouldly directly. The readme is packed into the NuGet packages. Fix: add `#:package Shouldly@4.3.0` under the Jaribu line in the runfile sample, and `<PackageReference Include="Shouldly" Version="4.3.0" />` to the M.T.P. csproj sample. 4.3.0 is the version in Directory.Packages.props. Recurrence: no existing check compiles the readme samples; none is proposed for this card.

## Reviewer notes

Reviewed the full diff against the task and the implementer's restatement, which match. Correctness: the core and testing-platform sources have no Shouldly use, their global usings do not import it, and neither restored project.assets.json lists it. The only source mentions are namespace-name checks in the analyzer's assertion-api.cs, which need no reference. Consumers in this repo: tests get Shouldly from tests/Directory.Build.props; the generated coverage probe runfiles, the benchmarks and the dev-cli PackageConsumer smoke project do not use it. The tw-jaribu skill already shows a direct Shouldly reference. Documentation: readme.md:18 and architecture.md:74 now describe the dependencies correctly, but two readme samples still rely on the removed transitive dependency (M1). Consumers in other org repos: a text search found the timewarp-jenzi video demos relying on transitive Shouldly, pinned to beta.21, so this change does not break them today. The recorded build, targeted test and audit results fit the size of the change; the full test suite was not recorded and is left to CI.
