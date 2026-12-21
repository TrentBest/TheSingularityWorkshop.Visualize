import assert from "node:assert/strict";
import { createServer } from "node:http";
import { readFile, mkdir, stat, writeFile } from "node:fs/promises";
import { extname, resolve, sep } from "node:path";
import { pathToFileURL } from "node:url";

const root = resolve(process.cwd());
const fixture = resolve(process.env.VISUALIZER_FRAME_SUBMISSION ?? "./artifacts/visualizer-frame-submission.json");
const outputDirectory = resolve(process.env.VISUALIZER_BROWSER_PROOF_DIR ?? "./artifacts/browser-webgpu-proof");
const expectedSource = process.env.VISUALIZER_EXPECTED_SOURCE ?? "visualize.browser-frame-proof @ 2";
const expectedDrawCount = Number(process.env.VISUALIZER_EXPECTED_DRAW_COUNT ?? 3);
const expectedIndexCount = Number(process.env.VISUALIZER_EXPECTED_INDEX_COUNT ?? 9);
assert.ok(Number.isSafeInteger(expectedDrawCount) && expectedDrawCount > 0, "Expected draw count must be a positive safe integer.");
assert.ok(Number.isSafeInteger(expectedIndexCount) && expectedIndexCount > 0, "Expected index count must be a positive safe integer.");
const playwrightEntry = process.env.PLAYWRIGHT_MODULE_PATH;
assert.ok(playwrightEntry, "PLAYWRIGHT_MODULE_PATH must point to the installed Playwright ESM entry.");
const { chromium } = await import(pathToFileURL(playwrightEntry).href);
await mkdir(outputDirectory, { recursive: true });

const mimeTypes = new Map([
  [".html", "text/html; charset=utf-8"],
  [".mjs", "text/javascript; charset=utf-8"],
  [".js", "text/javascript; charset=utf-8"],
  [".json", "application/json; charset=utf-8"]
]);
const server = createServer(async (request, response) => {
  try {
    const pathname = decodeURIComponent(new URL(request.url, "http://localhost").pathname);
    const filePath = resolve(root, "." + pathname);
    if (filePath !== root && !filePath.startsWith(root + sep)) {
      response.writeHead(403).end("Forbidden");
      return;
    }
    const bytes = await readFile(filePath);
    response.writeHead(200, { "content-type": mimeTypes.get(extname(filePath)) ?? "application/octet-stream" });
    response.end(bytes);
  } catch {
    response.writeHead(404).end("Not found");
  }
});
await new Promise((resolveListen, reject) => {
  server.once("error", reject);
  server.listen(8765, "127.0.0.1", resolveListen);
});

let browser;
try {
  browser = await chromium.launch({
    headless: true,
    args: [
      "--enable-unsafe-webgpu",
      "--enable-unsafe-swiftshader",
      "--enable-features=Vulkan",
      "--enable-gpu",
      "--use-angle=swiftshader",
      "--use-vulkan=swiftshader",
      "--use-webgpu-adapter=swiftshader"
    ]
  });
  const page = await browser.newPage({ viewport: { width: 1440, height: 1000 }, deviceScaleFactor: 1 });
  const pageErrors = [];
  page.on("pageerror", error => pageErrors.push(error.message));
  await page.goto("http://127.0.0.1:8765/samples/ArrayFirstWorkload/WebGpuRunner/visualizer-frame.html", { waitUntil: "networkidle" });
  await page.locator("#submission").setInputFiles(fixture);
  const renderButton = page.getByRole("button", { name: "Render all commands" });
  await page.waitForFunction(() => {
    const button = document.querySelector("#render");
    const status = document.querySelector("#status")?.textContent ?? "";
    return (button && !button.disabled) || status.startsWith("Submission rejected:");
  }, null, { timeout: 30000 });
  const submissionStatus = await page.locator("#status").textContent();
  assert.equal(await renderButton.isEnabled(), true, "Browser rejected the C# fixture: " + submissionStatus);
  await renderButton.click();
  await page.waitForFunction(() => {
    const status = document.querySelector("#status")?.textContent ?? "";
    return status.startsWith("SUBMITTED") || status.startsWith("Render failed:");
  }, null, { timeout: 30000 });
  const renderStatus = await page.locator("#status").textContent();
  assert.ok(renderStatus?.startsWith("SUBMITTED"), "Browser WebGPU render failed: " + renderStatus);
  assert.deepEqual(pageErrors, [], "The browser host raised an uncaught page error.");

  const canvas = page.locator("#surface");
  const screenshotPath = resolve(outputDirectory, "visualizer-frame-webgpu.png");
  await canvas.screenshot({ path: screenshotPath });
  const screenshot = await stat(screenshotPath);
  assert.ok(screenshot.size > 1024, "The browser canvas screenshot is unexpectedly small.");

  const evidence = await page.evaluate(() => ({
    userAgent: navigator.userAgent,
    secureContext: isSecureContext,
    webGpuAvailable: Boolean(navigator.gpu),
    canvasWidth: document.querySelector("#surface").width,
    canvasHeight: document.querySelector("#surface").height,
    status: document.querySelector("#status").textContent
  }));
  assert.equal(evidence.webGpuAvailable, true);
  assert.ok(evidence.status.includes("source: " + expectedSource), "Unexpected source provenance: " + evidence.status);
  assert.ok(evidence.status.includes("ordered draw calls: " + expectedDrawCount), "Unexpected ordered draw count: " + evidence.status);
  assert.ok(evidence.status.includes("total indices: " + expectedIndexCount), "Unexpected index count: " + evidence.status);
  await writeFile(resolve(outputDirectory, "browser-proof.json"), JSON.stringify({
    schema: "visualize.browser-webgpu-smoke.v1",
    fixture: fixture.split(/[\\/]/).at(-1),
    expectedSource,
    expectedDrawCount,
    expectedIndexCount,
    screenshot: "visualizer-frame-webgpu.png",
    screenshotBytes: screenshot.size,
    ...evidence
  }, null, 2) + "\n");
  console.log("BROWSER_WEBGPU_PIXEL_CAPTURE=" + screenshotPath);
  console.log("BROWSER_WEBGPU_EVIDENCE=" + resolve(outputDirectory, "browser-proof.json"));
  console.log(evidence.status);
} finally {
  await browser?.close();
  await new Promise(resolveClose => server.close(resolveClose));
}
