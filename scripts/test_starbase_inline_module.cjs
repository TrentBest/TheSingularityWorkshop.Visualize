const assert = require("node:assert/strict");
const { mkdtempSync, readFileSync, rmSync, writeFileSync } = require("node:fs");
const { tmpdir } = require("node:os");
const { join, resolve } = require("node:path");
const { spawnSync } = require("node:child_process");

const htmlPath = resolve("samples/Starbase01/WebGpuRunner/index.html");
const html = readFileSync(htmlPath, "utf8");
const modules = [...html.matchAll(/<script\s+type=["']module["']\s*>([\s\S]*?)<\/script>/g)];

assert.equal(modules.length, 1, "Starbase 01 must have exactly one inline module script.");
assert.match(html, /id=["']hangar["']/, "The visitor needs an explicit hangar entry control.");
assert.match(html, /window\.starbase01=Object\.freeze/, "The host observer API must be exposed.");
assert.match(html, /setObserver:setHostObserver/, "The host must be able to provide an explicit observer frame.");
assert.match(html, /starbase01:ready/, "The host must be able to wait for WebGPU initialization.");
assert.match(html, /starbase-observer\.mjs/, "The sample must use the shared observer-frame contract.");
assert.match(html, /@builtin\(vertex_index\)/, "The shader must identify subject vertices independently of background geometry.");
assert.match(html, /camera\.subjectRotation/, "Turntable rotation must be applied in the subject transform.");
assert.match(html, /vertexIndex>=camera\.subjectStartVertex/, "The turntable transform must exclude celestial/background vertices.");

const directory = mkdtempSync(join(tmpdir(), "starbase-inline-module-"));
try {
  const modulePath = join(directory, "starbase-inline.mjs");
  writeFileSync(modulePath, modules[0][1], "utf8");
  const checked = spawnSync(process.execPath, ["--check", modulePath], { encoding: "utf8" });
  assert.equal(checked.status, 0, checked.stderr || checked.stdout || "Inline Starbase module syntax check failed.");
} finally {
  rmSync(directory, { recursive: true, force: true });
}

process.stdout.write("Starbase inline module syntax and host observer entrypoint validated.\n");
