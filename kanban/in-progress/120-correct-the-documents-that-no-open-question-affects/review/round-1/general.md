# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b0ff9d91b08a1bf78a9e936ccf5f2aa0c513e4d5..143f116c927b1f35876ae255d3420d316da5c75b
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: skills/tw-jaribu/SKILL.md:375

Violation. The skill's option table was replaced by the relative link ../../documentation/architecture.md, which only resolves inside this repository. Trigger (produced): timewarp-flow shared/ganda-bootstrap.json:33 distributes this skill, and copies exist under claude/skills, grok/skills and opencode/skills in timewarp-flow. I checked the link's target from each of those three folders with ls and the file does not exist in any of them. Impact: once the skill is synced, agents writing tests in other repos have a dead link and lose the option reference the skill used to carry inline (match rules, --strict-signatures, --allow-empty). They also cannot reach the coverage and proof options the link promises. Fix: use the absolute URL https://github.com/TimeWarpEngineering/timewarp-jaribu/blob/master/documentation/architecture.md#microsofttestingplatform-adapter. Recurrence: a ganda repo audit check (proposed) that rejects relative links leaving the skill folder in a distributed SKILL.md.

### M2 — Severity: suggestion — Status: open

- Location: readme.md:399

Opportunity. readme.md is packed into both NuGet packages (source/Directory.Build.props, PackageReadmeFile), and NuGet.org does not resolve relative links. Trigger (produced): the next published package. Impact: this change moves the option table (line 399) and the TestNodeInfo and TestRunStats details (lines 430-431) out of the readme and behind relative links, so package-page readers can no longer reach that content. Older relative links in the readme have the same limit, but they did not replace inline content in this change. Fix: use absolute https://github.com/TimeWarpEngineering/timewarp-jaribu/blob/master/... URLs for the three links this change adds. Keep the single option table and do not restore the copied records. Recurrence: an audit check (proposed) that a packed readme uses absolute links.

## Reviewer notes

Scope: the full product diff, compared with the statement tables behind RR-runner-14, RR-testing-platform-10 and RR-build-release-10, and with the requirements of task 088.

Runner: the Design flow now names RunObservedTestAsync, TautologyExecutor.RunAsync and RunPreparedTestAsync, which matches test-runner.method-run.cs. The assertion-helper claims are gone from the readme and the package description and tags. The removed-attribute row is deleted. The copied records are replaced by links to the source files.

Adapter: the invalid --filter example is now --filter-method. The table in architecture.md lists all ten options that JaribuCommandLineOptionsProvider registers, and TestRunOptions.FromArgs accepts the same ten. The MTP version comments match the pinned 2.5.3. The InternalsVisibleTo comment matches the project file. The loose Design comments were left for task 138, as the task asks.

Build and release: the agent.md triggers, central package management line and pipeline text match workflow.yml, Directory.Packages.props and workflow-command.cs. The releasing guide's version-bump rule matches timewarp-ganda's released-version.md. Its kanban-only walk-back matches the DevCli release guard. The release-gate Purpose line matches how the gate is called.

The Goal restatement agrees with the task. The recorded Results cover the build, both edited test files and the audit. The recorded link check only covered links inside this repository, so it missed the distributed skill copies (M1) and the packed readme (M2). No check was silenced or weakened. Conclusion: the corrections are accurate, and the link targets need one small fix pass.
