export const SOLDIER_FIELD_OBSERVER_SCHEMA_VERSION = 1;
export const SOLDIER_FIELD_SCENE_ID = "soldier-field.exoskeleton";
export const SOLDIER_FIELD_COORDINATE_SPACE_ID = "soldier-field.world";

const finite = value => typeof value === "number" && Number.isFinite(value);
const identifier = value => typeof value === "string" && /^[A-Za-z0-9][A-Za-z0-9._:-]{0,127}$/.test(value);
const vector = (value, length) => Array.isArray(value) && value.length === length && value.every(finite);

// Orientation is a normalized [x, y, z, w] active rotation from camera-local
// coordinates into soldier-field.world. The returned basis is right-handed.
export function createObserverCameraUniform(snapshot) {
  const [qx, qy, qz, qw] = snapshot.orientation;
  const right = [
    1 - 2 * (qy * qy + qz * qz),
    2 * (qx * qy + qz * qw),
    2 * (qx * qz - qy * qw)
  ];
  const up = [
    2 * (qx * qy - qz * qw),
    1 - 2 * (qx * qx + qz * qz),
    2 * (qy * qz + qx * qw)
  ];
  const forward = [
    2 * (qx * qz + qy * qw),
    2 * (qy * qz - qx * qw),
    1 - 2 * (qx * qx + qy * qy)
  ];
  return new Float32Array([
    ...snapshot.position, 0,
    ...right, 0,
    ...up, 0,
    ...forward, 0,
    Math.tan(snapshot.projection.verticalFieldOfViewRadians / 2),
    snapshot.viewport.width / snapshot.viewport.height,
    snapshot.projection.near,
    snapshot.projection.far
  ]);
}

export function validateObserverState(value) {
  if (!value || typeof value !== "object") return { valid: false, error: "Observer state must be an object." };
  if (value.schemaVersion !== SOLDIER_FIELD_OBSERVER_SCHEMA_VERSION) return { valid: false, error: "Unsupported observer schema version." };
  if (!identifier(value.sceneId) || !identifier(value.observerId)) return { valid: false, error: "Scene and observer IDs must be stable non-empty identifiers." };
  if (!identifier(value.coordinateSpaceId)) return { valid: false, error: "Position must identify its coordinate space." };
  if (!vector(value.position, 3)) return { valid: false, error: "Position must contain three finite numbers." };
  if (!vector(value.orientation, 4)) return { valid: false, error: "Orientation must contain four finite quaternion components." };
  const qLength = Math.hypot(...value.orientation);
  if (Math.abs(qLength - 1) > 1e-3) return { valid: false, error: "Orientation quaternion must be normalized." };
  const projection = value.projection;
  if (!projection || projection.kind !== "perspective" ||
      !finite(projection.verticalFieldOfViewRadians) ||
      projection.verticalFieldOfViewRadians <= 0.1 || projection.verticalFieldOfViewRadians >= 2.8 ||
      !finite(projection.near) || !finite(projection.far) ||
      projection.near <= 0 || projection.far <= projection.near) {
    return { valid: false, error: "Perspective projection requires a valid vertical FOV and 0 < near < far." };
  }
  const viewport = value.viewport;
  if (!viewport || !finite(viewport.width) || !finite(viewport.height) ||
      viewport.width <= 0 || viewport.height <= 0) {
    return { valid: false, error: "Viewport width and height must be positive finite logical dimensions." };
  }
  return { valid: true, error: null };
}

function freezeSnapshot(value) {
  return Object.freeze({
    schemaVersion: value.schemaVersion,
    sceneId: value.sceneId,
    observerId: value.observerId,
    coordinateSpaceId: value.coordinateSpaceId,
    position: Object.freeze([...value.position]),
    orientation: Object.freeze([...value.orientation]),
    projection: Object.freeze({ ...value.projection }),
    viewport: Object.freeze({ ...value.viewport })
  });
}

export function createSoldierFieldObserver(options = {}) {
  const sceneId = options.sceneId ?? SOLDIER_FIELD_SCENE_ID;
  const coordinateSpaceId = options.coordinateSpaceId ?? SOLDIER_FIELD_COORDINATE_SPACE_ID;
  const apply = typeof options.apply === "function" ? options.apply : () => {};
  const observers = new Map();
  let activeObserverId = null;
  let ready = false;
  let lastError = null;

  function getObserverState(observerId = activeObserverId) {
    return observerId ? observers.get(observerId) ?? null : null;
  }

  function getCapabilities() {
    return Object.freeze({
      schemaVersion: SOLDIER_FIELD_OBSERVER_SCHEMA_VERSION,
      sceneId,
      coordinateSpaceId,
      status: ready ? "ready" : "not-ready",
      capabilities: Object.freeze({
        observerPoseUpdate: ready ? "supported" : "unknown",
        perspectiveProjection: ready ? "supported" : "unknown",
        orthographicProjection: "unsupported",
        viewportResize: ready ? "supported" : "unknown",
        multipleObserverIdentities: "supported"
      }),
      activeObserverId,
      observerCount: observers.size,
      error: lastError
    });
  }

  function setReady(value) {
    ready = value === true;
    if (!ready) lastError = "Renderer is not ready.";
    else lastError = null;
    return getCapabilities();
  }

  function setObserverState(value) {
    const validation = validateObserverState(value);
    if (!validation.valid) {
      lastError = validation.error;
      return Object.freeze({ accepted: false, status: "invalid", error: lastError });
    }
    if (value.sceneId !== sceneId) {
      lastError = "Observer state targets a different scene identity.";
      return Object.freeze({ accepted: false, status: "invalid", error: lastError });
    }
    if (value.coordinateSpaceId !== coordinateSpaceId) {
      lastError = "Observer position uses an unsupported coordinate space; expected " + coordinateSpaceId + ".";
      return Object.freeze({ accepted: false, status: "unsupported", error: lastError });
    }
    if (!ready) {
      lastError = "Renderer is not ready; observer state was not applied.";
      return Object.freeze({ accepted: false, status: "not-ready", error: lastError });
    }
    const snapshot = freezeSnapshot(value);
    try {
      apply(snapshot);
      observers.set(snapshot.observerId, snapshot);
      activeObserverId = snapshot.observerId;
      lastError = null;
      return Object.freeze({ accepted: true, status: "applied", snapshot });
    } catch (error) {
      lastError = String(error?.message ?? error);
      return Object.freeze({ accepted: false, status: "error", error: lastError });
    }
  }

  function selectObserver(observerId) {
    const snapshot = observers.get(observerId);
    if (!snapshot) return Object.freeze({ accepted: false, status: "unknown-observer", error: "Observer identity has not been registered." });
    if (!ready) return Object.freeze({ accepted: false, status: "not-ready", error: "Renderer is not ready." });
    try {
      apply(snapshot);
      activeObserverId = observerId;
      lastError = null;
      return Object.freeze({ accepted: true, status: "applied", snapshot });
    } catch (error) {
      lastError = String(error?.message ?? error);
      return Object.freeze({ accepted: false, status: "error", error: lastError });
    }
  }

  return Object.freeze({
    schemaVersion: SOLDIER_FIELD_OBSERVER_SCHEMA_VERSION,
    sceneId,
    coordinateSpaceId,
    getCapabilities,
    getObserverState,
    setReady,
    setObserverState,
    selectObserver
  });
}
