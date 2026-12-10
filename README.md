# Snowwin

A little winter on your Windows desktop. Snowwin runs in the system tray and
adds click-through snowfall across every connected monitor. It is a Windows
port of [Snowmarchy](https://github.com/Punk-Science-Studios-Inc/snowmarchy).
Snowwin is a [punk.science](https://punkscience.ca) product from Punk Science
Studios Inc.

## Install and use

Requires Windows 10 1809 or newer, or Windows 11, on x64. Download the installer
from the **Windows installer** Actions run, or a tagged GitHub release. Run
`Snowwin-0.1.0-windows-x64-setup.exe`. Installation is per user and needs no
administrator access or separate .NET installation. Builds are unsigned;
Windows may show an unknown-publisher or SmartScreen prompt.

Right-click the snowflake in the system tray (it may be in the overflow menu):

- **Preview snowfall** starts 30 seconds of snow.
- **Stop snowfall** ends the current snowfall.
- **Pause automatic snowfall** stops snow and pauses checks until resumed or restarted.
- **Settings** opens weather, chance, and frequency preferences. Double-click also opens settings.
- **Start with Windows** toggles startup for the current user.
- **A punk.science product…** opens punkscience.ca in your browser.
- **Exit** closes the app and all overlays.

Weather mode checks immediately after configuration, then every 1–1,440 minutes
(default 60). Below 5 °C, it rolls the snow chance (default 50%). This checks
temperature, not actual precipitation. A successful roll chooses 2–10 minutes
and one of three densities. **Snow anyway** rolls at each interval without
network access. Chance 0 disables automatic snow. Blank coordinates pause weather mode.

Flakes accumulate at each monitor's bottom edge, up to five logical pixels,
and melt one pixel every 30 seconds. They do not collect on application windows.
Opening settings stops snow. Snow does not take keyboard focus, intercept
clicks, or appear in Alt+Tab. Idle animation windows are destroyed. Display
changes rebuild active overlays. Lock and sleep stop the current snowfall.
Exclusive fullscreen apps and security screens are outside the overlay guarantee.

Settings are stored atomically in `%LOCALAPPDATA%\Snowwin\settings.json`.
Weather mode sends coordinates rounded to two decimal places to
[Open-Meteo](https://open-meteo.com/) over HTTPS. Requests have a ten-second
timeout, an 8 KiB response cap, and no redirects. No location discovery,
telemetry, or other network features are included. The punk.science links
only open your browser. Weather failures wait for
the next interval. Uninstall from Windows Settings; preferences are retained.
Delete the settings directory yourself to erase preferences and coordinates.

## Development

Install the .NET 10 SDK. The application builds and runs on Windows.

```powershell
dotnet restore Snowwin.slnx
dotnet build Snowwin.slnx -c Release
dotnet test tests/Snowwin.Core.Tests -c Release
dotnet run --project src/Snowwin -- --settings
./scripts/build.ps1
./scripts/smoke-test.ps1
```

`src/Snowwin.Core` contains settings, weather handling, rules, and simulation.
`src/Snowwin` contains the WPF renderer, tray, and settings UI.
`tests/Snowwin.Core.Tests` uses xUnit. Format with `dotnet format Snowwin.slnx`.
Use four-space indentation, PascalCase types/members, and camelCase locals.

## Installer and CI

Run `./scripts/install-inno.ps1` to install the pinned, verified Inno Setup
compiler in `artifacts/tools/inno`. Then run `./scripts/build.ps1 -Installer`. The script
builds, tests, publishes a self-contained x64 app, and creates an installer
plus SHA-256 checksum under `artifacts/installer/`.

GitHub Actions runs on pull requests, pushes to `main`, and manual dispatch.
It builds and tests, compiles the installer, silently installs it on the
Windows runner, checks real overlay styles/bounds/rendering and the settings
window, then uninstalls it. Download **Snowwin-windows-x64-installer** from the
run's artifacts. A `v1.2.3` tag also publishes an installer release at that version.
CI installs no application on contributors' machines.

`scripts/test-installer.ps1` is for clean CI machines only. To test a published
application without installation, use `scripts/smoke-test.ps1`. Command-line
`--settings`, `--preview`, `--stop`, and `--exit` also control an existing instance.

## Licence

MIT. See LICENSE and THIRD-PARTY-NOTICES.md for the Snowmarchy attribution.
