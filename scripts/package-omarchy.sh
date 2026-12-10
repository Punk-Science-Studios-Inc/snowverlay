#!/usr/bin/env bash
# Assembles the Omarchy plugin into DEST: omarchy/ plus the shared copy, fonts and licences.
# DEST keeps its .git directory; everything else is replaced. Windows code is never included.
set -euo pipefail
dest="${1:?usage: scripts/package-omarchy.sh DEST}"
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
mkdir -p "$dest"
find "$dest" -mindepth 1 -maxdepth 1 ! -name .git -exec rm -rf {} +
cp -R "$root/omarchy/." "$dest/"
cp -R "$root/i18n" "$dest/i18n"
mkdir -p "$dest/assets" "$dest/licenses"
cp -R "$root/assets/fonts" "$dest/assets/fonts"
cp "$root/LICENSE" "$dest/LICENSE"
cp "$root/licenses/JetBrainsMono-OFL.txt" "$root/licenses/BricolageGrotesque-OFL.txt" "$dest/licenses/"
