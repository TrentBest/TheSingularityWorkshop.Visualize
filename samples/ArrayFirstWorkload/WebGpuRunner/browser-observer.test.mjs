import test from "node:test";
import assert from "node:assert/strict";
import { createVisualizerBrowserObserver } from "./browser-observer.mjs";

const identity = [1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1];
function sample(observerRevision = 1, observerId = "visitor-a", x = 0) {
  return {
    observerId, observerRevision,
    observerPosition: [x, 1, 2],
    viewMatrix: [...identity],
    projectionMatrix: [...identity]
  };
}

test("copies and freezes the exact host observer sample", () => {
  const observer = createVisualizerBrowserObserver();
  const input = sample();
  const accepted = observer.set(input);
  input.observerPosition[0] = 99;
  assert.equal(accepted.observerPosition[0], 0);
  assert.equal(Object.isFrozen(accepted), true);
  assert.equal(Object.isFrozen(accepted.observerPosition), true);
  assert.equal(observer.current, accepted);
});

test("requires monotonic revisions and immutable content within one revision", () => {
  const observer = createVisualizerBrowserObserver();
  const first = observer.set(sample(4));
  assert.equal(observer.set(sample(4)), first);
  assert.throws(() => observer.set(sample(3)), /move backwards/);
  assert.throws(() => observer.set(sample(4, "visitor-a", 2)), /without advancing/);
  assert.equal(observer.set(sample(5)).observerRevision, 5);
});

test("accepts a new observer identity and supports clearing", () => {
  const observer = createVisualizerBrowserObserver();
  observer.set(sample(9, "visitor-a"));
  assert.equal(observer.set(sample(1, "visitor-b")).observerId, "visitor-b");
  observer.clear();
  assert.equal(observer.current, null);
});

test("rejects incomplete and non-finite camera samples", () => {
  const observer = createVisualizerBrowserObserver();
  assert.throws(() => observer.set({}), /observerId/);
  assert.throws(() => observer.set({ ...sample(), observerPosition: [0, NaN, 0] }), /finite numbers/);
  assert.throws(() => observer.set({ ...sample(), viewMatrix: [1, 2, 3] }), /16 finite numbers/);
  assert.throws(() => observer.set({ ...sample(), observerRevision: -1 }), /non-negative safe integer/);
});
