#!/usr/bin/env node
"use strict";

const fs = require("node:fs");
const path = require("node:path");

const root = path.resolve(process.argv[2] ?? "_site");
if (!fs.existsSync(root) || !fs.statSync(root).isDirectory()) {
  throw new Error(`Published site directory does not exist: ${root}`);
}

const runtimeExtensions = new Set([".html", ".js", ".mjs"]);
const rules = [
  ["Three.js global", /\bTHREE\s*\./i],
  ["Babylon.js global", /\bBABYLON\s*\./],
  ["A-Frame global", /\bAFRAME\s*\./],
  ["PixiJS global", /\bPIXI\s*\./],
  ["Cesium global", /\bCesium\s*\./],
  ["PlayCanvas global", /\bpc\.Application\b/],
  ["Unity runtime", /\b(?:UnityLoader|createUnityInstance)\b/],
  [
    "third-party renderer package import",
    /(?:from\s*|import\s*\(\s*|import\s*)["'](?:three(?:\/[^"']*)?|three-stdlib|@react-three\/[^"']+|babylonjs(?:\/[^"']*)?|@babylonjs\/[^"']+|playcanvas|cesium|aframe|pixi\.js|phaser|regl|ogl|luma\.gl)(?:\/[^"']*)?["']/i,
  ],
  [
    "third-party renderer CDN",
    /(?:cdn\.jsdelivr\.net\/npm\/three|unpkg\.com\/three|cdnjs\.cloudflare\.com\/ajax\/libs\/three|threejs\.org|cdn\.babylonjs\.com|cdn\.playcanvas\.com)/i,
  ],
];

function collect(directory, result = []) {
  for (const entry of fs.readdirSync(directory, { withFileTypes: true })) {
    const fullPath = path.join(directory, entry.name);
    if (entry.isDirectory()) collect(fullPath, result);
    else if (entry.isFile() && runtimeExtensions.has(path.extname(entry.name).toLowerCase())) {
      result.push(fullPath);
    }
  }
  return result;
}

const violations = [];
const files = collect(root);
for (const file of files) {
  const source = fs.readFileSync(file, "utf8");
  const lines = source.split(/\r?\n/);
  for (const [label, pattern] of rules) {
    for (let index = 0; index < lines.length; index += 1) {
      if (pattern.test(lines[index])) {
        violations.push(`${path.relative(root, file)}:${index + 1}: ${label}`);
      }
    }
  }
}

if (violations.length > 0) {
  console.error("Published runtime contains a prohibited external rendering engine/framework:");
  for (const violation of violations) console.error(` - ${violation}`);
  process.exitCode = 1;
} else {
  console.log(`Workshop renderer policy passed: inspected ${files.length} published HTML/JS runtime files; no prohibited third-party renderer imports or globals found.`);
}
