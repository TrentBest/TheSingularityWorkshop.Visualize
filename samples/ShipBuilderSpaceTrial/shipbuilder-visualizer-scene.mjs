import { createSpaceTrialPlayback, parseShipBuilderSpaceTrialReplay } from "./shipbuilder-space-trial.mjs";

const SCHEMA="visualize.browser-submission.v1";
const geometry=(id,positions,indices)=>({id,revision:1,vertexLayout:"position.xyz.float32",positions, indexFormat:"uint32",indices});
const material=(id,color)=>({id,revision:1,baseColorLinear:color,isDoubleSided:true});
const quad=(a,b,c,d)=>[...a,...b,...c,...a,...c,...d];
function meshParts(){
  const hull=[0,0,5, -0.75,0,-2.6, 0.75,0,-2.6, 0,0.36,-1.8, 0,-0.28,-1.9, 0,0.05,-3.2];
  const hullIndices=[0,3,1,0,2,3,0,1,4,0,4,2,1,3,4,2,4,3,1,5,2,1,4,5,2,5,4];
  const wings=[0,0,-.3, -4.5,0,-2.4, -3.4,0,-.7, 0,0,-1.6, 4.5,0,-2.4, 3.4,0,-.7];
  const wingIndices=[0,1,2,0,2,3,0,3,4,0,4,5];
  const canopy=[0,.38,1.2,-.42,.16,-.55,.42,.16,-.55,0,.48,-.45];
  const canopyIndices=[0,1,2,0,3,1,0,2,3,1,3,2];
  const engine=[-.46,-.08,-2.7,-.2,-.08,-2.7,-.2,-.08,-4.1,-.46,-.08,-4.1,.2,-.08,-2.7,.46,-.08,-2.7,.46,-.08,-4.1,.2,-.08,-4.1];
  const engineIndices=[0,1,2,0,2,3,4,5,6,4,6,7];
  return [
    geometry(1,hull,hullIndices),geometry(2,wings,wingIndices),
    geometry(3,canopy,canopyIndices),geometry(4,engine,engineIndices)
  ];
}
const PARTS=meshParts();
const MATERIALS=[
 material(11,[.56,.68,.75,1]),material(12,[.23,.39,.52,1]),
 material(13,[.16,.75,.86,.72]),material(14,[.98,.38,.12,1])
];
const identity=[1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1];
const v3=(x,y,z)=>[x,y,z];
const sub=(a,b)=>a.map((v,i)=>v-b[i]);
const dot=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2];
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const norm=a=>{const n=Math.hypot(...a)||1;return a.map(v=>v/n);};
function viewMatrix(eye,target,upHint=[0,1,0]){
 const z=norm(sub(eye,target));
 let right=cross(upHint,z);
 if(Math.hypot(...right)<1e-6)right=cross([0,0,1],z);
 const x=norm(right),y=norm(cross(z,x));
 return [x[0],y[0],z[0],0,x[1],y[1],z[1],0,x[2],y[2],z[2],0,-dot(x,eye),-dot(y,eye),-dot(z,eye),1];
}
function projectionMatrix(aspect){
 const f=1/Math.tan(.72/2),near=.1,far=20000;
 return [f/aspect,0,0,0,0,f,0,0,0,0,far/(near-far),-1,0,0,near*far/(near-far),0];
}
function rotationMatrix(q,p){
 const {x,y,z,w}=q,xx=x*x,yy=y*y,zz=z*z,xy=x*y,xz=x*z,yz=y*z,xw=x*w,yw=y*w,zw=z*w;
 return [
 1-2*(yy+zz),2*(xy+zw),2*(xz-yw),0,
 2*(xy-zw),1-2*(xx+zz),2*(yz+xw),0,
 2*(xz+yw),2*(yz-xw),1-2*(xx+yy),0,
 p[0],p[1],p[2],1
 ];
}
function rotate(q,v){
 const u=[q.x,q.y,q.z],uv=cross(u,v),uuv=cross(u,uv);
 return v.map((x,i)=>x+2*(q.w*uv[i]+uuv[i]));
}
function makeCommand(g,m,transform,entity,indexCount=PARTS[g-1]?.indices.length){
 return {geometryId:g,materialId:m,worldTransform:transform,indexCount,firstIndex:0,baseVertex:0,representation:"interactive",instanceResourceId:null,instanceCount:1,firstInstance:0,entityId:entity,partId:1};
}
function backgroundGeometry(){
 const positions=[],indices=[],lat=12,lon=20,radius=650;
 for(let y=0;y<=lat;y++){const a=-Math.PI/2+Math.PI*y/lat;for(let x=0;x<=lon;x++){const b=2*Math.PI*x/lon;positions.push(radius*Math.cos(a)*Math.cos(b),radius*Math.sin(a),radius*Math.cos(a)*Math.sin(b));}}
 for(let y=0;y<lat;y++)for(let x=0;x<lon;x++){const a=y*(lon+1)+x,b=a+lon+1;indices.push(a,b,a+1,a+1,b,b+1);}
 return geometry(5,positions,indices);
}
const PLANET=backgroundGeometry();
function stationGeometry(){
 const positions=[],indices=[],segments=32,outer=125,inner=98;
 for(let i=0;i<segments;i++){
  const a=i*Math.PI*2/segments,b=(i+1)*Math.PI*2/segments;
  const base=positions.length/3;
  positions.push(Math.cos(a)*outer,Math.sin(a)*outer,0,Math.cos(b)*outer,Math.sin(b)*outer,0,
   Math.cos(a)*inner,Math.sin(a)*inner,0,Math.cos(b)*inner,Math.sin(b)*inner,0);
  indices.push(base,base+1,base+2,base+1,base+3,base+2);
 }
 // Radial spokes and a central docking hub are explicit authored station blockout.
 for(let i=0;i<8;i++){
  const a=i*Math.PI/4,dx=Math.cos(a),dy=Math.sin(a),px=-dy,py=dx,base=positions.length/3;
  const r0=48,r1=inner;
  positions.push(dx*r0+px*5,dy*r0+py*5,1,dx*r1+px*5,dy*r1+py*5,1,
   dx*r1-px*5,dy*r1-py*5,1,dx*r0-px*5,dy*r0-py*5,1);
  indices.push(base,base+1,base+2,base,base+2,base+3);
 }
 const hub=positions.length/3;
 positions.push(-42,-42,2,42,-42,2,42,42,2,-42,42,2);
 indices.push(hub,hub+1,hub+2,hub,hub+2,hub+3);
 return geometry(6,positions,indices);
}
const STATION=stationGeometry();
function stateFor(replay,playback){
 if(replay) return playback.current.state;
 const t=playback?.current?.stepIndex??0;
 return {bodyOriginPositionWorldMeters:v3(0,0,0),orientationBodyToWorld:{x:0,y:0,z:0,w:1},bodyOriginLinearVelocityWorldMetersPerSecond:v3(0,0,0),angularVelocityWorldRadiansPerSecond:v3(0,0,0),stepIndex:t,elapsedTimeSeconds:t*.02};
}
export function createShipBuilderVisualizerSubmission({state,source,observerMode="chase",width=1280,height=720,stepIndex=0,frameRevision=stepIndex+1,observerRevision=stepIndex}){
 const q=state.orientationBodyToWorld,position=state.bodyOriginPositionWorldMeters;
 const p=Array.isArray(position)?position:[position.x,position.y,position.z];
 const rotation=rotationMatrix(q,p);
 const forward=rotate(q,[0,0,1]),up=rotate(q,[0,1,0]);
 const eye=observerMode==="cockpit"
  ? p.map((v,i)=>v+rotate(q,[0,.48,-.3])[i])
  : p.map((v,i)=>v- forward[i]*22+up[i]*8);
 const target=observerMode==="cockpit"?eye.map((v,i)=>v+forward[i]*120):p.map((v,i)=>v+forward[i]*15);
 const planetPosition=p.map((v,i)=>v+forward[i]*1800-up[i]*420);
 const stationPosition=p.map((v,i)=>v+forward[i]*900+up[i]*140);
 const planetTransform=[1,0,0,0,0,1,0,0,0,0,1,0,planetPosition[0],planetPosition[1],planetPosition[2],1];
 const stationTransform=[1,0,0,0,0,1,0,0,0,0,1,0,stationPosition[0],stationPosition[1],stationPosition[2],1];
 const commands=[
  makeCommand(5,15,planetTransform,9001,PLANET.indices.length),
  makeCommand(6,16,stationTransform,9002,STATION.indices.length),
  makeCommand(1,11,rotation,1001),makeCommand(2,12,rotation,1002),
  makeCommand(3,13,rotation,1003),makeCommand(4,14,rotation,1004)
 ];
 const geometryList=[...PARTS,PLANET,STATION];
 const sourcePins=source?.sourcePins;
 const vesselId=source?.vessel?.id??sourcePins?.vesselDesignId??"unversioned-vessel";
 const runId=source?.runId??"visual-preview";
 const sourceId="shipbuilder.space-trial/"+vesselId+"/"+runId;
 const sourceRevisionId=[
  "design="+vesselId+"@"+(sourcePins?.vesselDesignRevision??1),
  "profile="+(sourcePins?.trialProfileId??"preview")+"@"+(sourcePins?.trialProfileRevision??0),
  "propulsion="+(sourcePins?.propulsionModelRevision??0),
  "physics="+(sourcePins?.physicsSourceRevision??"unversioned"),
  "run="+runId,
  "step="+stepIndex,
  "frame="+frameRevision
 ].join("|");
 return {
  schema:SCHEMA,
  source:{sourceId,sourceRevision:frameRevision,sourceRevisionId,coordinateFrame:source?.environment?.worldFrameId??"ShipBuilder.world",spatialUnit:"meters"},
  observer:{observerId:sourceId+"/"+observerMode,observerRevision},
  view:{observerPosition:eye,viewMatrix:viewMatrix(eye,target,up),projectionMatrix:projectionMatrix(width/height)},
  commands,geometries:geometryList,materials:[...MATERIALS,material(15,[.08,.22,.31,1]),material(16,[.55,.66,.72,1])],
  instances:[],imageCompositions:[]
 };
}
export function createShipBuilderFlightPreview({canvas,onState=()=>{},onFrame=()=>{}}){
 let runtime=null,replay=null,playback=null,observerMode="chase",raf=0,last=0,accumulatedMilliseconds=0,frameRevision=0,observerRevision=0,disposed=false;
 const status=detail=>onState(Object.freeze(detail));
 async function initialize(){
  const {createVisualizerBrowserRuntime}=await import("../ArrayFirstWorkload/WebGpuRunner/browser-runtime.mjs");
  runtime=createVisualizerBrowserRuntime({canvas,onStateChange:status});
  runtime.observeSize();await runtime.initialize();raf=requestAnimationFrame(tick);
 }
 function submitCurrent(){
  if(!runtime||!playback)return;
  const current=playback.current;
  const state=current.state;
  frameRevision+=1;
  observerRevision+=1;
  const submission=createShipBuilderVisualizerSubmission({
   state,source:replay,observerMode,width:canvas.width,height:canvas.height,
   stepIndex:state.stepIndex??0,frameRevision,observerRevision
  });
  void runtime.submit(submission).catch(error=>status({state:"frame-error",detail:error}));
  onFrame(Object.freeze({state,evidence:current.evidence,observerMode,frameRevision,observerRevision}));
 }
 function tick(now){
  if(disposed)return;
  if(replay&&playback.current.playing){
   if(!last)last=now;
   else{
    accumulatedMilliseconds+=Math.min(250,Math.max(0,now-last));
    last=now;
    const stepMilliseconds=replay.fixedTimeStepSeconds*1000;
    let advanced=0,current=null;
    while(accumulatedMilliseconds>=stepMilliseconds&&playback.current.playing&&advanced<8){
     current=playback.advance();
     accumulatedMilliseconds-=stepMilliseconds;
     advanced++;
    }
    if(current){
     if(current.stepIndex%2===0||!current.playing)submitCurrent();
     status({state:"playback-frame",detail:current});
    }
    if(!playback.current.playing){last=0;accumulatedMilliseconds=0;}
   }
  }else{last=0;accumulatedMilliseconds=0;}
  raf=requestAnimationFrame(tick);
 }
 async function loadReplay(input){
  replay=parseShipBuilderSpaceTrialReplay(input);
  playback=createSpaceTrialPlayback(replay);
  playback.seek(0);
  last=0;accumulatedMilliseconds=0;
  submitCurrent();
  status({state:"replay-ready",detail:{runId:replay.runId,steps:playback.stepCount,sourcePins:replay.sourcePins}});
  return replay;
 }
 function play(){if(!playback)throw new Error("Load a ShipBuilder replay first.");playback.play();last=0;accumulatedMilliseconds=0;return playback.current;}
 function pause(){last=0;accumulatedMilliseconds=0;return playback?.pause()??null;}
 function seek(index){if(!playback)throw new Error("Load a ShipBuilder replay first.");playback.pause();last=0;accumulatedMilliseconds=0;const frame=playback.seek(index);submitCurrent();return frame;}
 function setObserver(mode){if(!["chase","cockpit"].includes(mode))throw new RangeError("Observer must be chase or cockpit.");observerMode=mode;submitCurrent();}
 async function dispose(){disposed=true;cancelAnimationFrame(raf);await runtime?.dispose();}
 return Object.freeze({initialize,loadReplay,play,pause,seek,setObserver,dispose,get replay(){return replay;},get playback(){return playback;}});
}
