# Work: 090 Move TimeWarp tool config and Ganda audit baselines to .tools/timewarp

## Goal (implementer restatement)

- Move this repository's TimeWarp tool config and Ganda audit baselines from `.timewarp/` to `.tools/timewarp/`, following the TimeWarp tooling path migration specification, revision 2 (timewarp-flow blob `cfcfe8af0b830cce7e33a44af5bdc19ac3c87198`).
- Follow its Procedure: save `tools-timewarp-path-migration.sh` (blob `0e503cd45e4fc1e161820052f57c73676cb2a9af`) outside the checkout, run pre-checks P1 to P9, `ttp plan`, `ttp apply`, `ttp refs` and `ttp triggers` with only the edits its Allowed updates table permits, one commit, then post-checks Q1 to Q9; record Q10 (host) and Q11 (after merge) by kind.
- Move only the six mapped files, with unchanged bytes and mode. Change no key, value, or baseline entry.
- Leave Git hooks, `core.hooksPath`, every other `.timewarp/` file, the flat pilot paths, and every path ADR-0015 keeps where they are.
- On a `divergent`, `unreadable`, or `flat-pilot` row, a stopping `paths-ignore` filter, a failed pre-check, or a stopping match under Allowed updates: change nothing and end Blocked, naming each path.
- When every row is `missing` or `migrated`, record `No product change: already current under repo change spec tools-timewarp-paths`.
- No package bump and no release.
- Under `## Results`, write `### Migration evidence`: the plan lines, then one line per check id with its kind and result.
- Done when, on the merged default branch, `.timewarp/dev.jsonc`, `.timewarp/ganda.jsonc`, `.timewarp/suppression-baseline.json`, `.timewarp/line-cap-baseline.json`, `.timewarp/source-comments-baseline.json`, `.timewarp/region-annotations-baseline.json` are all missing.
- Recheck first: test those conditions in the claimed worktree before changing anything.

## Review

- Round 1: Done

## Notes

- Recheck (2026-12-21): `.timewarp/dev.jsonc`, `.timewarp/suppression-baseline.json`, `.timewarp/line-cap-baseline.json` are tracked; the change is needed.
- P4, Q3, Q5 (clone part) and Q9 do not apply: the repo tracks no `ganda.jsonc`, so there is no Ganda config to discover and no `worktree.onCreate`.
- Classification probes ran in scratch detached worktrees under `/tmp/ttp-090/` with `DEV=<claimed worktree>/bin/dev`, removed afterwards. This repo's `dev workflow` has neither `--stage` nor `--mode`, so `ttp classify` runs the plain pipeline with only git on PATH; that is why the probes stay out of the claimed worktree.
- The pre-check notes were committed alone (f3c944a) so `ttp apply` saw a clean tree; the migration is the single commit after it.

## Results

Moved this repository's three tracked TimeWarp files from `.timewarp/` to their `.tools/timewarp/` paths under the tools-timewarp-paths migration spec, revision 2: `.timewarp/dev.jsonc` to `.tools/timewarp/dev-cli/dev.jsonc`, and `.timewarp/suppression-baseline.json` and `.timewarp/line-cap-baseline.json` to `.tools/timewarp/ganda/audit/`. Bytes and modes are unchanged (100% renames). The only other edit is the one comment in `tools/dev-cli/endpoints/workflow-command.cs` that named the legacy `dev.jsonc` path, which Allowed updates permits. No workflow filter, `.gitignore`, hook, key or baseline entry changed. No package bump and no release. `.timewarp/` is now gone from the tracked tree; the ignored `.timewarp/signals/` runtime path is untouched.

### How to validate

Smoke: `git diff -M --stat HEAD~1 HEAD` on the migration commit (5072f07) and `ganda repo audit --verbose` from the checkout root.
Expect: three renames at 100% plus a one-line comment edit; the audit passes with `analyzer-suppressions` at 125 suppressions none above the baseline, and `source-file-line-cap` and `region-annotations` passing. The pull request CI builds (`dev workflow` classifies the move as `Build path changed`).

Gates (on the migration tree):

- `./bin/dev build`: pass (Build completed successfully).
- Test files: none. The change edits only a comment in `tools/dev-cli/endpoints/workflow-command.cs`; no test file covers `WorkflowCommand` (grep of `tests/` finds none).
- `ganda repo audit --fix`: pass, 47 passed, 0 failed, 0 warnings. It changed no tracked file (it fixed `vscode-window-icon` by writing the ignored `.vscode/settings.json`).

### Migration evidence

Spec: tools-timewarp-paths revision 2, sha256 1f9d7f453f3db99d3a0913feef6f1dd1ca35f7bbe73192802b8f5ae5082f5161
Plan:
plan .timewarp/dev.jsonc -> .tools/timewarp/dev-cli/dev.jsonc: legacy-only => move
plan .timewarp/ganda.jsonc -> .tools/timewarp/ganda/ganda.jsonc: missing => none
plan .timewarp/suppression-baseline.json -> .tools/timewarp/ganda/audit/suppression-baseline.json: legacy-only => move
plan .timewarp/line-cap-baseline.json -> .tools/timewarp/ganda/audit/line-cap-baseline.json: legacy-only => move
plan .timewarp/source-comments-baseline.json -> .tools/timewarp/ganda/audit/source-comments-baseline.json: missing => none
plan .timewarp/region-annotations-baseline.json -> .tools/timewarp/ganda/audit/region-annotations-baseline.json: missing => none
Apply: result: moved 3, removed 0 identical legacy copies (exit 0)
Checks:
- P1 ran: ganda 1.0.0-beta.40+22ec1a3cceac32d267826486346bf9ffc28bad68; merge-base --is-ancestor 23859d8d exit 0
- P2 ran: Directory.Packages.props pins TimeWarp.Nuru.DevCli 4.0.0-beta.26; tools/dev-cli takes it by PackageReference with no version override
- P3 ran: origin/HEAD 93632f1 tracks 100644 05dd58cc .timewarp/dev.jsonc, 100644 6facf1af .timewarp/line-cap-baseline.json, 100644 cd1951fb .timewarp/suppression-baseline.json; nothing under .tools
- P4 n/a: no ganda.jsonc is tracked
- P5 ran: probes from the root and from source/: readme.md (buildPaths) pull_request `Build path changed: readme.md` decision: build; kanban-only pull_request decision: skip; kanban-only push decision: build; no conflict warning, no `could not be read`
- P6 ran: ganda repo audit --verbose passes (45 passed, 1 advisory warning vscode-window-icon, 4 skipped); analyzer-suppressions 125, none above the baseline; source-file-line-cap PASS; source-comments SKIP (off until [ganda.audit] source-comments.include names a language); region-annotations PASS
- P7 ran: ttp refs: one match, tools/dev-cli/endpoints/workflow-command.cs:10 (a code comment naming .timewarp/dev.jsonc)
- P8 ran: ttp triggers exit 0, no stop or needs line; workflow.yml pull_request runs for every legacy path (no-filter); workflow.yml push skips both legacy and canonical paths (paths filter), so no filter widens
- P9 source review: workflow-command.cs:10 is a code comment naming a moved legacy path (replace with its canonical path); no other match; no stopping match; worktree.onCreate not declared (no ganda.jsonc)
- Q1 ran: ttp check: the three canonical files keep mode 100644 and their origin/HEAD blobs; check: pass
- Q2 ran: git diff -M --stat origin/HEAD...HEAD: three renames with 0 changed lines, workflow-command.cs 1 line, and kanban/ task.md and work.md (task trail, not the migration commit); the migration commit 5072f07 holds only the three renames and the comment
- Q3 n/a: no ganda.jsonc is tracked
- Q4 ran: the P5 probes from the migration commit, from the root and source/: the same decisions (build, skip, build), no conflict warning
- Q5 ran: Q4 ran in a linked worktree (scratch detached worktree of this repo) from the root and a nested directory with the same results; Q3 in a clean clone n/a (no ganda.jsonc)
- Q6 ran: ganda repo audit --verbose passes (47 passed, 0 failed, 3 skipped); analyzer-suppressions 125 none above the baseline, source-file-line-cap PASS, source-comments SKIP, region-annotations PASS, equal to P6 (the extra passes are dev-audit now running and vscode-window-icon fixed by --fix). Suppression probe (`#pragma warning disable CA1822` appended to source/timewarp-jaribu-analyzers/assertion-api.cs): analyzer-suppressions FAIL naming .tools/timewarp/ganda/audit/suppression-baseline.json. Line-cap probe (30 lines appended to readme.md): source-file-line-cap FAIL `readme.md: 718 lines, baseline 688`. Both reverted; git status clean
- Q7 ran: base f3c944a to a commit holding only the ttp apply renames: pull_request decision: build, push decision: build; migration commit to a probe changing only .tools/timewarp/ganda/audit/line-cap-baseline.json: pull_request `Build path changed: .tools/timewarp/ganda/audit/line-cap-baseline.json` decision: build
- Q8 ran: ttp triggers exit 0; output identical to P8 (pull_request runs for each canonical path; push skips legacy and canonical alike)
- Q9 n/a: worktree.onCreate is not declared
- Q10 host: see the walk's audit and attest step and the pull request checks
- Q11 after merge: Flow 273. P8/Q8 show no push workflow runs for these paths (workflow.yml push paths filter), so the merge commit's push run starts only for its other paths

### Review disposition

Round 1 (general, effort 1) was clean. No bugs, suggestions or nits were raised. Counts were 0 open, 0 fixed and 0 wontfix. The three renames preserve Git blob IDs and modes. The comment points to the new DevCli config. The recorded build, classification probes and audit ratchet checks cover the migration.

The host records the review in `review/review-framework.md`, `review/round-1/merged.md` and `review/round-1/verdict.json`.

## Session

- Codex general reviewer, round 1, effort 1, session 01a297d3-13ad-7f22-9022-20937d74f886, uncapped. A read-only search helper checked legacy references.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 434054fc-b4d8-4275-8b51-d37b320e6299, max-turns 500, Done — 2026-12-21T08:58:20Z
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 80), artifacts verdict.json — 2026-12-21T08:59:39Z
