# Snowverlay for Omarchy

A little winter on your desktop. Snowverlay adds unobtrusive click-through
snowfall to every connected monitor in Omarchy's Quattro shell. Flakes collect at
the bottom edge of each screen, up to five logical pixels, and melt one pixel every
30 seconds. Snowverlay is a [punk.science](https://punkscience.ca) product from
Punk Science Studios Inc.

This repository is the published Omarchy plugin. It is generated from
[Punk-Science-Studios-Inc/snowverlay](https://github.com/Punk-Science-Studios-Inc/snowverlay)
on each release; report issues and send changes there.

## Install

Requires Omarchy 4.5 or newer with the Quattro shell. Weather mode uses
`/usr/bin/curl` (8.4 or newer).

```sh
omarchy plugin add https://github.com/Punk-Science-Studios-Inc/snowverlay-omarchy --enable
```

To install from a local copy of this repository, run these commands from its root:

```sh
plugin=io.github.punk-science-studios-inc.snowverlay
destination="$HOME/.config/omarchy/plugins/$plugin"
mkdir -p "$destination"
cp -R . "$destination/"
rm -rf "$destination/.git"
omarchy-shell shell rescanPlugins
omarchy plugin enable "$plugin"
```

After copying an update over a local installation, run `omarchy restart shell` to
clear cached QML components.

## Use

Open settings, preview 30 seconds of snow, or end a snowfall early:

```sh
omarchy-shell shell summon io.github.punk-science-studios-inc.snowverlay '{"settings":true}'
omarchy-shell shell summon io.github.punk-science-studios-inc.snowverlay '{}'
omarchy-shell shell hide io.github.punk-science-studios-inc.snowverlay
```

For a menu shortcut, add this entry inside `~/.config/omarchy/extensions/omarchy-menu.jsonc`.
It opens the settings window from **Setup → Plugins → Snowverlay**.

```jsonc
"setup.plugin.snowverlay": {
  "icon": "",
  "label": "Snowverlay",
  "action": "omarchy-shell shell summon io.github.punk-science-studios-inc.snowverlay '{\"settings\":true}'"
}
```

- **Weather mode** checks as soon as both coordinates are set, then at the configured
  frequency. Below 5 °C, each check rolls the snow chance. This checks temperature,
  not actual precipitation. Leave either coordinate blank to pause weather checks.
- **Snow anyway** rolls at the configured frequency without network access.
- **Frequency** defaults to 60 minutes; enter a whole number from 1 to 1,440.
- **Snow chance** defaults to 50%; 0% disables automatic snow. A successful roll picks
  2–10 minutes of snow and one of three densities.
- **When snow ends**, flakes already falling land, then the snow fades out over three
  seconds. Hiding the plugin ends it at once.

## Data and network

Settings and any entered coordinates are stored in `$XDG_CONFIG_HOME/snowverlay.json`,
defaulting to `~/.config/snowverlay.json`. The file is owner-only (mode 0600): each save
writes a new 0600 file and renames it into place, and a valid file with other permissions is
rewritten that way on startup. Snowverlay never follows links for this file: it reads and
saves it only if it is a regular file you own (or absent), and ignores files over 4 KiB
without reading them. Weather mode rounds coordinates to two decimal places and sends them to
`https://api.open-meteo.com/v1/forecast` for the current temperature, using curl directly
with HTTPS, a 10-second timeout, an 8 KiB response limit and no redirects. No location
discovery, telemetry or other network features are included; the punk.science link only
opens your browser.

## Remove

Run `omarchy plugin remove io.github.punk-science-studios-inc.snowverlay`. Delete the
settings file described above to also erase saved preferences and coordinates.

## Licence

MIT. See LICENSE and THIRD-PARTY-NOTICES.md.
