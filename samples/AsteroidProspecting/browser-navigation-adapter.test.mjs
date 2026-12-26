import test from "node:test";
import assert from "node:assert/strict";
import { createAsteroidProspectingBrowserInputAdapter } from "./browser-navigation-adapter.mjs";

class PointerTarget extends EventTarget {
  captures = new Set();
  focusCalls = 0;
  focus() { this.focusCalls++; }
  setPointerCapture(id) { this.captures.add(id); }
  hasPointerCapture(id) { return this.captures.has(id); }
  releasePointerCapture(id) { this.captures.delete(id); }
}

function dispatch(target, type, values = {}) {
  const event = new Event(type, { cancelable: true });
  for (const [key, value] of Object.entries(values)) {
    Object.defineProperty(event, key, { configurable: true, value });
  }
  target.dispatchEvent(event);
  return event;
}

test("keyboard movement maps to the source-neutral FSM_UserIO move intent", () => {
  const target = new PointerTarget(), interactions = [];
  const adapter = createAsteroidProspectingBrowserInputAdapter({
    onInteraction: value => interactions.push(value), now: () => 1000
  }).attach(target);
  const down = dispatch(target, "keydown", { code: "KeyW", repeat: false });
  assert.equal(down.defaultPrevented, true);
  assert.equal(interactions.length, 1);
  assert.equal(interactions[0].intent.name, "workshop.navigation.move");
  assert.equal(interactions[0].observation.source, "keyboard");
  assert.equal(interactions[0].payload.schema, "fsm-userio.first-person-navigation.v1");
  assert.deepEqual(interactions[0].payload.data, {
    Forward: 1, Strafe: 0, YawDegrees: 0, PitchDegrees: 0
  });
  dispatch(target, "keydown", { code: "KeyW", repeat: true });
  assert.equal(interactions.length, 1);
  dispatch(target, "keyup", { code: "KeyW" });
  assert.deepEqual(interactions[1].payload.data, {
    Forward: 0, Strafe: 0, YawDegrees: 0, PitchDegrees: 0
  });
  adapter.dispose();
});

test("diagonal keyboard input is normalized and focus loss releases movement", () => {
  const target = new PointerTarget(), windowTarget = new EventTarget(), interactions = [];
  const adapter = createAsteroidProspectingBrowserInputAdapter({
    onInteraction: value => interactions.push(value), now: () => 2000
  }).attach(target, { window: windowTarget });
  dispatch(target, "keydown", { code: "KeyW", repeat: false });
  dispatch(target, "keydown", { code: "KeyD", repeat: false });
  const diagonal = interactions.at(-1).payload.data;
  assert.ok(Math.abs(Math.hypot(diagonal.Forward, diagonal.Strafe) - 1) < 1e-12);
  dispatch(windowTarget, "blur");
  assert.deepEqual(interactions.at(-1).payload.data, {
    Forward: 0, Strafe: 0, YawDegrees: 0, PitchDegrees: 0
  });
  assert.deepEqual(adapter.activeKeyboardKeys, []);
  adapter.dispose();
});

test("pointer look focuses the canvas and releases capture on cancellation", () => {
  const target = new PointerTarget(), interactions = [];
  const adapter = createAsteroidProspectingBrowserInputAdapter({
    onInteraction: value => interactions.push(value), now: () => 3000
  }).attach(target);
  dispatch(target, "pointerdown", { button: 0, pointerId: 7, clientX: 10, clientY: 20 });
  assert.equal(target.focusCalls, 1);
  assert.equal(target.hasPointerCapture(7), true);
  dispatch(target, "pointermove", { pointerId: 7, clientX: 20, clientY: 10 });
  assert.equal(interactions[0].intent.name, "workshop.navigation.look");
  assert.equal(interactions[0].observation.source, "pointer");
  assert.deepEqual(interactions[0].payload.data, {
    Forward: 0, Strafe: 0, YawDegrees: 1.5, PitchDegrees: 1.5
  });
  dispatch(target, "pointercancel", { pointerId: 7 });
  assert.equal(target.hasPointerCapture(7), false);
  const count = interactions.length;
  dispatch(target, "pointermove", { pointerId: 7, clientX: 30, clientY: 30 });
  assert.equal(interactions.length, count);
  adapter.dispose();
});

test("window keyup releases held movement when focus changes during a press", () => {
  const target = new PointerTarget(), windowTarget = new EventTarget(), interactions = [];
  const adapter = createAsteroidProspectingBrowserInputAdapter({
    onInteraction: value => interactions.push(value), now: () => 3500
  }).attach(target, { window: windowTarget });
  dispatch(target, "keydown", { code: "KeyW", repeat: false });
  dispatch(windowTarget, "keyup", { code: "KeyW" });
  assert.deepEqual(adapter.activeKeyboardKeys, []);
  assert.deepEqual(interactions.at(-1).payload.data, {
    Forward: 0, Strafe: 0, YawDegrees: 0, PitchDegrees: 0
  });
  adapter.dispose();
});

test("touch controls converge on the same movement intent and reject invalid axes", () => {
  const interactions = [];
  const adapter = createAsteroidProspectingBrowserInputAdapter({
    onInteraction: value => interactions.push(value), now: () => 4000
  });
  adapter.submitTouchMove(1, 1);
  assert.equal(interactions[0].intent.name, "workshop.navigation.move");
  assert.equal(interactions[0].observation.source, "touch");
  assert.ok(Math.abs(Math.hypot(
    interactions[0].payload.data.Forward,
    interactions[0].payload.data.Strafe
  ) - 1) < 1e-12);
  assert.throws(() => adapter.submitTouchMove(Number.NaN, 0), /finite/);
  assert.throws(() => adapter.submitTouchMove(2, 0), /within/);
  adapter.dispose();
});

test("visibility loss releases held keys and dispose detaches listeners", () => {
  const target = new PointerTarget(), documentTarget = new EventTarget(), interactions = [];
  documentTarget.hidden = false;
  const adapter = createAsteroidProspectingBrowserInputAdapter({
    onInteraction: value => interactions.push(value), now: () => 5000
  }).attach(target, { document: documentTarget });
  dispatch(target, "keydown", { code: "KeyS", repeat: false });
  documentTarget.hidden = true;
  dispatch(documentTarget, "visibilitychange");
  assert.deepEqual(interactions.at(-1).payload.data, {
    Forward: 0, Strafe: 0, YawDegrees: 0, PitchDegrees: 0
  });
  adapter.dispose();
  assert.equal(adapter.isDisposed, true);
  assert.throws(() => adapter.submitTouchMove(0, 0), /disposed/);
  assert.throws(() => adapter.attach(target), /disposed/);
});
