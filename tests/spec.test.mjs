// Runs the shared cases in spec/snowverlay.json against the Omarchy rules in omarchy/Snow.js.
// Windows runs the same cases in windows/tests/Snowverlay.Core.Tests/SpecTests.cs.
import { test } from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";

const root = new URL("../", import.meta.url);
const spec = JSON.parse(readFileSync(new URL("spec/snowverlay.json", root), "utf8"));
const source = readFileSync(new URL("omarchy/Snow.js", root), "utf8").replace(/^\.pragma library$/m, "");
const Snow = new Function(`${source}
return { coldBelowCelsius, defaultProbability, defaultFrequencyMinutes, maximumFrequencyMinutes,
  settingsMaxLength, weatherTimeoutSeconds, weatherMaxBytes, preview, snowfallRange, simulation,
  settings, weatherUrl, temperature, isCold, snowfall, overlayOptions }`)();
const expand = text => text.replace(/PAD(\d+)/g, (_, count) => " ".repeat(Number(count)));

test("constants match spec", () => {
  const rules = spec.rules;
  assert.equal(Snow.coldBelowCelsius, rules.coldBelowCelsius);
  assert.equal(Snow.defaultProbability, rules.defaultProbability);
  assert.equal(Snow.defaultFrequencyMinutes, rules.defaultFrequencyMinutes);
  assert.equal(Snow.maximumFrequencyMinutes, rules.maximumFrequencyMinutes);
  assert.equal(Snow.settingsMaxLength, rules.settingsMaxLength);
  assert.equal(Snow.weatherTimeoutSeconds, rules.weatherTimeoutSeconds);
  assert.equal(Snow.weatherMaxBytes, rules.weatherMaxBytes);
  assert.deepEqual(Snow.preview, rules.preview);
  assert.deepEqual(Snow.snowfallRange, rules.snowfall);
  assert.deepEqual(Snow.simulation, rules.simulation);
  assert.deepEqual(Snow.overlayOptions("{}"), rules.preview);
});

test("isCold cases", () => {
  for (const item of spec.cases.isCold)
    assert.equal(Snow.isCold(Number(item.celsius)), item.expect, `isCold(${item.celsius})`);
});

test("snowfall cases", () => {
  for (const item of spec.cases.snowfall) {
    const values = [...item.random];
    assert.deepEqual(Snow.snowfall(item.probability, () => values.shift()), item.expect, JSON.stringify(item));
  }
});

test("settings cases", () => {
  for (const item of spec.cases.settings)
    assert.deepEqual(Snow.settings(expand(item.text)), item.expect, item.text);
});

test("weather URL cases", () => {
  for (const item of spec.cases.weatherUrl)
    assert.equal(Snow.weatherUrl(item.settings), item.expect, JSON.stringify(item.settings));
});

test("temperature cases", () => {
  for (const item of spec.cases.temperature) {
    const actual = Snow.temperature(`${expand(item.body)}\n${item.status}`);
    assert.deepEqual(Number.isNaN(actual) ? null : actual, item.expect, item.body.slice(0, 60));
  }
});
