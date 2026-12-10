# Snowverlay agent guidelines

Snowverlay has two native implementations in one repository:

- **Windows**: C#/WPF in `windows/` (`Snowverlay.Core` for rules, `Snowverlay` for UI and tray).
- **Omarchy**: QML/JS in `omarchy/` (`Snow.js`, `Brand.js`, `*.qml`, `manifest.json`).
  `scripts/package-omarchy.sh` assembles it with the shared `i18n/`, fonts and licences.

They share no runtime code. They are kept identical through shared files and tests.

## Every change goes into both apps

Any change to behaviour, rules, constants, settings copy or branding must be made
in **both** implementations in the same change. Never update only one side.

1. Change the shared source first:
   - Rules, limits, defaults, weather handling, snowfall maths: `spec/snowverlay.json`
     (add or update cases for the new behaviour).
   - Colours and brand values: `spec/brand.json`.
   - Settings window text: `i18n/en.json`.
   - Fonts: `assets/fonts/` (update the licences in `licenses/` and THIRD-PARTY-NOTICES.md).
   - Version: `omarchy/manifest.json` only.
2. Update Windows: `windows/src/Snowverlay.Core` (rules), `windows/src/Snowverlay/App.xaml`
   (colours), `SettingsWindow.xaml` and `.xaml.cs` (layout and copy).
3. Update Omarchy in `omarchy/`: `Snow.js` (rules), `Brand.js` (colours), `Snowfall.qml`,
   `SettingsWindow.qml`, `Service.qml`, `Overlay.qml`.
4. Keep the settings windows visually matched: same order, spacing, sizes and copy.

Platform-only work (tray, installer, Windows startup, lock/sleep handling,
Quickshell wiring) may touch one side, but say so in the commit message.

## Releases

Both platforms ship from one version: `omarchy/manifest.json`. To release, bump it, merge
to `main`, then tag that exact HEAD `vX.Y.Z`. CI publishes the Windows installer, pushes
the packaged plugin to `Punk-Science-Studios-Inc/snowverlay-omarchy` and files the Omarchy
marketplace update request for that package commit. The marketplace only sees the
package repository, never the Windows code. Do not edit `snowverlay-omarchy` by hand;
each release replaces its contents.

## Checks

Run both before finishing; CI runs them on every push and pull request:

- `node --test "tests/*.test.mjs"`: Omarchy rules against `spec/snowverlay.json`, plus
  conformance checks that both apps use every colour in `spec/brand.json` and every
  string in `i18n/en.json`.
- `dotnet test windows/tests/Snowverlay.Core.Tests -c Release`: Windows rules against
  the same spec cases.

If a check fails, fix the implementation that drifted; do not weaken the spec or tests
to make one side pass.

## Style

- C#: four-space indentation, PascalCase types and members, camelCase locals, file-scoped
  namespaces. Format with `dotnet format windows/Snowverlay.slnx`.
- QML/JS: two-space indentation; keep `.pragma library` in shared JS files.
- Copy is Canadian English.
- Commits: factual titles ("Fixes…", "Adds…") with a short bullet list of changes.

## Security and configuration

Keep credentials out of version control. Weather requests stay HTTPS-only, with a
ten-second timeout, an 8 KiB cap and no redirects, on both platforms.
