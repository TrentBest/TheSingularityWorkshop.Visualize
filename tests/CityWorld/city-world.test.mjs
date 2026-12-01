import test from "node:test";
import assert from "node:assert/strict";
import {validateCityModel,selectRendererHorizon,buildCityGeometry} from "../../integrations/CityWorld/city-world.mjs";
const model={schema:"singularity-city.district-model.v1",provenance:{kind:"synthetic-authored-fixture",revision:"v1"},parcels:[{id:"p",geometry:{x:300,y:180,width:80,height:60}}],buildings:[{id:"b",parcelId:"p",name:"Test Hall",floors:3,rooms:[]}],streets:[{id:"s",mode:"street",points:[[0,180],[300,180]]}],publicRealm:{spaces:[{parcelId:"p"}]}};
const policy={horizons:[{id:0,name:"Near",maxDistance:5,representation:"Interactive",fsmState:"Interactive",frameInterval:1,updatesPerSecond:60},{id:1,name:"Far",maxDistance:100,representation:"Aggregate",fsmState:"Aggregate",frameInterval:16,updatesPerSecond:3.75}]};
test("validates stable building-to-parcel identity and provenance",()=>{const result=validateCityModel(model);assert.equal(result.parcels.get("p").id,"p");});
test("rejects missing parcel identity",()=>{assert.throws(()=>validateCityModel({...model,buildings:[{...model.buildings[0],parcelId:"missing"}]}),/missing parcel/);});
test("selects Renderer horizon and cadence from generated policy",()=>{assert.equal(selectRendererHorizon(policy,2).fsmState,"Interactive");assert.equal(selectRendererHorizon(policy,50).frameInterval,16);});
test("builds finite WebGPU vertex data with stable source provenance",()=>{const result=buildCityGeometry(model,policy,{x:0,z:0});assert.ok(result.vertexCount>0);assert.equal(result.provenance,"synthetic-authored-fixture");assert.ok([...result.vertices].every(Number.isFinite));});
