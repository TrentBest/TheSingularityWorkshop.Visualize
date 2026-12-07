import test from "node:test";
import assert from "node:assert/strict";
import { buildStarbaseGeometry } from "./starbase-geometry.mjs";

test("Starbase 01 has stable scene and coordinate identity", () => {
  const scene = buildStarbaseGeometry();
  assert.equal(scene.sceneId, "starbase-01.exterior");
  assert.equal(scene.coordinateSpaceId, "starbase-01.world");
  assert.deepEqual(scene.coordinateSystem, { handedness:"right", units:"metres", up:"+Y", forward:"+Z" });
});

test("geometry is a finite, non-empty triangle-list vertex stream", () => {
  const { vertices, vertexStrideBytes, components } = buildStarbaseGeometry();
  assert.equal(vertexStrideBytes, 24);
  assert.ok(vertices instanceof Float32Array);
  assert.ok(vertices.length > 10000);
  assert.equal(vertices.length % 18, 0, "each triangle has three six-float vertices");
  assert.ok([...vertices].every(Number.isFinite));
  assert.ok(components.length >= 70);
});

test("all component identities are unique and their ranges cover the mesh", () => {
  const { vertices, components } = buildStarbaseGeometry();
  const ids = components.map(c => c.id);
  assert.equal(new Set(ids).size, ids.length);
  let cursor = 0;
  for (const component of components) {
    assert.ok(component.id.length > 0);
    assert.equal(component.firstVertex, cursor);
    assert.ok(component.vertexCount > 0);
    assert.equal(component.vertexCount % 3, 0);
    cursor += component.vertexCount;
  }
  assert.equal(cursor * 6, vertices.length);
});

test("the exterior contains the expected authored station systems", () => {
  const { components } = buildStarbaseGeometry();
  const kinds = new Set(components.map(c => c.kind));
  for (const kind of ["habitat-ring","service-spine","docking-arm","docking-berth","hangar","solar-array","antenna-dish","navigation-light"]) {
    assert.ok(kinds.has(kind), "missing station system: " + kind);
  }
  for (let i=0;i<4;i++) assert.ok(components.some(c => c.id === "dock."+i+".berth"));
  const stars = components.filter(c => c.kind === "background-star");
  assert.equal(stars.length, 180, "the authored sky should contain 180 deterministic stars");
  assert.ok(stars.every(c => c.id.startsWith("sky.star.")));
  const planet = components.find(c => c.id === "planet.surface");
  assert.ok(planet, "planetary backdrop must be present");
  assert.equal(planet.kind, "planet-surface");
  assert.equal(planet.radius, 105);
  assert.deepEqual(planet.center, [0,-145,0]);
});

test("rebuilding the same station produces byte-identical geometry and component ranges", () => {
  const first = buildStarbaseGeometry();
  const second = buildStarbaseGeometry();
  assert.deepEqual(first.vertices, second.vertices);
  assert.deepEqual(first.components, second.components);
});
