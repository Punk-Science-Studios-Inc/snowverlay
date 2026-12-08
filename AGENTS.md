# Repository Guidelines

## Project Status

This workspace is currently empty and has no Git metadata, application code, build configuration, or test suite. Treat the conventions below as starting guidelines. Update this document when the project gains a concrete language, framework, and development workflow.

## Project Structure & Module Organization

Keep the repository root focused on project documentation and configuration. When adding implementation files, group related functionality into clearly named modules. Consider `src/` for source code, `tests/` for automated tests, and `assets/` for static resources when those directories fit the chosen stack. Create directories only when they contain relevant files.

## Build, Test, and Development Commands

No build, test, or local development commands are configured yet. When introducing tooling, document its prerequisites and exact commands in `README.md`, including how to install dependencies, run locally, build, and execute tests. Prefer repository scripts over commands that depend on undocumented machine configuration.

## Coding Style & Naming Conventions

Follow the standard conventions of the selected language. Use consistent indentation and descriptive names within each module. Add formatter and linter configuration alongside the first implementation, and document how contributors run those tools. Avoid introducing competing formatting rules.

## Testing Guidelines

No testing framework or coverage threshold is established. Add automated tests with the first testable functionality. Name tests after the behavior they verify, cover important failure cases, and keep tests deterministic. Document the test command before requesting review.

## Commit & Pull Request Guidelines

There is no Git history from which to infer commit conventions. Use concise, imperative commit subjects, such as `Add initial project configuration`. Keep changes focused. Pull requests should explain the purpose, summarize changes, list validation performed, and link relevant issues. Include screenshots for visible interface changes.

## Security & Configuration

Keep credentials and local secrets out of version control. Provide placeholder configuration examples and ignore generated output and machine-specific files when introducing tooling.
