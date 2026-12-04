import test from "node:test";
import assert from "node:assert/strict";
import { createSoldierFieldObserver, createObserverCameraUniform, SOLDIER_FIELD_SCENE_ID, SOLDIER_FIELD_COORDINATE_SPACE_ID, validateObserverState } from "./observer-api.mjs";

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

test("rejects an unsupported coordinate space and reports orthographic projection as unsupported", () => {
  const observer = createSoldierFieldObserver();
  observer.setReady(true);
  assert.equal(observer.setObserverState(state("overview", { coordinateSpaceId: "other.world" })).status, "unsupported");
  assert.equal(observer.getCapabilities().capabilities.orthographicProjection, "unsupported");
});

test("rejects a state for a different scene identity", () => {
  const observer = createSoldierFieldObserver();
  observer.setReady(true);
  assert.equal(observer.setObserverState(state("overview", { sceneId: "other.scene" })).status, "invalid");
});

test("maps identity orientation to a right-handed +X right, +Y up, +Z forward camera basis", () => {
  const uniform = createObserverCameraUniform(state());
  assert.deepEqual(Array.from(uniform.slice(4, 7)), [1, 0, 0]);
  assert.deepEqual(Array.from(uniform.slice(8, 11)), [0, 1, 0]);
  assert.deepEqual(Array.from(uniform.slice(12, 15)), [0, 0, 1]);
});

test("maps a positive quarter-turn about +Y using the [x, y, z, w] camera-local-to-world convention", () => {
  const half = Math.SQRT1_2;
  const uniform = createObserverCameraUniform(state("overview", {
    orientation: [0, half, 0, half]
  }));
  const close = (actual, expected) => assert.ok(Math.abs(actual - expected) < 1e-6, `expected ${actual} ≈ ${expected}`);
  [0, 0, -1].forEach((value, i) => close(uniform[4 + i], value));
  [0, 1, 0].forEach((value, i) => close(uniform[8 + i], value));
  [1, 0, 0].forEach((value, i) => close(uniform[12 + i], value));
});

test("viewport resize preserves observer identity and pose while updating perspective aspect", () => {
  const observer = createSoldierFieldObserver();
  observer.setReady(true);
  const initial = state("overview");
  assert.equal(observer.setObserverState(initial).accepted, true);
  const resized = state("overview", { viewport: { width: 1600, height: 900 } });
  assert.equal(observer.setObserverState(resized).accepted, true);
  const snapshot = observer.getObserverState("overview");
  assert.equal(snapshot.observerId, "overview");
  assert.deepEqual(snapshot.position, initial.position);
  assert.deepEqual(snapshot.orientation, initial.orientation);
  const aspect = createObserverCameraUniform(snapshot)[17];
  assert.ok(Math.abs(aspect - (1600 / 900)) < 1e-6, `expected ${aspect} ≈ ${1600 / 900}`);
});
