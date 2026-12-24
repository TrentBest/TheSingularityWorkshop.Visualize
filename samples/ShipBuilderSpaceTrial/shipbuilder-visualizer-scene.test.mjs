import test from "node:test";
import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import { parseShipBuilderSpaceTrialReplay } from "./shipbuilder-space-trial.mjs";
import {createShipBuilderVisualizerSubmission} from "./shipbuilder-visualizer-scene.mjs";
import {parseVisualizerBrowserSubmission} from "../ArrayFirstWorkload/WebGpuRunner/browser-submission.mjs";
const state={stepIndex:4,elapsedTimeSeconds:.08,bodyOriginPositionWorldMeters:{x:12,y:3,z:-45},orientationBodyToWorld:{x:0,y:0,z:0,w:1},bodyOriginLinearVelocityWorldMetersPerSecond:{x:4,y:0,z:0},angularVelocityWorldRadiansPerSecond:{x:0,y:0,z:0}};
test("builds an authored fighter frame using replay body-origin pose and pinned source identity",()=>{
 const frame=createShipBuilderVisualizerSubmission({state,source:{runId:"trial-a",vessel:{id:"fighter-a"},sourcePins:{vesselDesignId:"fighter-a",vesselDesignRevision:3,trialProfileId:"profile-a",trialProfileRevision:2,propulsionModelRevision:4,physicsSourceRevision:"d97b09d96b12a8b4ec4398e0dca21ed6f0d5f120"}},width:1280,height:720,stepIndex:4,frameRevision:22,observerRevision:9});
 assert.equal(frame.schema,"visualize.browser-submission.v1");
 assert.equal(frame.source.sourceId,"shipbuilder.space-trial/fighter-a/trial-a");
 assert.equal(frame.source.sourceRevision,22);
 assert.match(frame.source.sourceRevisionId,/physics=d97b09d96b12a8b4ec4398e0dca21ed6f0d5f120/);
 assert.equal(frame.source.coordinateFrame,"ShipBuilder.world");
 assert.equal(frame.source.spatialUnit,"meters");
 assert.equal(frame.observer.observerRevision,9);
 assert.equal(frame.commands.length,6);
 assert.equal(frame.geometries.length,6);
 assert.equal(frame.commands[0].geometryId,5);
 assert.equal(frame.commands[1].geometryId,6);
 assert.equal(frame.commands[2].worldTransform[12],12);
 assert.equal(frame.commands[2].worldTransform[14],-45);
 const validated=parseVisualizerBrowserSubmission(frame);
 assert.equal(validated.commands.length,6);
 assert.equal(validated.source.sourceRevision,22);
});
test("cockpit and chase frames retain the same vessel transform and source pins",()=>{
 const args={state,stepIndex:state.stepIndex,source:{runId:"trial-b",vessel:{id:"fighter-b"},sourcePins:{vesselDesignId:"fighter-b",vesselDesignRevision:7,trialProfileId:"profile-b",physicsSourceRevision:"physics-b"}}};
 const chase=createShipBuilderVisualizerSubmission({...args,observerMode:"chase"});
 const cockpit=createShipBuilderVisualizerSubmission({...args,observerMode:"cockpit"});
 assert.deepEqual(chase.commands[2].worldTransform,cockpit.commands[2].worldTransform);
 assert.notDeepEqual(chase.view.viewMatrix,cockpit.view.viewMatrix);
 assert.equal(cockpit.source.sourceRevision,5);
 assert.notEqual(chase.observer.observerId,cockpit.observer.observerId);
});

test("builds a visitor frame from the generated ShipBuilder CI replay excerpt", async () => {
 const json=await readFile(new URL("./generated-replay-excerpt.json",import.meta.url),"utf8");
 const replay=parseShipBuilderSpaceTrialReplay(json);
 const state=replay.steps[0].state;
 const frame=createShipBuilderVisualizerSubmission({
  state,source:replay,observerMode:"chase",stepIndex:state.stepIndex,frameRevision:1,observerRevision:1
 });
 assert.equal(frame.source.sourceId,"shipbuilder.space-trial/"+replay.vessel.id+"/"+replay.runId);
 assert.equal(frame.source.coordinateFrame,replay.environment.worldFrameId);
 assert.match(frame.source.sourceRevisionId,new RegExp(replay.sourcePins.physicsSourceRevision));
 assert.equal(frame.commands.length,6);
 assert.equal(frame.commands[2].worldTransform[12],state.bodyOriginPositionWorldMeters.x);
 assert.equal(frame.commands[2].worldTransform[14],state.bodyOriginPositionWorldMeters.z);
});

test("camera basis remains finite when the recorded vessel pitches toward world vertical",()=>{
 const pitched={...state,orientationBodyToWorld:{x:Math.SQRT1_2,y:0,z:0,w:Math.SQRT1_2}};
 const frame=createShipBuilderVisualizerSubmission({state:pitched,source:{runId:"pitch-test",vessel:{id:"fighter-pitch"},sourcePins:{vesselDesignRevision:1,physicsSourceRevision:"physics-pitch"}},stepIndex:pitched.stepIndex});
 assert.ok(frame.view.viewMatrix.every(Number.isFinite));
 assert.ok(frame.commands[2].worldTransform.every(Number.isFinite));
 assert.equal(parseVisualizerBrowserSubmission(frame).commands.length,6);
});
