import test from "node:test";
import assert from "node:assert/strict";
import {
  createStarbaseHangarObserverFrame,
  createStarbaseHangarObserverPose,
  createStarbaseObserverFrame,
  interpolateStarbaseObserverPose,
  isInsideStarbaseHangar
} from "./starbase-observer.mjs";
import {
  lookStarbaseHangarObserverPose,
  moveStarbaseHangarObserverPose
} from "./starbase-walkabout.mjs";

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


test("hangar walkabout moves in the observer's horizontal forward/right plane", () => {
  const start=createStarbaseHangarObserverPose();
  const forward=moveStarbaseHangarObserverPose(start,{forward:1,strafe:0},1);
  assert.ok(forward.position[2]<start.position[2],"the preset looks toward -Z");
  assert.equal(forward.position[1],start.position[1],"camera height remains stable");
  const positionDelta=forward.position.map((value,index)=>value-start.position[index]);
  const targetDelta=forward.target.map((value,index)=>value-start.target[index]);
  assert.ok(positionDelta.every((value,index)=>Math.abs(value-targetDelta[index])<1e-9));
  const right=moveStarbaseHangarObserverPose(start,{forward:0,strafe:1},0.1);
  assert.ok(right.position[0]>start.position[0],"positive strafe moves toward +X when facing -Z");
  const diagonal=moveStarbaseHangarObserverPose(start,{forward:1,strafe:1},0.1);
  const forwardOnly=moveStarbaseHangarObserverPose(start,{forward:1,strafe:0},0.1);
  const diagonalDistance=Math.hypot(
    diagonal.position[0]-start.position[0],
    diagonal.position[2]-start.position[2]
  );
  const forwardDistance=Math.hypot(
    forwardOnly.position[0]-start.position[0],
    forwardOnly.position[2]-start.position[2]
  );
  assert.ok(Math.abs(diagonalDistance-forwardDistance)<1e-9,"diagonal movement must not be faster");
});

test("hangar walkabout stays inside the authored observer envelope and caps long frame deltas", () => {
  const start=createStarbaseHangarObserverPose();
  const moved=moveStarbaseHangarObserverPose(start,{forward:1,strafe:1},10,100);
  assert.ok(isInsideStarbaseHangar(moved.position));
  const capped=moveStarbaseHangarObserverPose(start,{forward:1,strafe:0},10,2.4);
  const bounded=moveStarbaseHangarObserverPose(start,{forward:1,strafe:0},0.1,2.4);
  assert.deepEqual(capped.position,bounded.position);
  assert.throws(()=>moveStarbaseHangarObserverPose(start,{forward:1},-1),/non-negative/);
  assert.throws(()=>moveStarbaseHangarObserverPose(start,{forward:NaN},0.1),/finite/);
});

test("hangar look rotation changes view direction without moving the observer", () => {
  const start=createStarbaseHangarObserverPose();
  const turned=lookStarbaseHangarObserverPose(start,Math.PI/2,0.1);
  assert.deepEqual(turned.position,start.position);
  assert.notDeepEqual(turned.target,start.target);
  assert.ok(turned.target[0]>start.target[0],"positive yaw turns the view toward +X");
  assert.ok(turned.target.every(Number.isFinite));
  assert.throws(()=>lookStarbaseHangarObserverPose(start,NaN,0),/finite/);
});
