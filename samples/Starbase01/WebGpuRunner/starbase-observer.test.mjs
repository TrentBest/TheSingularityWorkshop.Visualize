import test from "node:test";
import assert from "node:assert/strict";
import {
  createStarbaseHangarObserverFrame,
  createStarbaseHangarObserverPose,
  createStarbaseObserverFrame,
  interpolateStarbaseObserverPose,
  isInsideStarbaseHangar
} from "./starbase-observer.mjs";

test("hangar observer preset is inside the declared bay and faces Shuttle 07", () => {
  const pose=createStarbaseHangarObserverPose();
  assert.equal(isInsideStarbaseHangar(pose.position),true);
  assert.ok(pose.target[2]<pose.position[2],"observer looks inward from the open threshold");
  assert.equal(isInsideStarbaseHangar([0,-2,9]),false);
});

test("host observer frame preserves explicit pose, projection, coordinate space, and viewport", () => {
  const frame=createStarbaseObserverFrame({
    position:[1,-9,12],target:[0,-9.5,8],up:[0,1,0],
    verticalFovRadians:0.7,near:0.2,far:240,viewportWidth:1280,viewportHeight:720
  });
  assert.equal(frame.schema,"visualize.starbase-observer-frame.v1");
  assert.equal(frame.coordinateSpaceId,"starbase-01.world");
  assert.deepEqual(frame.pose.position,[1,-9,12]);
  assert.deepEqual(frame.viewport,{width:1280,height:720});
  assert.deepEqual(frame.projection,{verticalFovRadians:0.7,near:0.2,far:240});
  assert.equal(frame.viewProjection.length,16);
  assert.ok([...frame.viewProjection].every(Number.isFinite));
});

test("hangar frame uses the same public host-controlled observer contract", () => {
  const frame=createStarbaseHangarObserverFrame({width:1920,height:1080});
  assert.equal(frame.coordinateSpaceId,"starbase-01.world");
  assert.deepEqual(frame.viewport,{width:1920,height:1080});
  assert.equal(isInsideStarbaseHangar(frame.pose.position),true);
});

test("observer interpolation is continuous and preserves exact endpoints", () => {
  const from={position:[30,12,40],target:[0,0,0],up:[0,1,0],verticalFovRadians:0.8,near:0.1,far:500};
  const to=createStarbaseHangarObserverPose();
  assert.deepEqual(interpolateStarbaseObserverPose(from,to,0),from);
  assert.deepEqual(interpolateStarbaseObserverPose(from,to,1),to);
  const middle=interpolateStarbaseObserverPose(from,to,0.5);
  const expected=[15,1.325,26.55];
  assert.ok(middle.position.every((value,index)=>Math.abs(value-expected[index])<1e-9));
  assert.ok(middle.position.every(Number.isFinite));
  const before=interpolateStarbaseObserverPose(from,to,0.499);
  const after=interpolateStarbaseObserverPose(from,to,0.501);
  const delta=Math.hypot(...before.position.map((value,index)=>value-after.position[index]));
  assert.ok(delta<0.1,"adjacent observer samples should not jump");
});

test("observer frame rejects invalid viewports, clipping planes, and degenerate look directions", () => {
  const base={position:[0,-9,12],target:[0,-9,8],viewportWidth:640,viewportHeight:480};
  assert.throws(()=>createStarbaseObserverFrame({...base,viewportWidth:0}),/viewport/);
  assert.throws(()=>createStarbaseObserverFrame({...base,near:2,far:1}),/clipping/);
  assert.throws(()=>createStarbaseObserverFrame({...base,target:[0,-9,12]}),/must differ/);
});
