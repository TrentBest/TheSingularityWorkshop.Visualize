/**
 * CityWorld WebGPU manifestation adapter.
 * City owns place identity and civic geometry; Renderer policy owns representation cadence.
 * This browser host consumes the generated Renderer policy manifest. It does not execute
 * the .NET Renderer/FSM policy or claim to be a production backend.
 */
export const CITY_MODEL_SCHEMA = "singularity-city.district-model.v1";

export function validateCityModel(model) {
  if (!model || model.schema !== CITY_MODEL_SCHEMA) throw new Error("Unsupported City district schema.");
  if (!Array.isArray(model.parcels) || !Array.isArray(model.buildings) || !Array.isArray(model.streets))
    throw new Error("City district must contain parcels, buildings, and streets.");
  if (!model.provenance?.kind) throw new Error("City model provenance is required.");
  const parcels = new Map(model.parcels.map(p => [p.id, p]));
  if (parcels.size !== model.parcels.length) throw new Error("Parcel IDs must be unique.");
  const ids = new Set();
  for (const b of model.buildings) {
    if (!b.id || ids.has(b.id)) throw new Error("Building IDs must be present and unique.");
    ids.add(b.id);
    if (!parcels.has(b.parcelId)) throw new Error(`Building ${b.id} references a missing parcel.`);
    if (!Number.isFinite(b.floors) || b.floors < 1) throw new Error(`Building ${b.id} has invalid floor count.`);
  }
  return Object.freeze({ parcels, buildings: model.buildings });
}

export function selectRendererHorizon(policy, distance) {
  if (!policy || !Array.isArray(policy.horizons)) throw new Error("Renderer horizon manifest is missing.");
  const horizon = policy.horizons.find(h => distance <= h.maxDistance) ?? policy.horizons.at(-1);
  if (!horizon) throw new Error("Renderer policy has no horizons.");
  return Object.freeze({ id: horizon.id, name: horizon.name, representation: horizon.representation,
    fsmState: horizon.fsmState, frameInterval: horizon.frameInterval, updatesPerSecond: horizon.updatesPerSecond });
}

const colorFor = b => b.id.endsWith("hall") ? [0.62,0.69,0.70] :
  b.id.endsWith("library") ? [0.43,0.61,0.68] :
  b.id.endsWith("clinic") ? [0.72,0.62,0.48] : [0.56,0.59,0.61];

function pushFace(out, a,b,c,d,n,color) {
  for (const v of [a,b,c,a,c,d]) out.push(...v,...n,...color);
}
function addBox(out,cx,cy,cz,w,h,d,color,angle=0) {
  const x=w/2,y=h/2,z=d/2,c=Math.cos(angle),s=Math.sin(angle);
  const point=(px,py,pz)=>[cx+px*c+pz*s,cy+py,cz-px*s+pz*c];
  const normal=(nx,ny,nz)=>[nx*c+nz*s,ny,-nx*s+nz*c];
  const faces=[
    [[-x,-y,z],[x,-y,z],[x,y,z],[-x,y,z],[0,0,1]],
    [[x,-y,-z],[-x,-y,-z],[-x,y,-z],[x,y,-z],[0,0,-1]],
    [[-x,-y,-z],[-x,-y,z],[-x,y,z],[-x,y,-z],[-1,0,0]],
    [[x,-y,z],[x,-y,-z],[x,y,-z],[x,y,z],[1,0,0]],
    [[-x,y,z],[x,y,z],[x,y,-z],[-x,y,-z],[0,1,0]],
    [[-x,-y,-z],[x,-y,-z],[x,-y,z],[-x,-y,z],[0,-1,0]]
  ];
  for(const f of faces) pushFace(out,point(...f[0]),point(...f[1]),point(...f[2]),point(...f[3]),normal(...f[4]),color);
}
const mapX=x=>(x-320)*0.12;
const mapZ=y=>(y-210)*0.12;

function addBuilding(out,b,parcel,representation) {
  const g=parcel.geometry,cx=mapX(g.x+g.width/2),cz=mapZ(g.y+g.height/2);
  const w=g.width*0.12*0.76,d=g.height*0.12*0.76,h=b.floors*0.95;
  const color=colorFor(b);
  addBox(out,cx,h/2,cz,w,h,d,color);
  if(representation==="Semantic") return;
  addBox(out,cx,h+0.07,cz,w+0.18,0.14,d+0.18,[0.22,0.31,0.34]);
  if(representation==="Aggregate") return;
  const count=representation==="Interactive"?Math.max(2,Math.floor(w/0.34)):Math.max(2,Math.floor(w/0.72));
  const step=w/(count+1),windowColor=[0.12,0.24,0.31];
  for(let floor=0;floor<b.floors;floor++){
    for(let i=1;i<=count;i++){
      const x=cx-w/2+step*i,y=floor*0.95+0.38;
      addBox(out,x,y,cz+d/2+0.012,0.19,0.34,0.025,windowColor);
      addBox(out,x,y,cz-d/2-0.012,0.19,0.34,0.025,windowColor);
    }
    if(representation==="Interactive"){
      addBox(out,cx-w/2-0.012,floor*0.95+0.48,cz,0.025,0.5,d*0.48,[0.28,0.36,0.39]);
      addBox(out,cx+w/2+0.012,floor*0.95+0.48,cz,0.025,0.5,d*0.48,[0.28,0.36,0.39]);
    }
  }
  addBox(out,cx,0.18,cz+d/2+0.02,0.68,0.42,0.05,[0.12,0.18,0.21]);
  if(representation==="Interactive"){
    for(const side of [-1,1]) {
      addBox(out,cx, h+0.22, cz+side*d*0.28, w*0.82,0.08,0.12,[0.35,0.39,0.39]);
      addBox(out,cx, 0.1, cz+side*(d/2+0.05), w*0.94,0.18,0.12,[0.39,0.37,0.31]);
    }
  }
}

/**
 * Per-entity Renderer cadence cache. Frame numbers are supplied by the host's render loop.
 * A representation/horizon transition bypasses cadence so stale detail is never retained
 * after an observer crosses a policy boundary. Stable entity IDs own cache entries.
 */
export function createRendererUpdateScheduler() {
  const entries = new Map();
  let updated = 0, deferred = 0;
  return Object.freeze({
    resolve(entityId, decision, frameNumber, build) {
      if (!entityId || !Number.isInteger(frameNumber) || frameNumber < 0)
        throw new Error("A stable entity ID and non-negative integer frame number are required.");
      if (!Number.isInteger(decision?.frameInterval) || decision.frameInterval < 1)
        throw new Error("Renderer frameInterval must be a positive integer.");
      const previous = entries.get(entityId);
      const transition = !previous || previous.horizonId !== decision.id ||
        previous.representation !== decision.representation;
      const due = transition || frameNumber % decision.frameInterval === 0;
      if (!due) { deferred++; return previous.geometry; }
      const geometry = build();
      entries.set(entityId, { horizonId: decision.id, representation: decision.representation,
        frameInterval: decision.frameInterval, lastUpdatedFrame: frameNumber, geometry });
      updated++;
      return geometry;
    },
    getStats() { return Object.freeze({ entityCount: entries.size, updated, deferred }); },
    reset() { entries.clear(); updated = 0; deferred = 0; }
  });
}

export function buildCityGeometry(model, policy, camera={x:0,z:0}, {scheduler=null,frameNumber=0}={}) {
  const {parcels,buildings}=validateCityModel(model),out=[],lodCounts={Interactive:0,Near:0,Distant:0,Aggregate:0,Semantic:0};
  if (!Number.isInteger(frameNumber) || frameNumber < 0) throw new Error("frameNumber must be a non-negative integer.");
  addBox(out,0,-0.16,0,84,0.28,64,[0.15,0.20,0.22]);
  for(const street of model.streets) {
    const width=street.mode==="street"?1.55:street.mode==="local"?1.05:0.62;
    for(let i=0;i+1<street.points.length;i++){
      const a=street.points[i],b=street.points[i+1],ax=mapX(a[0]),az=mapZ(a[1]),bx=mapX(b[0]),bz=mapZ(b[1]);
      const dx=bx-ax,dz=bz-az,len=Math.hypot(dx,dz);
      addBox(out,(ax+bx)/2,-0.015,(az+bz)/2,len,0.10,width,
        street.mode==="pedestrian"?[0.34,0.38,0.33]:[0.12,0.15,0.17],Math.atan2(-dz,dx));
      if(street.mode!=="pedestrian"){
        addBox(out,(ax+bx)/2,0.045,(az+bz)/2,len,0.035,width+0.36,[0.38,0.38,0.34],Math.atan2(-dz,dx));
      }
    }
  }
  for(const b of buildings) {
    const parcel=parcels.get(b.parcelId),g=parcel.geometry;
    const x=mapX(g.x+g.width/2),z=mapZ(g.y+g.height/2);
    const distance=Math.hypot(x-camera.x,z-camera.z);
    const decision=selectRendererHorizon(policy,distance);
    const geometry = scheduler
      ? scheduler.resolve(b.id, decision, frameNumber, () => {
          const buildingVertices=[]; addBuilding(buildingVertices,b,parcel,decision.representation);
          return new Float32Array(buildingVertices);
        })
      : (() => { const buildingVertices=[]; addBuilding(buildingVertices,b,parcel,decision.representation); return new Float32Array(buildingVertices); })();
    lodCounts[decision.representation]=(lodCounts[decision.representation]??0)+1;
    for (const value of geometry) out.push(value);
  }
  const square=model.publicRealm?.spaces?.[0];
  if(square && parcels.has(square.parcelId)){
    const g=parcels.get(square.parcelId).geometry;
    addBox(out,mapX(g.x+g.width/2),0.035,mapZ(g.y+g.height/2),g.width*0.12,g.height*0.12*0.12,g.height*0.12,[0.25,0.37,0.29]);
  }
  for(const [x,z] of [[-5,2],[-3,3],[0,2.5],[2,3],[4,2],[-6,-.1],[6,-.1]]){
    addBox(out,x,0.78,z,0.18,1.5,0.18,[0.34,0.24,0.15]);
    addBox(out,x,1.85,z,1.0,1.12,1.0,[0.13,0.34,0.23]);
  }
  return Object.freeze({vertices:new Float32Array(out),vertexCount:out.length/9,buildingCount:buildings.length,lodCounts,
    sourceRevision:model.provenance.revision,provenance:model.provenance.kind,
    scheduler:scheduler?.getStats()??null});
}

const shader=`
struct Camera { viewProjection: mat4x4<f32> };
@group(0) @binding(0) var<uniform> camera: Camera;
struct Out { @builtin(position) position: vec4f, @location(0) normal: vec3f, @location(1) color: vec3f };
@vertex fn vs(@location(0) position:vec3f,@location(1) normal:vec3f,@location(2) color:vec3f)->Out{
 var o:Out; o.position=camera.viewProjection*vec4f(position,1.0); o.normal=normal; o.color=color; return o;
}
@fragment fn fs(i:Out)->@location(0) vec4f{
 let n=normalize(i.normal); let sun=normalize(vec3f(-0.45,0.86,0.34));
 let fill=normalize(vec3f(0.6,0.24,-0.72));
 let diffuse=max(dot(n,sun),0.0); let bounce=max(dot(n,fill),0.0);
 let sky=vec3f(0.24,0.39,0.53)*(0.12+0.28*max(n.y,0.0));
 let lit=i.color*(0.30+0.78*diffuse+0.20*bounce)+sky;
 return vec4f(lit,1.0);
}`;

function perspective(fov,aspect,near,far){
 const f=1/Math.tan(fov/2),nf=1/(near-far);
 return new Float32Array([f/aspect,0,0,0,0,f,0,0,0,0,(far+near)*nf,-1,0,0,2*far*near*nf,0]);
}
function lookAt(eye,target){
 const z=[eye[0]-target[0],eye[1]-target[1],eye[2]-target[2]],zl=Math.hypot(...z);for(let i=0;i<3;i++)z[i]/=zl;
 const x=[z[2],0,-z[0]],xl=Math.hypot(...x);for(let i=0;i<3;i++)x[i]/=xl;
 const y=[z[1]*x[2]-z[2]*x[1],z[2]*x[0]-z[0]*x[2],z[0]*x[1]-z[1]*x[0]];
 return new Float32Array([x[0],y[0],z[0],0,x[1],y[1],z[1],0,x[2],y[2],z[2],0,-(x[0]*eye[0]+x[1]*eye[1]+x[2]*eye[2]),-(y[0]*eye[0]+y[1]*eye[1]+y[2]*eye[2]),-(z[0]*eye[0]+z[1]*eye[1]+z[2]*eye[2]),1]);
}
function multiply(a,b){const o=new Float32Array(16);for(let c=0;c<4;c++)for(let r=0;r<4;r++)o[c*4+r]=a[r]*b[c*4]+a[4+r]*b[c*4+1]+a[8+r]*b[c*4+2]+a[12+r]*b[c*4+3];return o;}

export async function startCityWorld({canvas,modelUrl="../../data/districts/civic-quarter.json",policyUrl="../renderer-policy.json",onStatus=()=>{},onSelection=()=>{}}={}) {
  if(!canvas) throw new Error("A WebGPU canvas is required.");
  if(!navigator.gpu) throw new Error("WebGPU is unavailable in this browser.");
  const [modelResponse,policyResponse]=await Promise.all([fetch(modelUrl),fetch(policyUrl)]);
  if(!modelResponse.ok||!policyResponse.ok) throw new Error("City model or Renderer policy manifest could not be loaded.");
  const model=await modelResponse.json(),policy=await policyResponse.json();
  validateCityModel(model);
  const adapter=await navigator.gpu.requestAdapter();if(!adapter)throw new Error("No compatible WebGPU adapter.");
  const device=await adapter.requestDevice(),context=canvas.getContext("webgpu"),format=navigator.gpu.getPreferredCanvasFormat();
  context.configure({device,format,alphaMode:"opaque"});
  const module=device.createShaderModule({code:shader}),info=await module.getCompilationInfo();
  const errors=info.messages.filter(m=>m.type==="error");if(errors.length)throw new Error(errors.map(e=>e.message).join("\n"));
  const pipeline=device.createRenderPipeline({layout:"auto",vertex:{module,entryPoint:"vs",buffers:[{arrayStride:36,attributes:[{shaderLocation:0,offset:0,format:"float32x3"},{shaderLocation:1,offset:12,format:"float32x3"},{shaderLocation:2,offset:24,format:"float32x3"}]}]},fragment:{module,entryPoint:"fs",targets:[{format}]},primitive:{topology:"triangle-list",cullMode:"back"},depthStencil:{format:"depth24plus",depthWriteEnabled:true,depthCompare:"less"}});
  const cameraBuffer=device.createBuffer({size:64,usage:GPUBufferUsage.UNIFORM|GPUBufferUsage.COPY_DST});
  const bind=device.createBindGroup({layout:pipeline.getBindGroupLayout(0),entries:[{binding:0,resource:{buffer:cameraBuffer}}]});
  const scheduler=createRendererUpdateScheduler();
  const state={x:0,y:2.0,z:14,yaw:0,pitch:-0.08,keys:new Set(),last:0,frameNumber:0,selected:null,buffer:null,count:0,mesh:null,dirty:true,depth:null,scheduler};
  const destinations=document.querySelector("#city-destinations");
  if(destinations){destinations.replaceChildren();for(const b of model.buildings){const button=document.createElement("button");button.type="button";button.textContent=b.name;button.addEventListener("click",()=>{state.selected=b;onSelection(b);});destinations.append(button);}}
  const selectMesh=()=>{const mesh=buildCityGeometry(model,policy,{x:state.x,z:state.z},{scheduler:state.scheduler,frameNumber:state.frameNumber});if(state.buffer)state.buffer.destroy();state.buffer=device.createBuffer({size:Math.max(4,mesh.vertices.byteLength),usage:GPUBufferUsage.VERTEX|GPUBufferUsage.COPY_DST});device.queue.writeBuffer(state.buffer,0,mesh.vertices);state.count=mesh.vertexCount;state.mesh=mesh;state.dirty=false;onStatus({adapter:adapter.info?.description??"WebGPU adapter",...mesh});};
  selectMesh();
  canvas.addEventListener("click",()=>canvas.requestPointerLock?.());
  document.addEventListener("mousemove",e=>{if(document.pointerLockElement===canvas){state.yaw-=e.movementX*.002;state.pitch=Math.max(-0.55,Math.min(0.35,state.pitch-e.movementY*.0015));}});
  document.addEventListener("keydown",e=>{if(["KeyW","KeyA","KeyS","KeyD"].includes(e.code)){state.keys.add(e.code);if(document.pointerLockElement===canvas)e.preventDefault();}});
  document.addEventListener("keyup",e=>state.keys.delete(e.code));window.addEventListener("blur",()=>state.keys.clear());
  const draw=now=>{
    state.frameNumber++;
    const dt=Math.min(.04,(now-state.last)/1000||0);state.last=now;
    const speed=state.keys.has("ShiftLeft")?7:3.4,forward=(state.keys.has("KeyW")?1:0)-(state.keys.has("KeyS")?1:0),side=(state.keys.has("KeyD")?1:0)-(state.keys.has("KeyA")?1:0);
    state.x+=Math.sin(state.yaw)*forward*speed*dt+Math.cos(state.yaw)*side*speed*dt;
    state.z-=Math.cos(state.yaw)*forward*speed*dt-Math.sin(state.yaw)*side*speed*dt;
    state.x=Math.max(-20,Math.min(20,state.x));state.z=Math.max(-20,Math.min(20,state.z));
    if(state.dirty||Math.hypot(state.x-state.lastMeshX,state.z-state.lastMeshZ)>1.5){selectMesh();state.lastMeshX=state.x;state.lastMeshZ=state.z;}
    const width=canvas.clientWidth,height=canvas.clientHeight,dpr=Math.min(devicePixelRatio||1,2);
    if(canvas.width!==Math.floor(width*dpr)||canvas.height!==Math.floor(height*dpr)){canvas.width=Math.floor(width*dpr);canvas.height=Math.floor(height*dpr);if(state.depth)state.depth.destroy();state.depth=device.createTexture({size:[canvas.width,canvas.height,1],format:"depth24plus",usage:GPUTextureUsage.RENDER_ATTACHMENT});}
    const cp=Math.cos(state.pitch),fx=Math.sin(state.yaw)*cp,fy=Math.sin(state.pitch),fz=-Math.cos(state.yaw)*cp;
    const eye=[state.x,state.y,state.z],target=[state.x+fx,state.y+fy,state.z+fz],vp=multiply(perspective(Math.PI/3,canvas.width/canvas.height,.08,180),lookAt(eye,target));
    device.queue.writeBuffer(cameraBuffer,0,vp);
    const encoder=device.createCommandEncoder(),pass=encoder.beginRenderPass({colorAttachments:[{view:context.getCurrentTexture().createView(),clearValue:{r:.035,g:.075,b:.11,a:1},loadOp:"clear",storeOp:"store"}],depthStencilAttachment:{view:state.depth.createView(),depthClearValue:1,depthLoadOp:"clear",depthStoreOp:"store"}});
    pass.setPipeline(pipeline);pass.setBindGroup(0,bind);pass.setVertexBuffer(0,state.buffer);pass.draw(state.count);pass.end();device.queue.submit([encoder.finish()]);
    requestAnimationFrame(draw);
  };
  state.lastMeshX=state.x;state.lastMeshZ=state.z;requestAnimationFrame(draw);
  return Object.freeze({model,policy,adapter:adapter.info?.description??"WebGPU adapter",get state(){return state;}});
}
