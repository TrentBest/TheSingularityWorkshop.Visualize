import test from "node:test";
import assert from "node:assert/strict";
import { parseVisualizerBrowserSubmission } from "./browser-submission.mjs";

const matrix = [1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1];
const fixture = () => ({
  schema: "visualize.browser-submission.v1",
  source: { sourceId: "fixture", sourceRevision: 2, sourceRevisionId: "rev:2" },
  view: { observerPosition: [0,0,5], viewMatrix: [...matrix], projectionMatrix: [...matrix] },
  commands: [{
    geometryId: 10, materialId: 20, worldTransform: [...matrix],
    indexCount: 3, firstIndex: 0, baseVertex: 0, representation: "interactive",
    instanceResourceId: 30, instanceCount: 1, firstInstance: 0, entityId: 7, partId: 8
  }],
  geometries: [{ id: 10, revision: 1, vertexLayout: "position.xyz.float32", positions: [0,0,0,1,0,0,0,1,0], indexFormat: "uint32", indices: [0,1,2] }],
  materials: [{ id: 20, revision: 1, baseColorLinear: [1,1,1,1], isDoubleSided: false }],
  instances: [{ id: 30, revision: 1, instanceLayout: "matrix4x4.row-major.float32+rgba.float32", values: [{ worldTransform: [...matrix], colorLinear: [1,1,1,1] }] }],
  imageCompositions: [{ imageId: 1, sourceBucket: 2, contentRevision: 3, sourceRevision: 4, observerRevision: 5, pixelWidth: 16, pixelHeight: 16, layer: 0 }]
});

test("accepts a complete v1 submission and JSON text", () => {
  const value = fixture();
  assert.equal(parseVisualizerBrowserSubmission(value).schema, value.schema);
  assert.equal(parseVisualizerBrowserSubmission(JSON.stringify(value)).commands.length, 1);
});

test("accepts every Renderer representation level", () => {
  for (const representation of ["interactive", "near", "distant", "aggregate", "semantic"]) {
    const value = fixture();
    value.commands[0].representation = representation;
    assert.equal(parseVisualizerBrowserSubmission(value).commands[0].representation, representation);
  }
});

test("returns a detached, deeply immutable validated snapshot", () => {
  const value = fixture();
  const parsed = parseVisualizerBrowserSubmission(value);

  value.source.sourceRevision = 999;
  value.view.observerPosition[0] = 999;
  value.commands[0].indexCount = 0;
  value.geometries[0].positions[0] = 999;
  value.instances[0].values[0].colorLinear[0] = 0;

  assert.equal(parsed.source.sourceRevision, 2);
  assert.equal(parsed.view.observerPosition[0], 0);
  assert.equal(parsed.commands[0].indexCount, 3);
  assert.equal(parsed.geometries[0].positions[0], 0);
  assert.equal(parsed.instances[0].values[0].colorLinear[0], 1);
  assert.ok(Object.isFrozen(parsed));
  assert.ok(Object.isFrozen(parsed.source));
  assert.ok(Object.isFrozen(parsed.view.observerPosition));
  assert.ok(Object.isFrozen(parsed.commands[0]));
  assert.ok(Object.isFrozen(parsed.geometries[0].indices));
  assert.ok(Object.isFrozen(parsed.instances[0].values[0]));
  assert.throws(() => { parsed.commands[0].indexCount = 0; }, TypeError);
});

test("rejects unknown schema versions and malformed JSON", () => {
  const value = fixture(); value.schema = "visualize.browser-submission.v2";
  assert.throws(() => parseVisualizerBrowserSubmission(value), /schema/);
  assert.throws(() => parseVisualizerBrowserSubmission("{"), /JSON/);
});

test("rejects missing resources, duplicate IDs, and unsafe integer IDs", () => {
  const missing = fixture(); missing.commands[0].geometryId = 999;
  assert.throws(() => parseVisualizerBrowserSubmission(missing), /geometry resource 999 is missing/);
  const duplicate = fixture(); duplicate.geometries.push({ ...duplicate.geometries[0] });
  assert.throws(() => parseVisualizerBrowserSubmission(duplicate), /duplicate resource ID/);
  const unsafe = fixture(); unsafe.geometries[0].id = Number.MAX_SAFE_INTEGER + 1;
  assert.throws(() => parseVisualizerBrowserSubmission(unsafe), /safe integer/);
});

test("rejects out-of-range indices, base vertices, and instance spans", () => {
  const badIndex = fixture(); badIndex.geometries[0].indices[2] = 99;
  assert.throws(() => parseVisualizerBrowserSubmission(badIndex), /outside the vertex array/);
  const badBase = fixture(); badBase.commands[0].baseVertex = 1;
  assert.throws(() => parseVisualizerBrowserSubmission(badBase), /effective vertex index/);
  const badInstances = fixture(); badInstances.commands[0].instanceCount = 2;
  assert.throws(() => parseVisualizerBrowserSubmission(badInstances), /instance range/);
});

test("rejects finite JavaScript numbers that overflow the declared float32 layouts", () => {
  const badPosition = fixture(); badPosition.geometries[0].positions[0] = 3.5e38;
  assert.throws(() => parseVisualizerBrowserSubmission(badPosition), /finite float32/);
  const badMatrix = fixture(); badMatrix.view.viewMatrix[0] = 3.5e38;
  assert.throws(() => parseVisualizerBrowserSubmission(badMatrix), /finite float32/);
});

test("rejects non-finite transforms and unsupported representation/layout values", () => {
  const badTransform = fixture(); badTransform.commands[0].worldTransform[0] = Infinity;
  assert.throws(() => parseVisualizerBrowserSubmission(badTransform), /finite float/);
  const badRepresentation = fixture(); badRepresentation.commands[0].representation = "physics";
  assert.throws(() => parseVisualizerBrowserSubmission(badRepresentation), /representation/);
  const badLayout = fixture(); badLayout.instances[0].instanceLayout = "unknown";
  assert.throws(() => parseVisualizerBrowserSubmission(badLayout), /instance layout/);
});

test("rejects inconsistent source provenance and invalid retained-image metadata", () => {
  const badSource = fixture(); badSource.source.sourceId = null;
  assert.throws(() => parseVisualizerBrowserSubmission(badSource), /non-zero revision requires/);
  const badImage = fixture(); badImage.imageCompositions[0].pixelWidth = 0;
  assert.throws(() => parseVisualizerBrowserSubmission(badImage), /positive integer/);
});

test("accepts v2 per-instance identity sidecars without changing the GPU instance layout", () => {
  const value = fixture();
  value.schema = "visualize.browser-submission.v2";
  value.commands[0].identityMode = "per-instance";
  value.commands[0].entityId = null;
  value.commands[0].partId = null;
  value.instances[0].identities = [{ entityId: 7, partId: 8, representation: "interactive" }];
  const parsed = parseVisualizerBrowserSubmission(value);
  assert.equal(parsed.schema, value.schema);
  assert.deepEqual(parsed.instances[0].identities[0], value.instances[0].identities[0]);
  assert.equal(parsed.instances[0].values[0].worldTransform.length, 16);
});

test("rejects v2 identity cardinality, duplicate semantic identities, and representation mismatches", () => {
  const shortSidecar = fixture();
  shortSidecar.schema = "visualize.browser-submission.v2";
  shortSidecar.commands[0].identityMode = "per-instance";
  shortSidecar.commands[0].entityId = null;
  shortSidecar.commands[0].partId = null;
  shortSidecar.instances[0].identities = [];
  assert.throws(() => parseVisualizerBrowserSubmission(shortSidecar), /cardinality/);

  const duplicate = fixture();
  duplicate.schema = "visualize.browser-submission.v2";
  duplicate.commands[0].identityMode = "per-instance";
  duplicate.commands[0].entityId = null;
  duplicate.commands[0].partId = null;
  duplicate.instances[0].identities = [
    { entityId: 7, partId: 8, representation: "interactive" },
    { entityId: 7, partId: 8, representation: "interactive" }
  ];
  duplicate.instances[0].values.push({ worldTransform: [...matrix], colorLinear: [1,1,1,1] });
  assert.throws(() => parseVisualizerBrowserSubmission(duplicate), /unique/);

  const mismatch = fixture();
  mismatch.schema = "visualize.browser-submission.v2";
  mismatch.commands[0].identityMode = "per-instance";
  mismatch.commands[0].entityId = null;
  mismatch.commands[0].partId = null;
  mismatch.instances[0].identities = [{ entityId: 7, partId: 8, representation: "distant" }];
  assert.throws(() => parseVisualizerBrowserSubmission(mismatch), /does not match instance identity/);
});
