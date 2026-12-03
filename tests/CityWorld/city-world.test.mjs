import test from "node:test";
import assert from "node:assert/strict";
import {validateCityModel,selectRendererHorizon,buildCityGeometry,createRendererUpdateScheduler} from "../../integrations/CityWorld/city-world.mjs";
const model={schema:"singularity-city.district-model.v1",provenance:{kind:"synthetic-authored-fixture",revision:"v1"},parcels:[{id:"p",geometry:{x:300,y:180,width:80,height:60}}],buildings:[{id:"b",parcelId:"p",name:"Test Hall",floors:3,rooms:[]}],streets:[{id:"s",mode:"street",points:[[0,180],[300,180]]}],publicRealm:{spaces:[{parcelId:"p"}]}};
const policy={horizons:[{id:0,name:"Near",maxDistance:5,representation:"Interactive",fsmState:"Interactive",frameInterval:1,updatesPerSecond:60},{id:1,name:"Far",maxDistance:100,representation:"Aggregate",fsmState:"Aggregate",frameInterval:16,updatesPerSecond:3.75}]};
test("validates stable building-to-parcel identity and provenance",()=>{const result=validateCityModel(model);assert.equal(result.parcels.get("p").id,"p");});
test("rejects missing parcel identity",()=>{assert.throws(()=>validateCityModel({...model,buildings:[{...model.buildings[0],parcelId:"missing"}]}),/missing parcel/);});
test("selects Renderer horizon and cadence from generated policy",()=>{assert.equal(selectRendererHorizon(policy,2).fsmState,"Interactive");assert.equal(selectRendererHorizon(policy,50).frameInterval,16);});
test("builds finite WebGPU vertex data with stable source provenance",()=>{const result=buildCityGeometry(model,policy,{x:0,z:0});assert.ok(result.vertexCount>0);assert.equal(result.provenance,"synthetic-authored-fixture");assert.ok([...result.vertices].every(Number.isFinite));});

test("scheduler caches each entity until its Renderer frame cadence is due",()=>{
  const scheduler=createRendererUpdateScheduler();
  const decision={id:5,representation:"Aggregate",frameInterval:4};
  let builds=0;
  const build=()=>({version:++builds});
  assert.equal(scheduler.resolve("building-a",decision,0,build).version,1);
  assert.equal(scheduler.resolve("building-a",decision,1,build).version,1);
  assert.equal(scheduler.resolve("building-a",decision,3,build).version,1);
  assert.equal(scheduler.resolve("building-a",decision,4,build).version,2);
  assert.equal(builds,2);
  assert.deepEqual(scheduler.getStats(),{entityCount:1,updated:2,deferred:2});
});
test("scheduler updates immediately when an entity crosses a Renderer horizon",()=>{
  const scheduler=createRendererUpdateScheduler();
  let builds=0;
  const build=()=>++builds;
  scheduler.resolve("building-a",{id:5,representation:"Aggregate",frameInterval:32},0,build);
  assert.equal(scheduler.resolve("building-a",{id:3,representation:"Distant",frameInterval:4},1,build),2);
  assert.equal(builds,2);
});
test("scheduler keeps cadence state isolated by stable entity ID",()=>{
  const scheduler=createRendererUpdateScheduler();
  const decision={id:5,representation:"Aggregate",frameInterval:8};
  const build=id=>()=>id;
  assert.equal(scheduler.resolve("building-a",decision,0,build("a")),"a");
  assert.equal(scheduler.resolve("building-b",decision,1,build("b")),"b");
  assert.equal(scheduler.getStats().entityCount,2);
});
test("scheduler rejects invalid cadence and frame inputs",()=>{
  const scheduler=createRendererUpdateScheduler();
  assert.throws(()=>scheduler.resolve("building-a",{id:0,frameInterval:0},0,()=>null),/positive integer/);
  assert.throws(()=>scheduler.resolve("building-a",{id:0,frameInterval:1},-1,()=>null),/frame number/);
});

test("geometry builder reuses scheduled building vertices between due frames",()=>{
  const scheduler=createRendererUpdateScheduler();
  const stablePolicy={horizons:[{id:7,name:"Stable",maxDistance:1000,representation:"Aggregate",
    fsmState:"Aggregate",frameInterval:4,updatesPerSecond:15}]};
  const first=buildCityGeometry(model,stablePolicy,{x:0,z:0},{scheduler,frameNumber:0});
  const deferred=buildCityGeometry(model,stablePolicy,{x:0,z:0},{scheduler,frameNumber:1});
  assert.deepEqual([...deferred.vertices],[...first.vertices]);
  assert.deepEqual(scheduler.getStats(),{entityCount:1,updated:1,deferred:1});
});
