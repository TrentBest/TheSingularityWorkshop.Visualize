import test from "node:test";
import assert from "node:assert/strict";
import { ARRIVAL_DURATION_MS, sampleArrivalCamera } from "./starbase-arrival-camera.mjs";

test("arrival camera has a fixed, positive duration and exact endpoints", () => {
  assert.equal(ARRIVAL_DURATION_MS, 14000);
  assert.deepEqual(sampleArrivalCamera(0), { yaw:0.88, pitch:-0.18, distance:230 });
  assert.deepEqual(sampleArrivalCamera(1), { yaw:0.06, pitch:-0.14, distance:48 });
});

test("arrival camera clamps progress and returns finite bounded poses", () => {
  assert.deepEqual(sampleArrivalCamera(-1), sampleArrivalCamera(0));
  assert.deepEqual(sampleArrivalCamera(2), sampleArrivalCamera(1));
  for (let i=0;i<=100;i++) {
    const pose = sampleArrivalCamera(i/100);
    assert.ok(Number.isFinite(pose.yaw));
    assert.ok(Number.isFinite(pose.pitch));
    assert.ok(Number.isFinite(pose.distance));
    assert.ok(pose.distance >= 48 && pose.distance <= 230);
    assert.ok(pose.pitch >= -0.18 && pose.pitch <= -0.05);
  }
});

test("arrival camera approaches monotonically without discontinuous jumps", () => {
  let previous = sampleArrivalCamera(0);
  for (let i=1;i<=100;i++) {
    const current = sampleArrivalCamera(i/100);
    assert.ok(current.distance <= previous.distance + 1e-9);
    assert.ok(Math.abs(current.yaw-previous.yaw) < 0.03);
    assert.ok(Math.abs(current.pitch-previous.pitch) < 0.02);
    previous = current;
  }
});
