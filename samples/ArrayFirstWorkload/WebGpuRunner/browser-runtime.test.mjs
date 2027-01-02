import test from "node:test";
import assert from "node:assert/strict";
import { createVisualizerBrowserRuntime } from "./browser-runtime.mjs";

function deferred() {
  let resolve;
  const promise = new Promise(r => { resolve = r; });
  return { promise, resolve };
}

function harness() {
  const devices = [];
  const backends = [];
  const configured = [];
  const contexts = {
    configure(options) { configured.push(options); },
    unconfigure() {},
    getCurrentTexture() { return { width: canvas.width, height: canvas.height }; }
  };
  const canvas = {
    width: 320, height: 180, clientWidth: 320, clientHeight: 180,
    getContext(kind) { assert.equal(kind, "webgpu"); return contexts; },
    getBoundingClientRect() { return { width: this.clientWidth, height: this.clientHeight }; }
  };
  const gpu = {
    async requestAdapter() {
      return { async requestDevice() {
        const lost = deferred();
        const device = { lost: lost.promise, lostControl: lost, destroyCount: 0,
          destroy() { this.destroyCount += 1; } };
        devices.push(device);
        return device;
      } };
    },
    getPreferredCanvasFormat() { return "rgba8unorm"; }
  };
  const backendFactory = ({ device, context, format }) => {
    const backend = {
      device, context, format, rendered: [], renderedObservers: [], disposedCount: 0,
      async render(frame) {
        this.rendered.push(frame.source.sourceRevision);
        this.renderedObservers.push(frame.observer?.observerRevision ?? null);
        return { drawCalls: 1 };
      },
      dispose() { this.disposedCount += 1; }
    };
    backends.push(backend);
    return backend;
  };
  let resizeCallback = null;
  let disconnected = 0;
  const resizeObserverFactory = callback => {
    resizeCallback = callback;
    return { observe() {}, disconnect() { disconnected += 1; } };
  };
  const parseSubmission = value => Object.freeze({
    schema: "test",
    source: Object.freeze({ sourceId: "runtime-test", sourceRevision: value.revision }),
    observer: value.observerRevision == null
      ? null
      : Object.freeze({ observerId: value.observerId, observerRevision: value.observerRevision })
  });
  const runtime = createVisualizerBrowserRuntime({
    canvas, gpu, backendFactory, parseSubmission, resizeObserverFactory,
    getPixelRatio: () => 2
  });
  return {
    runtime, canvas, devices, backends, configured,
    get resizeCallback() { return resizeCallback; },
    get disconnected() { return disconnected; }
  };
}

test("initializes a host-owned device and submits immutable frames through the ordered controller", async () => {
  const h = harness();
  await h.runtime.initialize();
  assert.equal(h.runtime.state, "ready");
  assert.equal(h.devices.length, 1);
  assert.equal(h.configured[0].format, "rgba8unorm");
  const identity = [1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1];
  const observer = h.runtime.setObserverSample({
    observerId: "minekeeper-operator", observerRevision: 3,
    observerPosition: [0, 2, 5], viewMatrix: [...identity], projectionMatrix: [...identity]
  });
  assert.equal(h.runtime.observerSample, observer);
  assert.equal(Object.isFrozen(observer), true);
  h.runtime.clearObserverSample();
  assert.equal(h.runtime.observerSample, null);
  const result = await h.runtime.submit({ revision: 7 });
  assert.equal(result.sourceRevision, 7);
  assert.deepEqual(h.backends[0].rendered, [7]);
  await h.runtime.dispose();
  assert.equal(h.backends[0].disposedCount, 1);
  assert.equal(h.devices[0].destroyCount, 1);
  assert.equal(h.runtime.state, "disposed");
});

test("submits successive source revisions with the host observer revision current at each submission", async () => {
  const h = harness();
  await h.runtime.initialize();
  const identity = [1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1];

  h.runtime.setObserverSample({
    observerId: "capsule-clinic/front",
    observerRevision: 11,
    observerPosition: [0, 0, 5],
    viewMatrix: [...identity],
    projectionMatrix: [...identity]
  });
  const first = await h.runtime.submit({
    revision: 42,
    observerId: "capsule-clinic/front",
    observerRevision: 11
  });

  h.runtime.setObserverSample({
    observerId: "capsule-clinic/front",
    observerRevision: 12,
    observerPosition: [0, 0, 4],
    viewMatrix: [...identity],
    projectionMatrix: [...identity]
  });
  const second = await h.runtime.submit({
    revision: 43,
    observerId: "capsule-clinic/front",
    observerRevision: 12
  });

  assert.deepEqual([first.sourceRevision, second.sourceRevision], [42, 43]);
  assert.deepEqual(h.backends[0].rendered, [42, 43]);
  assert.deepEqual(h.backends[0].renderedObservers, [11, 12]);
  await h.runtime.dispose();
});

test("resizes the canvas in device pixels and observes later layout changes", async () => {
  const h = harness();
  h.runtime.observeSize();
  await h.runtime.initialize();
  assert.equal(h.canvas.width, 640);
  assert.equal(h.canvas.height, 360);
  h.canvas.clientWidth = 500;
  h.canvas.clientHeight = 250;
  h.resizeCallback();
  assert.equal(h.canvas.width, 1000);
  assert.equal(h.canvas.height, 500);
  await h.runtime.dispose();
  assert.equal(h.disconnected, 1);
});

test("recreates the device, backend, and frame controller after device loss", async () => {
  const h = harness();
  await h.runtime.initialize();
  h.devices[0].lostControl.resolve({ message: "synthetic device loss" });
  for (let attempt = 0; attempt < 50 && h.devices.length < 2; attempt++) {
    await new Promise(resolve => setImmediate(resolve));
  }
  assert.equal(h.devices.length, 2);
  assert.equal(h.backends.length, 2);
  assert.equal(h.backends[0].disposedCount, 1);
  assert.equal(h.devices[0].destroyCount, 1);
  assert.equal(h.runtime.state, "ready");
  const result = await h.runtime.submit({ revision: 8 });
  assert.equal(result.sourceRevision, 8);
  assert.deepEqual(h.backends[1].rendered, [8]);
  await h.runtime.dispose();
  assert.equal(h.backends[1].disposedCount, 1);
});

test("concurrent disposal calls share completion and reject later submissions", async () => {
  const h = harness();
  await h.runtime.initialize();
  await Promise.all([h.runtime.dispose(), h.runtime.dispose()]);
  assert.equal(h.runtime.state, "disposed");
  assert.equal(h.backends[0].disposedCount, 1);
  await assert.rejects(h.runtime.submit({ revision: 9 }), /disposed/);
});
