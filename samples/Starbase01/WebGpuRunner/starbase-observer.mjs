const HANGAR_BOUNDS = Object.freeze({
  min: Object.freeze([-5.35, -11.12, 4.45]),
  max: Object.freeze([5.35, -4.9, 13.65])
});

const DEFAULT_PROJECTION = Object.freeze({
  verticalFovRadians: 0.78,
  near: 0.1,
  far: 500
});

function vector3(value, name) {
  if (!Array.isArray(value) || value.length !== 3 || !value.every(Number.isFinite)) {
    throw new TypeError(name + " must be a finite three-number array.");
  }
  return value.map(Number);
}

function normalize(value) {
  const length = Math.hypot(...value);
  if (length < 1e-8) throw new RangeError("Observer up/direction vectors must be non-zero.");
  return value.map(component => component / length);
}

function cross(a,b) {
  return [a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
}

function dot(a,b) { return a[0]*b[0]+a[1]*b[1]+a[2]*b[2]; }

function multiply(a,b) {
  const out=new Float32Array(16);
  for(let c=0;c<4;c++) for(let r=0;r<4;r++) {
    out[c*4+r]=a[r]*b[c*4]+a[4+r]*b[c*4+1]+a[8+r]*b[c*4+2]+a[12+r]*b[c*4+3];
  }
  return out;
}

function perspective(fov,aspect,near,far) {
  const f=1/Math.tan(fov/2),nf=1/(near-far);
  return new Float32Array([
    f/aspect,0,0,0,
    0,f,0,0,
    0,0,far*nf,-1,
    0,0,far*near*nf,0
  ]);
}

function lookAt(eye,target,up) {
  const z=normalize(eye.map((value,index)=>value-target[index]));
  const x=normalize(cross(up,z)),y=cross(z,x);
  return new Float32Array([
    x[0],y[0],z[0],0,
    x[1],y[1],z[1],0,
    x[2],y[2],z[2],0,
    -dot(x,eye),-dot(y,eye),-dot(z,eye),1
  ]);
}

export function isInsideStarbaseHangar(position) {
  let point;
  try { point=vector3(position,"position"); } catch { return false; }
  return point.every((value,index)=>value>=HANGAR_BOUNDS.min[index] && value<=HANGAR_BOUNDS.max[index]);
}

export function createStarbaseHangarObserverPose() {
  return {
    position: [0,-9.35,13.1],
    target: [0,-9.62,8.25],
    up: [0,1,0],
    ...DEFAULT_PROJECTION
  };
}

export function interpolateStarbaseObserverPose(from,to,progress) {
  if (!Number.isFinite(progress) || progress<0 || progress>1) {
    throw new RangeError("Observer interpolation progress must be between zero and one.");
  }
  if (progress===0 || progress===1) {
    const endpoint=progress===0?from:to;
    return {
      position:vector3(endpoint.position,"endpoint.position"),
      target:vector3(endpoint.target,"endpoint.target"),
      up:vector3(endpoint.up??[0,1,0],"endpoint.up"),
      verticalFovRadians:endpoint.verticalFovRadians??DEFAULT_PROJECTION.verticalFovRadians,
      near:endpoint.near??DEFAULT_PROJECTION.near,
      far:endpoint.far??DEFAULT_PROJECTION.far
    };
  }
  const a=from,b=to;
  const mix=(left,right)=>left.map((value,index)=>value+(right[index]-value)*progress);
  const projection=a.verticalFovRadians+(b.verticalFovRadians-a.verticalFovRadians)*progress;
  return {
    position:mix(vector3(a.position,"from.position"),vector3(b.position,"to.position")),
    target:mix(vector3(a.target,"from.target"),vector3(b.target,"to.target")),
    up:normalize(mix(vector3(a.up??[0,1,0],"from.up"),vector3(b.up??[0,1,0],"to.up"))),
    verticalFovRadians:projection,
    near:a.near+(b.near-a.near)*progress,
    far:a.far+(b.far-a.far)*progress
  };
}

/**
 * Builds an API-neutral observer frame for the starbase-01.world coordinate space.
 * The host supplies pose, projection, and drawing-buffer viewport; Visualize owns portrayal.
 */
export function createStarbaseObserverFrame(input) {
  if (!input || typeof input!=="object") throw new TypeError("Observer frame input is required.");
  const position=vector3(input.position,"position");
  const target=vector3(input.target,"target");
  const up=normalize(vector3(input.up??[0,1,0],"up"));
  if (Math.hypot(...position.map((value,index)=>value-target[index]))<1e-6) {
    throw new RangeError("Observer position and target must differ.");
  }
  const viewportWidth=input.viewportWidth,viewportHeight=input.viewportHeight;
  if (!Number.isInteger(viewportWidth)||viewportWidth<=0||!Number.isInteger(viewportHeight)||viewportHeight<=0) {
    throw new RangeError("Observer viewport dimensions must be positive integers in drawing-buffer pixels.");
  }
  const verticalFovRadians=input.verticalFovRadians??DEFAULT_PROJECTION.verticalFovRadians;
  const near=input.near??DEFAULT_PROJECTION.near;
  const far=input.far??DEFAULT_PROJECTION.far;
  if (!Number.isFinite(verticalFovRadians)||verticalFovRadians<=0||verticalFovRadians>=Math.PI) {
    throw new RangeError("Vertical field of view must be between zero and PI radians.");
  }
  if (!Number.isFinite(near)||!Number.isFinite(far)||near<=0||far<=near) {
    throw new RangeError("Projection clipping planes must satisfy 0 < near < far.");
  }
  const view=lookAt(position,target,up);
  const projection=perspective(verticalFovRadians,viewportWidth/viewportHeight,near,far);
  return {
    schema:"visualize.starbase-observer-frame.v1",
    coordinateSpaceId:"starbase-01.world",
    pose:{position,target,up},
    projection:{verticalFovRadians,near,far},
    viewport:{width:viewportWidth,height:viewportHeight},
    viewProjection:multiply(projection,view)
  };
}

export function createStarbaseHangarObserverFrame(viewport) {
  return createStarbaseObserverFrame({
    ...createStarbaseHangarObserverPose(),
    viewportWidth:viewport?.width,
    viewportHeight:viewport?.height
  });
}
