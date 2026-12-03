import test from "node:test";
import assert from "node:assert/strict";
import { createSoldierFieldObserver, SOLDIER_FIELD_SCENE_ID, SOLDIER_FIELD_COORDINATE_SPACE_ID, validateObserverState } from "./observer-api.mjs";

const state = (observerId = "overview", overrides = {}) => ({
  schemaVersion: 1,
  sceneId: SOLDIER_FIELD_SCENE_ID,
  coordinateSpaceId: SOLDIER_FIELD_COORDINATE_SPACE_ID,
  observerId,
  position: [0, 0.95, -8],
  orientation: [0, 0, 0, 1],
  projection: { kind: "perspective", verticalFieldOfViewRadians: 0.86, near: 0.1, far: 1000 },
  viewport: { width: 1280, height: 800 },
  ...overrides
});

test("validates finite pose, normalized orientation, projection, and viewport", () => {
  assert.equal(validateObserverState(state()).valid, true);
  assert.equal(validateObserverState(state("overview", { orientation: [0, 0, 0, 2] })).valid, false);
  assert.equal(validateObserverState(state("overview", { position: [0, NaN, 0] })).valid, false);
  assert.equal(validateObserverState(state("overview", { viewport: { width: 0, height: 800 } })).valid, false);
  assert.equal(validateObserverState(state("overview", { projection: { kind: "perspective", verticalFieldOfViewRadians: 0, near: 1, far: 0 } })).valid, false);
});

test("fails closed before device readiness and rejects malformed updates without applying", () => {
  let applied = 0;
  const observer = createSoldierFieldObserver({ apply: () => applied++ });
  assert.equal(observer.getCapabilities().status, "not-ready");
  assert.equal(observer.setObserverState(state()).status, "not-ready");
  observer.setReady(true);
  assert.equal(observer.setObserverState(state("bad", { orientation: [0, 0, 0, 2] })).status, "invalid");
  assert.equal(applied, 0);
  assert.equal(observer.getObserverState("bad"), null);
});

test("keeps independent observer snapshots for one stable scene", () => {
  const applied = [];
  const observer = createSoldierFieldObserver({ apply: value => applied.push(value.observerId) });
  observer.setReady(true);
  assert.equal(observer.setObserverState(state("overview")).accepted, true);
  assert.equal(observer.setObserverState(state("close-up", { position: [1, 1, -3] })).accepted, true);
  assert.equal(observer.getCapabilities().observerCount, 2);
  assert.equal(observer.selectObserver("overview").accepted, true);
  assert.deepEqual(applied, ["overview", "close-up", "overview"]);
  assert.equal(observer.getObserverState("close-up").position[2], -3);
});

test("rejects an unsupported coordinate space and reports orthographic projection as unsupported", () => {\n  const observer = createSoldierFieldObserver();\n  observer.setReady(true);\n  assert.equal(observer.setObserverState(state("overview", { coordinateSpaceId: "other.world" })).status, "unsupported");\n  assert.equal(observer.getCapabilities().capabilities.orthographicProjection, "unsupported");\n});\n\ntest("rejects a state for a different scene identity", () => {
  const observer = createSoldierFieldObserver();
  observer.setReady(true);
  assert.equal(observer.setObserverState(state("overview", { sceneId: "other.scene" })).status, "invalid");
});
