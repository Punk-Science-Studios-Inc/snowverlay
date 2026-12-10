// Checks that scripts/package-omarchy.sh produces a complete Omarchy plugin with no Windows code.
import { test } from "node:test";
import assert from "node:assert/strict";
import { execFileSync } from "node:child_process";
import { mkdtempSync, readdirSync, rmSync, writeFileSync, mkdirSync, existsSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";

const root = fileURLToPath(new URL("..", import.meta.url));

function files(dir, prefix = "") {
  return readdirSync(dir, { withFileTypes: true }).flatMap((entry) =>
    entry.isDirectory() ? files(join(dir, entry.name), `${prefix}${entry.name}/`) : [`${prefix}${entry.name}`]);
}

test("package contains the plugin, shared copy, fonts and licences only", () => {
  const dest = mkdtempSync(join(tmpdir(), "snowverlay-omarchy-"));
  try {
    mkdirSync(join(dest, ".git"));
    writeFileSync(join(dest, ".git", "HEAD"), "keep");
    writeFileSync(join(dest, "stale.txt"), "remove");
    execFileSync("bash", [join(root, "scripts/package-omarchy.sh"), dest]);

    assert.ok(existsSync(join(dest, ".git", "HEAD")), ".git is kept");
    const packaged = files(dest).filter((file) => !file.startsWith(".git/")).sort();
    for (const required of [
      "manifest.json", "README.md", "LICENSE", "THIRD-PARTY-NOTICES.md", "preview.png",
      "Service.qml", "Overlay.qml", "SettingsWindow.qml", "Snowfall.qml", "Snow.js", "Brand.js",
      "i18n/en.json",
      "assets/fonts/JetBrainsMono-Regular.ttf", "assets/fonts/JetBrainsMono-Bold.ttf",
      "assets/fonts/BricolageGrotesque-ExtraBold.ttf",
      "licenses/JetBrainsMono-OFL.txt", "licenses/BricolageGrotesque-OFL.txt",
    ]) assert.ok(packaged.includes(required), `package must include ${required}`);
    assert.ok(!packaged.includes("stale.txt"), "old files are removed");
    for (const file of packaged) {
      assert.ok(!/^(windows|spec|tests|scripts|\.github)\//.test(file), `package must not include ${file}`);
      assert.ok(!/\.(cs|csproj|xaml|ps1|iss|slnx)$/i.test(file), `package must not include ${file}`);
      assert.ok(!/(^|\/)(install|installer|setup|uninstall)(\.[^/]*)?$/i.test(file), `${file} is an installer name`);
    }
  } finally {
    rmSync(dest, { recursive: true, force: true });
  }
});
