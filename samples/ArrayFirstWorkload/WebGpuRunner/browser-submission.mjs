const SCHEMA = "visualize.browser-submission.v1";
const REPRESENTATIONS = new Set(["interactive", "near", "distant", "aggregate", "semantic"]);
const finite = value => typeof value === "number" && Number.isFinite(value);
const finiteFloat32 = value => finite(value) && Number.isFinite(Math.fround(value));
const integer = value => Number.isSafeInteger(value) && value >= 0;
const vector = (value, length) => Array.isArray(value) && value.length === length && value.every(finiteFloat32);
const fail = (path, message) => { throw new TypeError(`Invalid Visualize browser submission at ${path}: ${message}`); };

function immutableSnapshot(value, seen = new WeakMap()) {
  if (value === null || typeof value !== "object") return value;
  if (seen.has(value)) return seen.get(value);

  if (Array.isArray(value)) {
    const copy = [];
    seen.set(value, copy);
    for (const item of value) copy.push(immutableSnapshot(item, seen));
    return Object.freeze(copy);
  }

  const prototype = Object.getPrototypeOf(value);
  if (prototype !== Object.prototype && prototype !== null)
    throw new TypeError("Visualize browser submission values must be plain JSON objects.");

  const copy = {};
  seen.set(value, copy);
  for (const [key, item] of Object.entries(value)) {
    Object.defineProperty(copy, key, {
      value: immutableSnapshot(item, seen),
      enumerable: true,
      writable: true,
      configurable: true
    });
  }
  return Object.freeze(copy);
}

function record(value, path) {
  if (!value || typeof value !== "object" || Array.isArray(value)) fail(path, "expected an object.");
  return value;
}
function array(value, path) {
  if (!Array.isArray(value)) fail(path, "expected an array.");
  return value;
}
function id(value, path) {
  if (!integer(value)) fail(path, "expected a non-negative safe integer identifier.");
  return value;
}
function revision(value, path) {
  if (!integer(value)) fail(path, "expected a non-negative safe integer revision.");
  return value;
}
function semanticIdentity(value, path) {
  if (integer(value)) return value;
  if (typeof value === "string" && /^(0|[1-9][0-9]*)$/.test(value)) {
    try {
      if (BigInt(value) <= 18446744073709551615n) return value;
    } catch { /* rejected below */ }
  }
  fail(path, "expected a non-negative safe integer or canonical uint64 decimal string identity.");
}
function floats(value, length, path) {
  if (!vector(value, length)) fail(path, `expected ${length} finite float32 values.`);
  return value;
}
function uniqueResources(items, path, validate) {
  const map = new Map();
  array(items, path).forEach((item, index) => {
    const current = record(item, `${path}[${index}]`);
    const key = id(current.id, `${path}[${index}].id`);
    if (map.has(key)) fail(`${path}[${index}].id`, `duplicate resource ID ${key}.`);
    validate(current, `${path}[${index}]`);
    map.set(key, current);
  });
  return map;
}

/**
 * Parse and validate the backend-neutral Visualize v1 submission envelope.
 * This is a CPU-side contract gate only; it does not create WebGPU resources.
 */
export function parseVisualizerBrowserSubmission(input) {
  let value = input;
  if (typeof input === "string") {
    try { value = JSON.parse(input); }
    catch (error) { throw new SyntaxError(`Invalid Visualize browser submission JSON: ${error.message}`); }
  }
  const root = record(value, "$");
  if (root.schema !== SCHEMA) fail("$.schema", `expected "${SCHEMA}".`);

  const source = record(root.source, "$.source");
  if (source.sourceId !== null && (typeof source.sourceId !== "string" || !source.sourceId.trim()))
    fail("$.source.sourceId", "expected null or a non-empty string.");
  revision(source.sourceRevision, "$.source.sourceRevision");
  if (source.sourceId === null && source.sourceRevision !== 0)
    fail("$.source.sourceRevision", "a non-zero revision requires a source ID.");
  if (source.sourceRevisionId !== null && (typeof source.sourceRevisionId !== "string" || !source.sourceRevisionId.trim()))
    fail("$.source.sourceRevisionId", "expected null or a non-empty string.");
  if (source.sourceId === null && source.sourceRevisionId !== null)
    fail("$.source.sourceRevisionId", "a revision token requires a source ID.");
  const hasCoordinateFrame = source.coordinateFrame != null;
  const hasSpatialUnit = source.spatialUnit != null;
  if (hasCoordinateFrame !== hasSpatialUnit)
    fail("$.source", "coordinateFrame and spatialUnit must be supplied together.");
  if (hasCoordinateFrame) {
    if (typeof source.coordinateFrame !== "string" || !source.coordinateFrame.trim())
      fail("$.source.coordinateFrame", "expected a non-empty coordinate-frame identity.");
    if (typeof source.spatialUnit !== "string" || !source.spatialUnit.trim())
      fail("$.source.spatialUnit", "expected a non-empty spatial unit.");
    if (source.sourceId === null)
      fail("$.source", "spatial provenance requires source provenance.");
  }

  const observer = root.observer == null ? null : record(root.observer, "$.observer");
  if (observer !== null) {
    if (typeof observer.observerId !== "string" || !observer.observerId.trim())
      fail("$.observer.observerId", "expected a non-empty observer identity.");
    revision(observer.observerRevision, "$.observer.observerRevision");
    if (source.sourceId === null)
      fail("$.observer", "observer provenance requires source provenance.");
  }

  const view = record(root.view, "$.view");
  floats(view.observerPosition, 3, "$.view.observerPosition");
  floats(view.viewMatrix, 16, "$.view.viewMatrix");
  floats(view.projectionMatrix, 16, "$.view.projectionMatrix");

  const geometries = uniqueResources(root.geometries, "$.geometries", (geometry, path) => {
    revision(geometry.revision, `${path}.revision`);
    if (geometry.vertexLayout !== "position.xyz.float32") fail(`${path}.vertexLayout`, "unsupported vertex layout.");
    if (!Array.isArray(geometry.positions) || geometry.positions.length === 0 || geometry.positions.length % 3 !== 0 || !geometry.positions.every(finiteFloat32))
      fail(`${path}.positions`, "expected a non-empty XYZ array of finite float32 values.");
    if (geometry.indexFormat !== "uint32") fail(`${path}.indexFormat`, "unsupported index format.");
    if (!Array.isArray(geometry.indices) || geometry.indices.length === 0 || !geometry.indices.every(index => integer(index) && index <= 0xffffffff))
      fail(`${path}.indices`, "expected a non-empty uint32 index array.");
    const vertexCount = geometry.positions.length / 3;
    geometry.indices.forEach((index, i) => {
      if (index >= vertexCount) fail(`${path}.indices[${i}]`, "index is outside the vertex array.");
    });
  });

  const materials = uniqueResources(root.materials, "$.materials", (material, path) => {
    revision(material.revision, `${path}.revision`);
    floats(material.baseColorLinear, 4, `${path}.baseColorLinear`);
    if (typeof material.isDoubleSided !== "boolean") fail(`${path}.isDoubleSided`, "expected a boolean.");
  });

  const instances = uniqueResources(root.instances, "$.instances", (resource, path) => {
    revision(resource.revision, `${path}.revision`);
    if (resource.instanceLayout !== "matrix4x4.row-major.float32+rgba.float32")
      fail(`${path}.instanceLayout`, "unsupported instance layout.");
    array(resource.values, `${path}.values`).forEach((instance, index) => {
      const item = record(instance, `${path}.values[${index}]`);
      floats(item.worldTransform, 16, `${path}.values[${index}].worldTransform`);
      floats(item.colorLinear, 4, `${path}.values[${index}].colorLinear`);
    });
    if (resource.identityMap !== undefined) {
      array(resource.identityMap, `${path}.identityMap`).forEach((identity, index) => {
        const item = record(identity, `${path}.identityMap[${index}]`);
        semanticIdentity(item.entityId, `${path}.identityMap[${index}].entityId`);
        semanticIdentity(item.partId, `${path}.identityMap[${index}].partId`);
        if (!REPRESENTATIONS.has(item.representation))
          fail(`${path}.identityMap[${index}].representation`, "unsupported representation.");
        if (item.semanticRole !== undefined && (typeof item.semanticRole !== "string" || !item.semanticRole.trim()))
          fail(`${path}.identityMap[${index}].semanticRole`, "expected a non-empty semantic role when supplied.");
      });
      if (resource.identityMap.length !== resource.values.length)
        fail(`${path}.identityMap`, "identity map length must match the instance values length.");
    }
  });

  array(root.commands, "$.commands").forEach((command, index) => {
    const path = `$.commands[${index}]`;
    record(command, path);
    const geometryId = id(command.geometryId, `${path}.geometryId`);
    const materialId = id(command.materialId, `${path}.materialId`);
    const geometry = geometries.get(geometryId);
    if (!geometry) fail(`${path}.geometryId`, `geometry resource ${geometryId} is missing.`);
    if (!materials.has(materialId)) fail(`${path}.materialId`, `material resource ${materialId} is missing.`);
    floats(command.worldTransform, 16, `${path}.worldTransform`);
    if (!REPRESENTATIONS.has(command.representation)) fail(`${path}.representation`, "unsupported representation.");
    for (const field of ["indexCount", "firstIndex", "instanceCount", "firstInstance"])
      if (!integer(command[field])) fail(`${path}.${field}`, "expected a non-negative safe integer.");
    if (!Number.isSafeInteger(command.baseVertex)) fail(`${path}.baseVertex`, "expected a safe integer.");
    if (command.indexCount === 0 || command.firstIndex + command.indexCount > geometry.indices.length)
      fail(path, "draw index range is empty or exceeds the geometry index array.");
    for (let i = command.firstIndex; i < command.firstIndex + command.indexCount; i++) {
      const effective = geometry.indices[i] + command.baseVertex;
      if (!Number.isSafeInteger(effective) || effective < 0 || effective >= geometry.positions.length / 3)
        fail(`${path}.baseVertex`, `effective vertex index at index ${i} is outside the geometry.`);
    }
    if (command.instanceResourceId === null) {
      if (command.instanceCount > 1 || command.firstInstance !== 0)
        fail(path, "non-instanced commands must use at most one instance and firstInstance zero.");
    } else {
      const instanceId = id(command.instanceResourceId, `${path}.instanceResourceId`);
      const resource = instances.get(instanceId);
      if (!resource) fail(`${path}.instanceResourceId`, `instance resource ${instanceId} is missing.`);
      if (command.instanceCount === 0 || command.firstInstance + command.instanceCount > resource.values.length)
        fail(path, "draw instance range is empty or exceeds the instance resource.");
    }
    semanticIdentity(command.entityId, `${path}.entityId`);
    semanticIdentity(command.partId, `${path}.partId`);
    if (command.semanticRole !== undefined && (typeof command.semanticRole !== "string" || !command.semanticRole.trim()))
      fail(`${path}.semanticRole`, "expected a non-empty semantic role when supplied.");
  });

  array(root.imageCompositions, "$.imageCompositions").forEach((image, index) => {
    const path = `$.imageCompositions[${index}]`;
    record(image, path);
    for (const field of ["imageId", "sourceBucket", "contentRevision", "sourceRevision", "observerRevision"])
      revision(image[field], `${path}.${field}`);
    for (const field of ["pixelWidth", "pixelHeight"])
      if (!Number.isSafeInteger(image[field]) || image[field] <= 0) fail(`${path}.${field}`, "expected a positive integer.");
    if (!Number.isSafeInteger(image.layer)) fail(`${path}.layer`, "expected a safe integer.");
  });

  return immutableSnapshot({
    schema: SCHEMA,
    source,
    observer,
    view,
    commands: root.commands.map(command => ({ ...command,
      entityId: semanticIdentity(command.entityId, "$.commands[].entityId"),
      partId: semanticIdentity(command.partId, "$.commands[].partId")
    })),
    geometries: root.geometries,
    materials: root.materials,
    instances: root.instances,
    imageCompositions: root.imageCompositions
  });
}
