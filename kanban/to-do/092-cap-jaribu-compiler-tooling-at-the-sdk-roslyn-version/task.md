# Cap Jaribu compiler tooling at the SDK Roslyn version

## Description

The Architecture wave preview proposes upgrading both pins to 5.13.0. Jaribu loads CodeStyle in the compiler and consumes its own analyzer as OutputItemType=Analyzer. The matching compiler-hosted CodeStyle upgrade already failed with CS9057 on SDK 11.0.101 in Amuru 171. Leave the dependency refresh to the wave. Keep the compiler-hosted packages within the Roslyn version of the SDK used by Jaribu.

## Checklist

- [ ] Configure exact `Microsoft.CodeAnalysis.CSharp=sdk-roslyn` and `Microsoft.CodeAnalysis.CSharp.CodeStyle=sdk-roslyn` ceilings in the NuGet update configuration.
- [ ] Run a fresh scoped NuGet dry run. Record that both packages select 5.12.0 and defer 5.13.0 under SDK 11.0.101, with independently versioned NetAnalyzers and other compatible updates still eligible.
- [ ] Verify the normal build and relevant analyzer tests. Run the audit and preserve its baseline fixes, including any resulting version adjustment. Document commands and results.

## Session

- Created: 01a298f1-c3b6-74d3-bd0e-a36f0d16333c (2026-12-23)

## Notes

Keep the ceiling task focused. Apply minimal fixes required for CI and record the evidence in work.md. No discretionary version bump or release.
