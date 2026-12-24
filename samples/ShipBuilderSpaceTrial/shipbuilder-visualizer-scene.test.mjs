import test from "node:test";
import assert from "node:assert/strict";
import {createShipBuilderVisualizerSubmission} from "./shipbuilder-visualizer-scene.mjs";
import {parseVisualizerBrowserSubmission} from "../ArrayFirstWorkload/WebGpuRunner/browser-submission.mjs";
const state={stepIndex:4,elapsedTimeSeconds:.08,bodyOriginPositionWorldMeters:{x:12,y:3,z:-45},orientationBodyToWorld:{x:0,y:0,z:0,w:1},bodyOriginLinearVelocityWorldMetersPerSecond:{x:4,y:0,z:0},angularVelocityWorldRadiansPerSecond:{x:0,y:0,z:0}};
test("builds an authored fighter frame using replay body-origin pose and pinned source identity",()=>{
 const frame=createShipBuilderVisualizerSubmission({state,source:{runId:"trial-a",sourcePins:{vesselDesignRevision:3,trialProfileId:"profile-a"}},width:1280,height:720,stepIndex:4});
 assert.equal(frame.schema,"visualize.browser-submission.v1");
 assert.equal(frame.source.sourceId,"shipbuilder.space-trial/trial-a");
 assert.equal(frame.source.sourceRevision,3);
 assert.equal(frame.observer.observerRevision,4);
 assert.equal(frame.commands.length,4);
 assert.equal(frame.geometries.length,5);
 assert.equal(frame.commands.length,5);
 const validated=parseVisualizerBrowserSubmission(frame);
 assert.equal(validated.commands.length,5);
 assert.equal(validated.source.sourceRevision,3);
 assert.equal(frame.commands[0].worldTransform[12],12);
 assert.equal(frame.commands[0].worldTransform[14],-45);
});
test("cockpit and chase frames retain the same vessel transform and source pins",()=>{
 const args={state,source:{runId:"trial-b",sourcePins:{vesselDesignRevision:7,trialProfileId:"profile-b"}}};
 const chase=createShipBuilderVisualizerSubmission({...args,observerMode:"chase"});
 const cockpit=createShipBuilderVisualizerSubmission({...args,observerMode:"cockpit"});
 assert.deepEqual(chase.commands[0].worldTransform,cockpit.commands[0].worldTransform);
 assert.notDeepEqual(chase.view.viewMatrix,cockpit.view.viewMatrix);
 assert.equal(cockpit.source.sourceRevision,7);
});
