// Runs the Omarchy settings-file scripts in omarchy/Snow.js against real files.
// Neither script may follow links, read past the size limit or change an existing file's mode.
import { test } from "node:test";
import assert from "node:assert/strict";
import { spawnSync, execFileSync } from "node:child_process";
import {
  mkdtempSync, rmSync, writeFileSync, readFileSync, statSync, symlinkSync, linkSync, mkdirSync,
  chmodSync, readdirSync, lstatSync
} from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";

const source = readFileSync(new URL("../omarchy/Snow.js", import.meta.url), "utf8").replace(/^\.pragma library$/m, "");
const Snow = new Function(`${source}\nreturn { readSettingsScript, saveSettingsScript, settingsMaxLength }`)();
const shells = ["/usr/bin/sh", "/bin/bash"];
const valid = '{\n  "snowAnyway": true\n}\n';

function run(shell, script, path, arg) {
  const result = spawnSync(shell, ["-c", script, "snowverlay", path, arg], { encoding: "utf8" });
  return { code: result.status, out: result.stdout };
}
const read = (shell, path) => run(shell, Snow.readSettingsScript, path, String(Snow.settingsMaxLength));
const save = (shell, path, text) => run(shell, Snow.saveSettingsScript, path, text);
const mode = path => statSync(path).mode & 0o777;

for (const shell of shells) {
  test(`settings file scripts under ${shell}`, async (t) => {
    const dir = mkdtempSync(join(tmpdir(), "snowverlay-settings-"));
    const path = join(dir, "snowverlay.json");
    const other = join(dir, "other.json");
    const reset = () => {
      for (const name of readdirSync(dir)) rmSync(join(dir, name), { recursive: true, force: true });
      writeFileSync(other, "other\n", { mode: 0o644 });
      chmodSync(other, 0o644);
    };
    try {
      await t.test("absent file", () => {
        reset();
        assert.equal(read(shell, path).code, 3);
      });
      await t.test("owner-only file is read", () => {
        reset();
        writeFileSync(path, valid, { mode: 0o600 });
        assert.deepEqual(read(shell, path), { code: 0, out: valid });
      });
      await t.test("other modes are read and reported", () => {
        reset();
        writeFileSync(path, valid);
        chmodSync(path, 0o644);
        assert.deepEqual(read(shell, path), { code: 10, out: valid });
      });
      await t.test("limit-sized file is read; larger files are not", () => {
        reset();
        writeFileSync(path, "x".repeat(Snow.settingsMaxLength), { mode: 0o600 });
        assert.equal(read(shell, path).out.length, Snow.settingsMaxLength);
        writeFileSync(path, "x".repeat(1024 * 1024), { mode: 0o600 });
        assert.deepEqual(read(shell, path), { code: 4, out: "" });
      });
      await t.test("links, directories and FIFOs are refused", () => {
        reset();
        symlinkSync(other, path);
        assert.deepEqual(read(shell, path), { code: 4, out: "" });
        reset();
        symlinkSync(join(dir, "missing"), path);
        assert.equal(read(shell, path).code, 4);
        reset();
        mkdirSync(path);
        assert.equal(read(shell, path).code, 4);
        reset();
        execFileSync("mkfifo", [path]);
        assert.equal(read(shell, path).code, 4);
      });
      await t.test("save creates an owner-only file", () => {
        reset();
        assert.equal(save(shell, path, valid).code, 0);
        assert.equal(readFileSync(path, "utf8"), valid);
        assert.equal(mode(path), 0o600);
        assert.deepEqual(readdirSync(dir).sort(), ["other.json", "snowverlay.json"]);
      });
      await t.test("save replaces a file without changing linked inodes", () => {
        reset();
        linkSync(other, path);
        assert.equal(save(shell, path, valid).code, 0);
        assert.equal(readFileSync(path, "utf8"), valid);
        assert.equal(mode(path), 0o600);
        assert.equal(readFileSync(other, "utf8"), "other\n");
        assert.equal(mode(other), 0o644);
      });
      await t.test("save refuses links and directories", () => {
        reset();
        symlinkSync(other, path);
        assert.equal(save(shell, path, valid).code, 4);
        assert.ok(lstatSync(path).isSymbolicLink());
        assert.equal(readFileSync(other, "utf8"), "other\n");
        assert.equal(mode(other), 0o644);
        reset();
        mkdirSync(path);
        assert.equal(save(shell, path, valid).code, 4);
        assert.deepEqual(readdirSync(dir).sort(), ["other.json", "snowverlay.json"]);
      });
      await t.test("save keeps text exactly", () => {
        reset();
        const text = '{\n  "a": "%s \\\\n $HOME `x` é"\n}\n';
        assert.equal(save(shell, path, text).code, 0);
        assert.equal(readFileSync(path, "utf8"), text);
        assert.deepEqual(read(shell, path), { code: 0, out: text });
      });
    } finally {
      rmSync(dir, { recursive: true, force: true });
    }
  });
}
