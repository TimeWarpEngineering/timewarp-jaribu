# Round 1 — general
**Date:** 2026-12-10
**Scope reviewed:** branch `task/085-adopt-the-shared-dev-cli-dev-test-command` vs `master`, product diff plus the shared TimeWarp.Nuru.DevCli 4.0.0-beta.22 `dev test` content the new targets compile.

## Summary

The change replaces this repo's bare `test` route with the shared DevCli command and a `CiDevTestRunner` that runs `CiTestSuite` for the full suite and `JaribuDevTestRunner` for named files. Pins, the version bump, the content include, and the tag-only option set match the task and the implementer restatement. There is no misread: the restatement's choice to refuse `--filter`, `--filter-class`, and `--filter-method` is the requirement to declare only options the runner passes through, and the design comment records why the MTP leg does not get the other three. The recorded build, self-install, and smokes cover the new route. No issues.

## Issues

<!-- none -->
