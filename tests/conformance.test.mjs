// Checks that the Windows and Omarchy apps use the same brand colours and settings copy.
// Sources of truth: spec/brand.json for colours and i18n/en.json for settings text.
import { test } from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";

const root = new URL("../", import.meta.url);
const read = path => readFileSync(new URL(path, root), "utf8");
const brand = JSON.parse(read("spec/brand.json"));
const strings = JSON.parse(read("i18n/en.json"));
const windowsXaml = read("windows/src/Snowverlay/App.xaml");
const windowsSettings = read("windows/src/Snowverlay/SettingsWindow.xaml") + read("windows/src/Snowverlay/SettingsWindow.xaml.cs");
const omarchyBrand = read("omarchy/Brand.js");
const omarchySettings = read("omarchy/SettingsWindow.qml");
const camel = key => key[0].toLowerCase() + key.slice(1);

test("Windows uses every brand colour from spec/brand.json", () => {
  for (const [key, hex] of Object.entries(brand.colors))
    assert.ok(windowsXaml.includes(`x:Key="${key}" Color="${hex}"`), `App.xaml must define ${key} as ${hex}`);
});

test("Omarchy uses every brand colour from spec/brand.json", () => {
  for (const [key, hex] of Object.entries(brand.colors))
    assert.ok(omarchyBrand.includes(`const ${camel(key)} = "${hex}"`), `Brand.js must define ${camel(key)} as ${hex}`);
});

test("both apps link to the brand website", () => {
  assert.ok(omarchyBrand.includes(`const website = "${brand.website}"`), "Brand.js website");
  assert.ok(read("windows/src/Snowverlay/Brand.cs").includes(`"${brand.website}"`), "Brand.cs website");
  assert.ok(windowsSettings.includes(`NavigateUri="${brand.website}"`), "SettingsWindow.xaml website");
});

test("both settings windows show every shared string", () => {
  for (const [key, text] of Object.entries(strings)) {
    assert.ok(omarchySettings.includes(`"${key}"`), `SettingsWindow.qml must use ${key}`);
    assert.ok(windowsSettings.includes(text), `Windows settings must show ${key}: ${text}`);
  }
});
