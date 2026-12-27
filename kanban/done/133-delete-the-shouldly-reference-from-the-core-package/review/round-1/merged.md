# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: a06ed88735547a8c42a1bfa9ea219ce8e4a98f50..add49c7cfe1f911d70a5ac2477f90f621db74d31
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: readme.md:82

Opportunity (documentation drift). The Basic Test File runfile sample has `using Shouldly;` and `1.ShouldBe(1)` but its only package line is `#:package TimeWarp.Jaribu@1.0.0-beta.17`. The M.T.P. mode sample has the same gap: the Project Setup csproj (around readme.md:328) references only TimeWarp.Jaribu.TestingPlatform, and the Test Class Example that follows it (readme.md:337) uses Shouldly. Trigger (produced): a reader copies either sample with the first Jaribu version that contains this change, or the pin is bumped. Both compile at beta.17 only because that package still brings Shouldly in transitively. Impact: the samples fail to compile because the Shouldly namespace is missing, and they contradict the new sentence at readme.md:18 that tells readers to reference Shouldly directly. The readme is packed into the NuGet packages. Fix: add `#:package Shouldly@4.3.0` under the Jaribu line in the runfile sample, and `<PackageReference Include="Shouldly" Version="4.3.0" />` to the M.T.P. csproj sample. 4.3.0 is the version in Directory.Packages.props. Recurrence: no existing check compiles the readme samples; none is proposed for this card.

## Reviewer summary

Round 1 review of task 133 at add49c7. The Shouldly reference is gone from timewarp-jaribu.csproj. The core and testing-platform sources never use it, and Shouldly is absent from both restored project.assets.json files. In-repo tests get Shouldly from tests/Directory.Build.props, and the benchmarks and the packed-consumer smoke check do not use it. The implementer's restatement matches the task.

One suggestion is open (M1). Two readme samples use Shouldly but reference only a Jaribu package, so they rely on the transitive dependency this change removes and contradict the new sentence at readme.md:18. They still work at the pinned beta.17, but will fail to compile once moved to a version without the dependency. The readme ships inside the NuGet package.

I ran no build, test or audit. The recorded results cover a passing build, one test file (3 tests) and a passing audit. The full test suite was not recorded, so CI has to cover it.

Follow-up outside this repo: the timewarp-jenzi demo files under videos/architecture-wave/jaribu also use Shouldly through Jaribu. They are pinned to beta.21, so they need a direct Shouldly reference only when that pin moves. The branch is 15 commits behind master, and master also changed readme.md.

## Reviewer detail

fix pass needed for open findings M1
