# Snowverlay

A little winter on your desktop. Snowverlay adds unobtrusive click-through
snowfall to every connected monitor. Flakes collect at the bottom edge of each
screen, up to five logical pixels, and melt one pixel every 30 seconds.
Snowverlay is a [punk.science](https://punkscience.ca) product from Punk Science
Studios Inc.

It ships for two platforms from this repository, with shared rules, copy and
branding:

- **Windows**: a system tray app with an installer (`windows/`).
- **Omarchy**: a shell plugin (`omarchy/`), published to
  [snowverlay-omarchy](https://github.com/Punk-Science-Studios-Inc/snowverlay-omarchy).

## How snowfall is decided

- **Weather mode** checks as soon as both coordinates are set, then at the
  configured frequency. Below 5 °C, each check rolls the snow chance. This checks
  temperature, not actual precipitation. Leave either coordinate blank to pause
  weather checks.
- **Snow anyway** rolls at the configured frequency without network access.
- **Frequency** defaults to 60 minutes; enter a whole number from 1 to 1,440.
- **Snow chance** defaults to 50%; 0% disables automatic snow. A successful roll
  picks 2–10 minutes of snow and one of three densities.
- **When snow ends**, flakes already falling land, then the snow fades out over three
  seconds. Stopping snow yourself ends it at once.

Weather mode rounds coordinates to two decimal places and sends them to
[Open-Meteo](https://open-meteo.com/) over HTTPS, with a ten-second timeout, an
8 KiB response cap and no redirects. Weather failures wait for the next interval.
No location discovery, telemetry or other network features are included; the
punk.science links only open your browser.

## Windows

Requires Windows 10 1809 or newer, or Windows 11, on x64. Get it from the
Microsoft Store, which signs it and keeps it updated. Or download the free installer
from a tagged release, or from the **CI** Actions run (artifact
**Snowverlay-windows-x64-installer**), and run
`Snowverlay-<version>-windows-x64-setup.exe`. Installation is per user and needs no
administrator access or separate .NET installation. Installer builds are unsigned;
Windows may show a SmartScreen prompt.

Right-click the snowflake in the system tray (it may be in the overflow menu):

- **Preview snowfall** starts 30 seconds of snow. **Stop snowfall** ends it.
- **Pause automatic snowfall** stops snow and pauses checks until resumed or restarted.
- **Settings** opens preferences. Double-click also opens settings.
- **Start with Windows** toggles startup for the current user. In the Store version,
  Task Manager's **Startup apps** can also turn it off.
- **A punk.science product…** opens punkscience.ca. **Exit** closes the app.

Opening settings stops snow. Snow does not take focus, intercept clicks or appear
in Alt+Tab. Display changes rebuild active overlays; lock and sleep stop
snowfall. Exclusive fullscreen apps and security screens are outside the overlay
guarantee. Command-line `--settings`, `--preview`, `--stop` and `--exit` control
a running instance; the Store version provides them as `snowverlay --settings` and so on.

Settings are stored atomically in `%LOCALAPPDATA%\Snowverlay\settings.json`.
Uninstall from Windows Settings. The installer version keeps preferences until you
delete that folder; removing the Store version deletes them. See [PRIVACY.md](PRIVACY.md).

## Omarchy

Requires Omarchy 4.5 or newer with the Quattro shell. Weather mode uses
`/usr/bin/curl` (8.4 or newer).

Run `omarchy plugin add https://github.com/Punk-Science-Studios-Inc/snowverlay-omarchy --enable`.
To try a local checkout, run these commands from its root:

```sh
plugin=io.github.punk-science-studios-inc.snowverlay
destination="$HOME/.config/omarchy/plugins/$plugin"
scripts/package-omarchy.sh "$destination"
omarchy-shell shell rescanPlugins
omarchy plugin enable "$plugin"
```

After copying an update over a local installation, run `omarchy restart shell`
to clear cached QML components. Open settings or preview 30 seconds of snow:

```sh
omarchy-shell shell summon io.github.punk-science-studios-inc.snowverlay '{"settings":true}'
omarchy-shell shell summon io.github.punk-science-studios-inc.snowverlay '{}'
omarchy-shell shell hide io.github.punk-science-studios-inc.snowverlay
```

For a menu shortcut, add this entry inside `~/.config/omarchy/extensions/omarchy-menu.jsonc`:

```jsonc
"setup.plugin.snowverlay": {
  "icon": "",
  "label": "Snowverlay",
  "action": "omarchy-shell shell summon io.github.punk-science-studios-inc.snowverlay '{\"settings\":true}'"
}
```

Settings are stored in `$XDG_CONFIG_HOME/snowverlay.json` (default
`~/.config/snowverlay.json`) with owner-only permissions (0600). It must be a regular
file you own; links are not followed, and files over 4 KiB are ignored. Remove the
plugin with `omarchy plugin remove io.github.punk-science-studios-inc.snowverlay`
and delete that file to erase preferences and coordinates.

## Development

The two apps are separate native implementations kept in step by shared files:

- `spec/snowverlay.json`: rules, constants and test cases both apps must pass.
- `spec/brand.json`: the winter punk.science colours.
- `i18n/en.json`: settings window copy for both apps.
- `assets/fonts/`: JetBrains Mono and Bricolage Grotesque, used by both apps.
- `omarchy/manifest.json`: the version for both apps.

Read [AGENTS.md](AGENTS.md) before changing behaviour, copy or branding.

```sh
node --test "tests/*.test.mjs"   # Omarchy rules + cross-app conformance (Node 22+)
```

Windows (PowerShell, .NET 10 SDK; the app builds and runs on Windows):

```powershell
cd windows
dotnet test tests/Snowverlay.Core.Tests -c Release
dotnet run --project src/Snowverlay -- --settings
./scripts/install-inno.ps1; ./scripts/build.ps1 -Installer -Msix   # -Msix needs the Windows SDK
./scripts/smoke-test.ps1
```

`windows/src/Snowverlay.Core` holds settings, weather, rules and simulation;
`windows/src/Snowverlay` holds the WPF renderer, tray and settings UI. Format
with `dotnet format windows/Snowverlay.slnx`. `scripts/test-installer.ps1` and `scripts/test-msix.ps1` are for
clean CI machines only.

GitHub Actions runs the spec tests on Linux, then builds, tests, packages,
installs, smoke-tests and uninstalls the Windows app.

### Releasing

1. Bump `version` in `omarchy/manifest.json` and merge to `main`.
2. Tag the current `main` HEAD with the same version, for example `git tag v0.2.1 && git push origin v0.2.1`.

The tag publishes the Windows installer as a GitHub release. CI also builds the
Microsoft Store package (artifact **Snowverlay-windows-x64-msix**); upload it to the
Partner Center submission by hand, using [windows/store/LISTING.md](windows/store/LISTING.md). It also runs
`scripts/package-omarchy.sh` and pushes the result to
[snowverlay-omarchy](https://github.com/Punk-Science-Studios-Inc/snowverlay-omarchy)
(deploy key secret `OMARCHY_DEPLOY_KEY`), so the Omarchy marketplace never sees the
Windows code. It then files (or refreshes) a `[Verify]: Snowverlay` update request on
the [Omarchy plugin marketplace](https://github.com/omacom/omarchy-plugin-marketplace)
for that package commit, using the `OMARCHY_MARKETPLACE_TOKEN` secret. A maintainer
approves each update before it is published.

## Licence

MIT. See LICENSE and THIRD-PARTY-NOTICES.md.
