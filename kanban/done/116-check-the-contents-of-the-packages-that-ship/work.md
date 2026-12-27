## Goal (implementer restatement)

Check the contents of the packages that ship
- **RR-build-release-03:** Nothing checks most of what the core package ships.
- **RR-tautology-06:** Constructed: the documented setup makes the analyzer treat production methods as tests.
- Call DevCli's `NupkgLayoutCheck.FindMissing` for both packages in `VerifyPackages`.
- After the pack step, build one small consumer against `artifacts/packages`. It checks that the analyzer runs. It also covers an instrumented project unless task 124 deletes that feature.
- Add `ExcludeAssets="analyzers"` to the package reference shown in `documentation/tautology.md:9-11` and in the skill.
- `ClassLibrary_Should_StayALibrary` could move here. Find out first why it is tagged `windows`, because only ubuntu packs.
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- 2026-12-27 — Implement task 116 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T06:51:09Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 3bd6337f-8a0e-45e4-9245-2535615ca256, max-turns 120, artifacts verdict.json — 2026-12-27T06:53:50Z

## Review

- Round 1: Done

## Notes

- Task 124 is in the backlog. The core package still includes the instrumenter.
- Keep ClassLibrary_Should_StayALibrary in the test matrix. Commit dc3f33c and the test design explain the Windows apphost name and the profiled child restore hang. Moving it to the Ubuntu-only pack step would lose Windows coverage.

## Spec corrections

- Original — Add `ExcludeAssets="analyzers"` to the package reference shown in `documentation/tautology.md:9-11` and in the skill.
- Change — Keep that metadata and remove only the Jaribu analyzer before CoreCompile in the production example. With that metadata alone, SDK 11.0.101 reported JARIBU1002 for Worker.Work in the fresh-package smoke build. The scoped target made the same build pass while ConsumerTests.MissingAssertion still reported JARIBU1002.

## Results

Verify both Jaribu archives before CI uploads them and again before promotion. After packing, build an isolated consumer that requires the test analyzer diagnostic and checks the production assembly for the instrumentation marker. The documentation and skill now show how to keep the analyzer out of the instrumented production project.

### Review disposition

- Outcome: accepted-exceptions after 1 round, effort 2, reviewer axis `general`, commit 9f45e71.
- Final counts: 0 open, 0 fixed, 1 wontfix (1 nit).
- M1 wontfix (decided by the reviewer). The Design region of `workflow-command.cs` does not mention the layout check or the consumer build. Its text is incomplete, not wrong, and the Design region of `package-consumer.cs` records the consumer reasoning.
- The reviewer confirmed the spec correction with one targeted build on SDK 11.0.101. `ExcludeAssets="analyzers"` alone still reported JARIBU1002 on a production method.
- The full `workflow --pack` path has no recorded local run. The Ubuntu CI leg of the pull request is its first full run.
- Review files: `review/review-framework.md`, `review/round-1/merged.md` (the host writes the round 1 files).

### How to validate

- Smoke — Run the Ubuntu CI workflow with `--pack` on a pull request. Expect both package layouts to pass, the test method to report JARIBU1002, and the instrumented production library to build and carry InstrumentedAssemblyAttribute. Removing a required entry should fail verification with the package and missing path.
- `dotnet run --file tools/dev-cli/dev.cs -- self-install` passed.
- `./bin/dev build` passed.
- `./bin/dev test` passed all three files in one invocation.
  - `tests/timewarp-jaribu/single-file-tests/core/release-gate.decisions.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/mtp/mtp-review-cleanups.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/mtp/testing-platform-props.transitive-consumer.cs` passed.
- Local smoke — Inspected both 1.0.0-beta.28 archives and called `PackageConsumer.CheckAsync` through a temporary runfile against `artifacts/packages`. The build passed with the expected diagnostic and runtime marker.
- `ganda repo audit --fix` passed 50 checks with zero failures and one advisory for three unmatched written paths.
