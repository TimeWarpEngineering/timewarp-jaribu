# Round 1 — general
**Date:** 2026-12-07
**Scope reviewed:** branch `task/083-adopt-time-warp-source-generators-1-0-0-beta-21` vs `master`

## Summary

The change pins `TimeWarp.SourceGenerators` at 1.0.0-beta.21 and adds the approved `.editorconfig` block that sets TWA0023, TWA0053, and TWA0054 to `none`, each naming task 084. Those three lines sit in the `[*.cs]` section, once each, and no older severity line for the same ids remains. No source edit fixes those three rules. That matches the task and the implementer restatement. There is no misread to record.

beta.21 also enables TW0007, which this repo already treats as an error (`TreatWarningsAsErrors` and `CodeAnalysisTreatWarningsAsErrors`). The diff moves file-level usings into each project's `global-usings.cs`. Files a runfile pulls in with `#:include` keep their usings, and `.editorconfig` sections set `dotnet_diagnostic.TW0007.excluded_files` for those paths. The package readme says to list those files, and a `;` in an EditorConfig value is a comment, so one semicolon-separated list cannot carry them. `Directory.Packages.props` also moves `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` to 4.0.0-beta.20 and `TimeWarp.Terminal` to 2.0.0-beta.6. DevCli 4.0.0-beta.18 content still has file-level usings, and those files live under the NuGet cache, outside this repo's `.editorconfig`. DevCli 4.0.0-beta.20 content does not. `PackagesArtifactOutcome.RunArtifact` is the property `release-promotion.cs` now reads. The task note allows other stale pins in the same change when they build clean.

The recorded results cover the build (0 errors), dev-cli self-install, the runfile-coverage suite that calls the fully qualified `TimeWarp.Terminal.Terminal.WriteErrorLineAsync`, and the other listed runfiles. The full `./bin/dev test` and `ganda repo audit` are left to CI and the host audit step, and the card says so. One targeted check, not a build or a test run, confirmed the exclusion sections: a small program called `AnalyzerConfigSet.GetOptionsForSourcePath` on this `.editorconfig`. `release-gate.cs`, the slow-tests includes, the five named test fixtures, and `emit-fixie.cs` receive `excluded_files=*`. `release-promotion.cs`, `test-runner.tautology.cs`, and `runfile-coverage.cs` do not.

## Issues
