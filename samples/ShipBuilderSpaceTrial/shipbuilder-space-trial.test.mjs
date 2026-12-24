import test from "node:test";
import { readFile } from "node:fs/promises";
import assert from "node:assert/strict";
import { parseShipBuilderSpaceTrialReplay, createSpaceTrialPlayback } from "./shipbuilder-space-trial.mjs";

const v = (x=0,y=0,z=0) => ({x,y,z});
const q = {x:0,y:0,z:0,w:1};
const state = (stepIndex, elapsedTimeSeconds) => ({
  stepIndex, elapsedTimeSeconds,
  bodyOriginPositionWorldMeters:v(stepIndex,0,0),
  orientationBodyToWorld:{...q},
  bodyOriginLinearVelocityWorldMetersPerSecond:v(1,0,0),
  angularVelocityWorldRadiansPerSecond:v()
});
const step = i => ({
  state:state(i,i*0.02),
  thrustForceWorldNewtons:v(100,0,0),
  aerodynamicDragForceWorldNewtons:v(),
  gravityForceWorldNewtons:v(),
  netForceWorldNewtons:v(100,0,0),
  appliedTorqueBodyNewtonMeters:v(),
  linearAccelerationWorldMetersPerSecondSquared:v(1,0,0)
});
function fixture() {
  return {
    schema:"singularity.shipbuilder.space-trial-replay.v1",
    sourcePins:{
      trialProfileId:"profile-1",trialProfileRevision:1,
      vesselDesignId:"fighter-1",vesselDesignRevision:3,
      propulsionModelRevision:2,physicsSourceRevision:"d97b09d96b12a8b4ec4398e0dca21ed6f0d5f120"
    },
    vessel:{name:"Illustrative Fighter",id:"fighter-1",revision:3,components:[
      {slotId:"hull",definitionId:"hull.blockout",name:"Hull blockout",category:"structure",quantity:1,geometryStatus:"not-provided"}
    ]},
    propulsion:{revision:2,includedUnitIds:["engine-1"],thrustAxisBody:v(0,0,1),thrustAxisFrameId:"body",selectedMaximumThrustNewtons:100},
    environment:{worldFrameId:"world",gravityMode:"zeroGravity",uniformAccelerationWorldMetersPerSecondSquared:v(),pointMassSources:[],gravitationalConstantCubicMetersPerKilogramSecondSquared:0,atmosphericDensityKilogramsPerCubicMeter:0,windVelocityWorldMetersPerSecond:v()},
    runId:"run-1",throttle:1,fixedTimeStepSeconds:0.02,
    initialState:state(0,0),achievedState:state(2,0.04),steps:[step(1),step(2)]
  };
}

test("accepts the ShipBuilder v1 replay and detaches mutable input", () => {
  const input=fixture();
  const replay=parseShipBuilderSpaceTrialReplay(input);
  input.steps[0].state.bodyOriginPositionWorldMeters.x=999;
  assert.equal(replay.steps[0].state.bodyOriginPositionWorldMeters.x,1);
  assert.equal(Object.isFrozen(replay.steps),true);
  assert.equal(replay.sourcePins.physicsSourceRevision,"d97b09d96b12a8b4ec4398e0dca21ed6f0d5f120");
});

test("rejects unknown schema, stale vessel pins, and invalid numeric state", () => {
  const wrong=fixture(); wrong.schema="singularity.shipbuilder.space-trial-replay.v2";
  assert.throws(()=>parseShipBuilderSpaceTrialReplay(wrong),/schema/);
  const stale=fixture(); stale.vessel.revision=4;
  assert.throws(()=>parseShipBuilderSpaceTrialReplay(stale),/source pins/);
  const stalePropulsion=fixture(); stalePropulsion.propulsion.revision=4;
  assert.throws(()=>parseShipBuilderSpaceTrialReplay(stalePropulsion),/propulsion revision/);
  const invalid=fixture(); invalid.steps[0].state.bodyOriginPositionWorldMeters.x=Infinity;
  assert.throws(()=>parseShipBuilderSpaceTrialReplay(invalid),/finite number/);
  const invalidEnvironment=fixture(); invalidEnvironment.environment.gravityMode="invented";
  assert.throws(()=>parseShipBuilderSpaceTrialReplay(invalidEnvironment),/gravity mode/);
});

test("rejects gaps in the achieved-state sequence and non-normalized orientation", () => {
  const gap=fixture(); gap.steps[1].state.stepIndex=3; gap.steps[1].state.elapsedTimeSeconds=3*gap.fixedTimeStepSeconds;
  assert.throws(()=>parseShipBuilderSpaceTrialReplay(gap),/contiguous/);
  const badQuaternion=fixture(); badQuaternion.steps[0].state.orientationBodyToWorld.w=2;
  assert.throws(()=>parseShipBuilderSpaceTrialReplay(badQuaternion),/normalized/);
});

test("playback seeks and advances only through recorded states", () => {
  const playback=createSpaceTrialPlayback(parseShipBuilderSpaceTrialReplay(fixture()));
  assert.equal(playback.current.stepIndex,0);
  playback.play();
  assert.equal(playback.advance().state.bodyOriginPositionWorldMeters.x,1);
  assert.equal(playback.seek(2).elapsedTimeSeconds,0.04);
  assert.equal(playback.current.playing,true);
  assert.equal(playback.advance().playing,false);
  assert.equal(playback.current.stepIndex,2);
  assert.throws(()=>playback.seek(3),/outside/);
});

test("consumes the generated ShipBuilder CI replay excerpt without synthesizing trial state", async () => {
  const json = await readFile(new URL("./generated-replay-excerpt.json", import.meta.url), "utf8");
  const replay = parseShipBuilderSpaceTrialReplay(json);

  assert.equal(replay.sourcePins.physicsSourceRevision, "d97b09d96b12a8b4ec4398e0dca21ed6f0d5f120");
  assert.equal(replay.sourcePins.vesselDesignId, replay.vessel.id);
  assert.equal(replay.vessel.name, "Fighter Mk.0 — illustrative visual blockout");
  assert.equal(replay.vessel.components[0].geometryStatus, "not-provided");
  assert.deepEqual(replay.propulsion.includedUnitIds, ["main-left", "main-right"]);
  assert.equal(replay.propulsion.selectedMaximumThrustNewtons, 20000);
  assert.equal(replay.environment.gravityMode, "zeroGravity");
  assert.equal(replay.steps.length, 1);
  assert.equal(replay.steps[0].state.bodyOriginPositionWorldMeters.x, 0.0016);
  assert.equal(replay.steps[0].thrustForceWorldNewtons.x, 20000);

  const playback = createSpaceTrialPlayback(replay);
  assert.equal(playback.play().playing, true);
  const frame = playback.advance();
  assert.equal(frame.stepIndex, 1);
  assert.equal(frame.state.bodyOriginLinearVelocityWorldMetersPerSecond.x, 0.08);
  assert.equal(frame.evidence.thrustForceWorldNewtons.x, 20000);
  assert.equal(frame.playing, false);
});
