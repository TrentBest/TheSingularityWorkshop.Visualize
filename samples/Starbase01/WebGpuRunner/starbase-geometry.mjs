/**
 * Deterministic, metre-scale procedural geometry for Starbase 01.
 * Vertex layout: position.xyz + linear RGB, float32, triangle list.
 * Coordinate frame: right-handed, +X right, +Y up, +Z forward.
 */
const TAU = Math.PI * 2;
const components = [];
const vertices = [];

function vertex(p, c) { vertices.push(p[0], p[1], p[2], c[0], c[1], c[2]); }
function begin(id, kind) {
  const firstVertex = vertices.length / 6;
  return (extra = {}) => components.push({ id, kind, firstVertex, vertexCount: vertices.length / 6 - firstVertex, ...extra });
}
function triangle(a, b, c, color) { vertex(a, color); vertex(b, color); vertex(c, color); }
function quad(a, b, c, d, color) {
  vertex(a, color); vertex(b, color); vertex(c, color);
  vertex(a, color); vertex(c, color); vertex(d, color);
}
function box(id, center, size, color, kind = "structure") {
  const end = begin(id, kind);
  const [x,y,z] = center, [hx,hy,hz] = size.map(v => v / 2);
  const p = [
    [x-hx,y-hy,z-hz],[x+hx,y-hy,z-hz],[x+hx,y+hy,z-hz],[x-hx,y+hy,z-hz],
    [x-hx,y-hy,z+hz],[x+hx,y-hy,z+hz],[x+hx,y+hy,z+hz],[x-hx,y+hy,z+hz]
  ];
  quad(p[0],p[1],p[2],p[3],color); quad(p[5],p[4],p[7],p[6],color);
  quad(p[4],p[0],p[3],p[7],color); quad(p[1],p[5],p[6],p[2],color);
  quad(p[3],p[2],p[6],p[7],color); quad(p[4],p[5],p[1],p[0],color);
  end({ center, size });
}
function cylinder(id, a, b, radius, color, segments = 16, kind = "truss") {
  const end = begin(id, kind);
  const axis = b.map((v,i) => v-a[i]);
  const length = Math.hypot(...axis);
  const n = axis.map(v => v / length);
  const helper = Math.abs(n[1]) < 0.9 ? [0,1,0] : [1,0,0];
  const u = [n[1]*helper[2]-n[2]*helper[1], n[2]*helper[0]-n[0]*helper[2], n[0]*helper[1]-n[1]*helper[0]];
  const ul = Math.hypot(...u); for (let i=0;i<3;i++) u[i] /= ul;
  const v = [n[1]*u[2]-n[2]*u[1], n[2]*u[0]-n[0]*u[2], n[0]*u[1]-n[1]*u[0]];
  const ring = (origin, angle) => origin.map((q,i)=>q+radius*(u[i]*Math.cos(angle)+v[i]*Math.sin(angle)));
  for(let i=0;i<segments;i++){
    const t0=TAU*i/segments,t1=TAU*(i+1)/segments;
    const a0=ring(a,t0),a1=ring(a,t1),b0=ring(b,t0),b1=ring(b,t1);
    quad(a0,b0,b1,a1,color);
    triangle(a,a1,a0,color);
    triangle(b,b0,b1,color);
  }
  end({ start:a, end:b, radius });
}
function torus(id, majorRadius, tubeRadius, color, segments = 96, sides = 12) {
  const end = begin(id, "habitat-ring");
  const point = (u,v) => {
    const r=majorRadius+tubeRadius*Math.cos(v);
    return [r*Math.cos(u),tubeRadius*Math.sin(v),r*Math.sin(u)];
  };
  for(let i=0;i<segments;i++) for(let j=0;j<sides;j++){
    const u0=TAU*i/segments,u1=TAU*(i+1)/segments;
    const v0=TAU*j/sides,v1=TAU*(j+1)/sides;
    quad(point(u0,v0),point(u1,v0),point(u1,v1),point(u0,v1),color);
  }
  end({ majorRadius, tubeRadius, segments, sides });
}
function sphere(id, center, radius, colorAt, latitudeSegments = 40, longitudeSegments = 64) {
  const end = begin(id, "planet-surface");
  const point = (latitude, longitude) => {
    const c = Math.cos(latitude);
    return [
      center[0] + radius * c * Math.cos(longitude),
      center[1] + radius * Math.sin(latitude),
      center[2] + radius * c * Math.sin(longitude)
    ];
  };
  for (let lat = 0; lat < latitudeSegments; lat++) {
    const a0 = -Math.PI / 2 + Math.PI * lat / latitudeSegments;
    const a1 = -Math.PI / 2 + Math.PI * (lat + 1) / latitudeSegments;
    for (let lon = 0; lon < longitudeSegments; lon++) {
      const b0 = TAU * lon / longitudeSegments;
      const b1 = TAU * (lon + 1) / longitudeSegments;
      const p00 = point(a0, b0), p01 = point(a0, b1);
      const p10 = point(a1, b0), p11 = point(a1, b1);
      quad(p00, p10, p11, p01, colorAt((a0+a1)/2, (b0+b1)/2));
    }
  }
  end({ center, radius, latitudeSegments, longitudeSegments });
}
function panel(id, center, size, color) {
  box(id, center, size, color, "solar-array");
  // Thin transverse ribs make the arrays read as engineered surfaces at distance.
  const [x,y,z]=center,[sx,sy,sz]=size;
  const count=10;
  for(let i=1;i<count;i++){
    const px=x-sx/2+sx*i/count;
    box(id+".rib."+i,[px,y+sy/2+0.012,z],[0.035,0.025,sz*0.96],[0.26,0.42,0.56],"solar-array-rib");
  }
}

function starfield(count = 180) {
  // Fixed-seed xorshift sequence keeps the sky byte-identical across builds.
  let state = 0x51ba5e01;
  const random = () => {
    state ^= state << 13; state ^= state >>> 17; state ^= state << 5;
    return (state >>> 0) / 4294967296;
  };
  for (let i = 0; i < count; i++) {
    const y = random() * 2 - 1;
    const angle = random() * TAU;
    const radial = Math.sqrt(1 - y * y);
    const shell = 290 + random() * 35;
    const center = [radial * Math.cos(angle) * shell, y * shell, radial * Math.sin(angle) * shell];
    const size = 0.12 + random() * 0.25;
    const color = [0.48 + random() * 0.28, 0.62 + random() * 0.28, 0.72 + random() * 0.28];
    const end = begin("sky.star." + String(i).padStart(3, "0"), "background-star");
    const [x, sy, z] = center;
    // Two crossed quads keep the point visible from arbitrary survey angles.
    quad([x-size,sy-size,z],[x+size,sy-size,z],[x+size,sy+size,z],[x-size,sy+size,z],color);
    quad([x,sy-size,z-size],[x,sy-size,z+size],[x,sy+size,z+size],[x,sy+size,z-size],color);
    end({ center, size });
  }
}

function addHangarInterior() {
  // Bay envelope: interior remains spatially connected to the exterior module at z=9.
  box("hangar.bay.floor",[0,-11.35,9],[11.4,0.35,9.6],[0.24,0.34,0.42],"hangar-floor");
  box("hangar.bay.ceiling",[0,-4.65,9],[12,0.35,10],[0.25,0.34,0.42],"hangar-ceiling");
  box("hangar.bay.port-wall",[-5.8,-8,9],[0.4,7,10],[0.28,0.38,0.47],"hangar-wall");
  box("hangar.bay.starboard-wall",[5.8,-8,9],[0.4,7,10],[0.28,0.38,0.47],"hangar-wall");
  box("hangar.bay.rear-wall",[0,-8,4.2],[12,7,0.4],[0.25,0.35,0.44],"hangar-wall");

  // The exterior-facing +Z opening is framed, not filled by a solid door panel.
  box("hangar.bay.door-frame.port",[-5.25,-8,14.05],[1.1,7,0.45],[0.42,0.54,0.62],"hangar-door-frame");
  box("hangar.bay.door-frame.starboard",[5.25,-8,14.05],[1.1,7,0.45],[0.42,0.54,0.62],"hangar-door-frame");
  box("hangar.bay.door-lintel",[0,-4.95,14.05],[9.5,0.75,0.45],[0.42,0.54,0.62],"hangar-door-frame");
  box("hangar.bay.threshold",[0,-11.12,14.05],[9.5,0.48,0.65],[0.56,0.62,0.65],"hangar-threshold");

  // Floor markings, service rails, structural ribs, and ceiling luminaires.
  box("hangar.bay.deck.centerline",[0,-11.16,9],[0.12,0.025,8.3],[0.95,0.66,0.28],"hangar-marking");
  for (let i=0;i<7;i++) {
    const z=5.2+i*1.25;
    box("hangar.bay.deck.port-marker."+i,[-4.55,-11.16,z],[0.48,0.025,0.12],[0.9,0.62,0.24],"hangar-marking");
    box("hangar.bay.deck.starboard-marker."+i,[4.55,-11.16,z],[0.48,0.025,0.12],[0.9,0.62,0.24],"hangar-marking");
  }
  for (let i=0;i<4;i++) {
    const z=5.3+i*2.35;
    box("hangar.bay.rib.port."+i,[-5.35,-8,z],[0.18,6.1,0.28],[0.48,0.59,0.66],"hangar-rib");
    box("hangar.bay.rib.starboard."+i,[5.35,-8,z],[0.18,6.1,0.28],[0.48,0.59,0.66],"hangar-rib");
    box("hangar.bay.ceiling.light."+i,[0,-4.88,z],[4.4,0.06,0.22],[0.42,0.9,0.88],"hangar-light");
  }
  box("hangar.bay.port.service-rail",[-4.85,-10.45,9],[0.18,0.18,8.2],[0.48,0.59,0.66],"hangar-service-rail");
  box("hangar.bay.starboard.service-rail",[4.85,-10.45,9],[0.18,0.18,8.2],[0.48,0.59,0.66],"hangar-service-rail");
  box("hangar.bay.port.catwalk",[-5.0,-6.15,9],[1.1,0.2,8.4],[0.34,0.45,0.53],"hangar-catwalk");
  box("hangar.bay.starboard.catwalk",[5.0,-6.15,9],[1.1,0.2,8.4],[0.34,0.45,0.53],"hangar-catwalk");

  // Shuttle 07 is a deliberately simple authored placeholder, not a Physics body or flight model.
  cylinder("shuttle-07.hull",[0,-9.72,6.65],[0,-9.72,10.65],0.43,[0.62,0.72,0.8],24,"shuttle-hull");
  box("shuttle-07.wing.port",[-1.12,-9.78,8.35],[2.35,0.14,1.05],[0.48,0.6,0.7],"shuttle-wing");
  box("shuttle-07.wing.starboard",[1.12,-9.78,8.35],[2.35,0.14,1.05],[0.48,0.6,0.7],"shuttle-wing");
  box("shuttle-07.tail-fin",[0,-9.18,7.1],[0.16,1.0,0.82],[0.42,0.54,0.64],"shuttle-fin");
  box("shuttle-07.tail-plane",[0,-9.72,7.12],[1.7,0.12,0.62],[0.43,0.56,0.66],"shuttle-wing");
  box("shuttle-07.cockpit-canopy",[0,-9.3,9.95],[0.72,0.28,0.88],[0.2,0.62,0.72],"shuttle-canopy");
  cylinder("shuttle-07.engine.port",[-0.24,-9.72,6.62],[-0.24,-9.72,6.18],0.18,[0.92,0.48,0.22],16,"shuttle-engine");
  cylinder("shuttle-07.engine.starboard",[0.24,-9.72,6.62],[0.24,-9.72,6.18],0.18,[0.92,0.48,0.22],16,"shuttle-engine");
  box("station.shuttle-07.airlock",[-0.48,-9.7,7.75],[0.14,0.78,0.72],[0.94,0.64,0.28],"shuttle-airlock");
  box("shuttle-07.airlock-step",[-0.86,-10.2,7.75],[0.72,0.12,0.9],[0.56,0.65,0.7],"shuttle-access");
  box("ship.shuttle-07.pilot-seat",[0,-9.05,9.48],[0.38,0.58,0.42],[0.88,0.68,0.34],"pilot-seat");
  box("shuttle-07.pilot-console",[0,-9.15,10.08],[0.86,0.12,0.32],[0.2,0.82,0.76],"pilot-console");
}

export function buildStarbaseGeometry() {
  vertices.length=0; components.length=0;
  // Fixed-seed distant starfield: visual backdrop, not physical celestial bodies.
  starfield();
  // Planetary backdrop: authored visual survey geometry, not a Physics body.
  sphere("planet.surface", [0,-145,0], 105, (latitude, longitude) => {
    const latitudeBand = Math.abs(Math.sin(latitude));
    const coast = Math.sin(longitude * 3.1 + Math.sin(latitude * 5)) * 0.5 + 0.5;
    if (latitudeBand > 0.88) return [0.56,0.68,0.72];
    if (coast > 0.68) return [0.22,0.43,0.46];
    if (coast > 0.52) return [0.16,0.32,0.35];
    return [0.08,0.19,0.29];
  }, 48, 72);
  // Rotating habitat ring and its non-rotating service spine.
  torus("habitat.rotating-ring", 18, 1.15, [0.38,0.57,0.72]);
  cylinder("central.service-spine",[0,-23,0],[0,23,0],1.25,[0.52,0.62,0.7],24,"service-spine");
  cylinder("upper.hub",[0,13,0],[0,21,0],3.2,[0.72,0.77,0.8],32,"hub");
  cylinder("lower.hub",[0,-21,0],[0,-13,0],3.0,[0.56,0.65,0.73],32,"hub");
  // Four structural spokes tie the ring to the hub; repeated at two axial planes.
  for(let i=0;i<4;i++){
    const a=TAU*i/4;
    const x=Math.cos(a),z=Math.sin(a);
    cylinder("ring.spoke."+i,[x*3,0,z*3],[x*16.8,0,z*16.8],0.42,[0.58,0.68,0.75],12);
    cylinder("ring.spoke."+i+".upper",[x*3,2.2,z*3],[x*16.8,2.2,z*16.8],0.22,[0.35,0.48,0.58],10);
    cylinder("ring.spoke."+i+".lower",[x*3,-2.2,z*3],[x*16.8,-2.2,z*16.8],0.22,[0.35,0.48,0.58],10);
  }
  // Four docking berths on the lower hub, each with approach collar and guide truss.
  for(let i=0;i<4;i++){
    const a=TAU*i/4, x=Math.cos(a), z=Math.sin(a);
    const inner=[x*3,-16,z*3], outer=[x*13,-16,z*13];
    cylinder("dock."+i+".arm",inner,outer,0.7,[0.66,0.72,0.76],16,"docking-arm");
    cylinder("dock."+i+".collar",[x*12,-16,z*12],[x*14,-16,z*14],1.65,[0.86,0.62,0.28],24,"docking-collar");
    box("dock."+i+".berth",[x*16,-16,z*16],[5.2,3.4,7.5],[0.34,0.43,0.53],"docking-berth");
    box("dock."+i+".beacon",[x*16,-13.8,z*16],[0.55,0.5,0.55],[0.22,0.9,0.75],"navigation-beacon");
  }
  // The primary module is a shell, not a solid block: its +Z threshold opens into a testable interior.
  addHangarInterior();
  box("industrial.module.port",[-9,-9,-3],[8,6,9],[0.42,0.47,0.52],"industrial-module");
  box("industrial.module.starboard",[9,-9,-3],[8,6,9],[0.42,0.47,0.52],"industrial-module");
  // Solar wings extend from the upper service mast.
  cylinder("solar.port.boom",[-3,19,0],[-30,19,0],0.38,[0.55,0.65,0.72]);
  cylinder("solar.starboard.boom",[3,19,0],[30,19,0],0.38,[0.55,0.65,0.72]);
  panel("solar.port.array",[-20,19,0],[18,0.32,7],[0.12,0.28,0.48]);
  panel("solar.starboard.array",[20,19,0],[18,0.32,7],[0.12,0.28,0.48]);
  // Communications mast and antenna dish.
  cylinder("comms.mast",[0,20,0],[0,30,0],0.22,[0.76,0.79,0.82],12,"antenna");
  cylinder("comms.dish.support",[0,27,0],[0,27,4],0.12,[0.76,0.79,0.82],10,"antenna");
  cylinder("comms.dish",[0,27,4],[0,27,5.4],1.9,[0.66,0.73,0.78],32,"antenna-dish");
  // Low-profile running lights around the habitat circumference.
  for(let i=0;i<48;i++){
    const a=TAU*i/48;
    box("ring.light."+i,[18.9*Math.cos(a),0,18.9*Math.sin(a)],[0.42,0.16,0.42],[0.2,0.82,0.76],"navigation-light");
  }
  return {
    sceneId: "starbase-01.exterior",
    coordinateSpaceId: "starbase-01.world",
    coordinateSystem: { handedness:"right", units:"metres", up:"+Y", forward:"+Z" },
    vertexStrideBytes: 24,
    vertices: new Float32Array(vertices),
    components: components.map(component => ({ ...component })),
    assemblies: [
      {
        id: "station.starbase-01",
        kind: "station",
        componentIds: components
          .filter(component => !component.id.startsWith("sky.") && component.id !== "planet.surface")
          .map(component => component.id)
      },
      {
        id: "station.hangar-bay-01",
        kind: "hangar",
        componentIds: components
          .filter(component => component.id.startsWith("hangar.bay.") ||
            component.id.startsWith("shuttle-07.") ||
            component.id === "station.shuttle-07.airlock" ||
            component.id === "ship.shuttle-07.pilot-seat")
          .map(component => component.id)
      },
      {
        id: "station.shuttle-07",
        kind: "shuttle",
        componentIds: components
          .filter(component => component.id.startsWith("shuttle-07.") ||
            component.id === "station.shuttle-07.airlock" ||
            component.id === "ship.shuttle-07.pilot-seat")
          .map(component => component.id)
      }
    ]
  };
}
