const SCHEMA = "singularity.shipbuilder.space-trial-replay.v1";
const finite = value => typeof value === "number" && Number.isFinite(value);
const fail = (path, message) => { throw new TypeError(`Invalid ShipBuilder space-trial replay at ${path}: ${message}`); };

function object(value, path) {
  if (!value || typeof value !== "object" || Array.isArray(value)) fail(path, "expected an object.");
  return value;
}
function text(value, path) {
  if (typeof value !== "string" || !value.trim()) fail(path, "expected a non-empty string.");
  return value;
}
function integer(value, path, minimum = 0) {
  if (!Number.isSafeInteger(value) || value < minimum) fail(path, `expected a safe integer >= ${minimum}.`);
  return value;
}
function scalar(value, path, minimum = -Infinity) {
  if (!finite(value) || value < minimum) fail(path, "expected a finite number in range.");
  return value;
}
function vector(value, path) {
  object(value, path);
  return Object.freeze({
    x: scalar(value.x, path + ".x"),
    y: scalar(value.y, path + ".y"),
    z: scalar(value.z, path + ".z")
  });
}
function quaternion(value, path) {
  object(value, path);
  const q = {
    x: scalar(value.x, path + ".x"),
    y: scalar(value.y, path + ".y"),
    z: scalar(value.z, path + ".z"),
    w: scalar(value.w, path + ".w")
  };
  const length = Math.hypot(q.x, q.y, q.z, q.w);
  if (Math.abs(length - 1) > 1e-5) fail(path, "orientation quaternion must be normalized.");
  return Object.freeze(q);
}
function state(value, path, fixedStep) {
  object(value, path);
  const stepIndex = integer(value.stepIndex, path + ".stepIndex");
  const elapsedTimeSeconds = scalar(value.elapsedTimeSeconds, path + ".elapsedTimeSeconds", 0);
  if (Math.abs(elapsedTimeSeconds - stepIndex * fixedStep) > Math.max(1e-8, fixedStep * 1e-6))
    fail(path + ".elapsedTimeSeconds", "elapsed time must match stepIndex × fixedTimeStepSeconds.");
  return Object.freeze({
    stepIndex,
    elapsedTimeSeconds,
    bodyOriginPositionWorldMeters: vector(value.bodyOriginPositionWorldMeters, path + ".bodyOriginPositionWorldMeters"),
    orientationBodyToWorld: quaternion(value.orientationBodyToWorld, path + ".orientationBodyToWorld"),
    bodyOriginLinearVelocityWorldMetersPerSecond: vector(value.bodyOriginLinearVelocityWorldMetersPerSecond, path + ".bodyOriginLinearVelocityWorldMetersPerSecond"),
    angularVelocityWorldRadiansPerSecond: vector(value.angularVelocityWorldRadiansPerSecond, path + ".angularVelocityWorldRadiansPerSecond")
  });
}
function evidence(value, path) {
  object(value, path);
  return Object.freeze({
    thrustForceWorldNewtons: vector(value.thrustForceWorldNewtons, path + ".thrustForceWorldNewtons"),
    aerodynamicDragForceWorldNewtons: vector(value.aerodynamicDragForceWorldNewtons, path + ".aerodynamicDragForceWorldNewtons"),
    gravityForceWorldNewtons: vector(value.gravityForceWorldNewtons, path + ".gravityForceWorldNewtons"),
    netForceWorldNewtons: vector(value.netForceWorldNewtons, path + ".netForceWorldNewtons"),
    appliedTorqueBodyNewtonMeters: vector(value.appliedTorqueBodyNewtonMeters, path + ".appliedTorqueBodyNewtonMeters"),
    linearAccelerationWorldMetersPerSecondSquared: vector(value.linearAccelerationWorldMetersPerSecondSquared, path + ".linearAccelerationWorldMetersPerSecondSquared")
  });
}

/** Validate and detach a ShipBuilder replay. This module consumes achieved states; it never integrates motion. */
export function parseShipBuilderSpaceTrialReplay(input) {
  let root = input;
  if (typeof input === "string") {
    try { root = JSON.parse(input); }
    catch (error) { throw new SyntaxError("Invalid ShipBuilder replay JSON: " + error.message); }
  }
  object(root, "$");
  if (root.schema !== SCHEMA) fail("$.schema", `expected "${SCHEMA}".`);
  const pins = object(root.sourcePins, "$.sourcePins");
  const sourcePins = Object.freeze({
    trialProfileId: text(pins.trialProfileId, "$.sourcePins.trialProfileId"),
    trialProfileRevision: integer(pins.trialProfileRevision, "$.sourcePins.trialProfileRevision", 1),
    vesselDesignId: text(pins.vesselDesignId, "$.sourcePins.vesselDesignId"),
    vesselDesignRevision: integer(pins.vesselDesignRevision, "$.sourcePins.vesselDesignRevision", 1),
    propulsionModelRevision: integer(pins.propulsionModelRevision, "$.sourcePins.propulsionModelRevision", 1),
    physicsSourceRevision: text(pins.physicsSourceRevision, "$.sourcePins.physicsSourceRevision")
  });
  const fixedTimeStepSeconds = scalar(root.fixedTimeStepSeconds, "$.fixedTimeStepSeconds");
  if (fixedTimeStepSeconds <= 0 || fixedTimeStepSeconds > 1) fail("$.fixedTimeStepSeconds", "must be > 0 and <= 1 second.");
  const throttle = scalar(root.throttle, "$.throttle");
  if (throttle > 1) fail("$.throttle", "must be in [0, 1].");
  const runId = text(root.runId, "$.runId");
  const vessel = object(root.vessel, "$.vessel");
  const vesselRecord = Object.freeze({
    id: text(vessel.id, "$.vessel.id"),
    name: text(vessel.name, "$.vessel.name"),
    revision: integer(vessel.revision, "$.vessel.revision", 1),
    components: Object.freeze((Array.isArray(vessel.components) ? vessel.components : fail("$.vessel.components", "expected an array."))
      .map((component, index) => {
        const path = `$.vessel.components[${index}]`;
        object(component, path);
        if (component.geometryStatus !== "not-provided")
          fail(path + ".geometryStatus", "v1 component identities must remain explicitly geometry-not-provided.");
        return Object.freeze({
          slotId: text(component.slotId, path + ".slotId"),
          definitionId: text(component.definitionId, path + ".definitionId"),
          name: text(component.name, path + ".name"),
          geometryStatus: component.geometryStatus
        });
      }))
  });
  if (vesselRecord.id !== sourcePins.vesselDesignId || vesselRecord.revision !== sourcePins.vesselDesignRevision)
    fail("$.vessel", "vessel identity/revision does not match source pins.");
  const propulsion = object(root.propulsion, "$.propulsion");
  const propulsionRevision = integer(propulsion.revision, "$.propulsion.revision", 1);
  if (propulsionRevision !== sourcePins.propulsionModelRevision)
    fail("$.propulsion.revision", "propulsion revision does not match source pins.");
  if (!Array.isArray(propulsion.includedUnitIds) || propulsion.includedUnitIds.length === 0)
    fail("$.propulsion.includedUnitIds", "expected at least one selected propulsion unit.");
  const includedUnitIds = Object.freeze(propulsion.includedUnitIds.map((id, index) => text(id, `$.propulsion.includedUnitIds[${index}]`)));
  if (new Set(includedUnitIds).size !== includedUnitIds.length)
    fail("$.propulsion.includedUnitIds", "selected propulsion unit IDs must be unique.");
  const thrustAxisBody = vector(propulsion.thrustAxisBody, "$.propulsion.thrustAxisBody");
  if (Math.abs(Math.hypot(thrustAxisBody.x, thrustAxisBody.y, thrustAxisBody.z) - 1) > 1e-5)
    fail("$.propulsion.thrustAxisBody", "body thrust axis must be normalized.");
  const propulsionRecord = Object.freeze({
    revision: propulsionRevision,
    includedUnitIds,
    thrustAxisBody,
    thrustAxisFrameId: text(propulsion.thrustAxisFrameId, "$.propulsion.thrustAxisFrameId"),
    selectedMaximumThrustNewtons: scalar(propulsion.selectedMaximumThrustNewtons, "$.propulsion.selectedMaximumThrustNewtons", 0)
  });
  const environment = object(root.environment, "$.environment");
  const gravityMode = text(environment.gravityMode, "$.environment.gravityMode");
  if (!["zeroGravity", "uniformAcceleration", "pointMassSources"].includes(gravityMode))
    fail("$.environment.gravityMode", "unsupported gravity mode.");
  if (!Array.isArray(environment.pointMassSources))
    fail("$.environment.pointMassSources", "expected an array.");
  const pointMassSources = Object.freeze(environment.pointMassSources.map((source, index) => {
    const path = `$.environment.pointMassSources[${index}]`;
    object(source, path);
    return Object.freeze({
      bodyId: text(source.bodyId, path + ".bodyId"),
      massKilograms: scalar(source.massKilograms, path + ".massKilograms", Number.MIN_VALUE),
      positionWorldMeters: vector(source.positionWorldMeters, path + ".positionWorldMeters")
    });
  }));
  const environmentRecord = Object.freeze({
    worldFrameId: text(environment.worldFrameId, "$.environment.worldFrameId"),
    gravityMode,
    uniformAccelerationWorldMetersPerSecondSquared: vector(environment.uniformAccelerationWorldMetersPerSecondSquared, "$.environment.uniformAccelerationWorldMetersPerSecondSquared"),
    pointMassSources,
    gravitationalConstantCubicMetersPerKilogramSecondSquared: scalar(environment.gravitationalConstantCubicMetersPerKilogramSecondSquared, "$.environment.gravitationalConstantCubicMetersPerKilogramSecondSquared", 0),
    atmosphericDensityKilogramsPerCubicMeter: scalar(environment.atmosphericDensityKilogramsPerCubicMeter, "$.environment.atmosphericDensityKilogramsPerCubicMeter", 0),
    windVelocityWorldMetersPerSecond: vector(environment.windVelocityWorldMetersPerSecond, "$.environment.windVelocityWorldMetersPerSecond")
  });
  if (gravityMode === "pointMassSources" && pointMassSources.length === 0)
    fail("$.environment.pointMassSources", "point-mass gravity requires at least one source.");
  const initialState = state(root.initialState, "$.initialState", fixedTimeStepSeconds);
  if (initialState.stepIndex !== 0) fail("$.initialState.stepIndex", "initial state must be step zero.");
  if (!Array.isArray(root.steps) || root.steps.length === 0 || root.steps.length > 100000)
    fail("$.steps", "expected between 1 and 100000 recorded steps.");
  const steps = root.steps.map((step, index) => {
    const path = `$.steps[${index}]`;
    object(step, path);
    const nextState = state(step.state, path + ".state", fixedTimeStepSeconds);
    if (nextState.stepIndex !== index + 1) fail(path + ".state.stepIndex", "recorded step indices must be contiguous and start at one.");
    const forceEvidence = evidence(step, path);
    return Object.freeze({ state: nextState, ...forceEvidence });
  });
  const achievedState = state(root.achievedState, "$.achievedState", fixedTimeStepSeconds);
  if (achievedState.stepIndex !== steps.length || achievedState.stepIndex !== steps.at(-1).state.stepIndex)
    fail("$.achievedState.stepIndex", "achieved state must match the final recorded step.");
  return Object.freeze({
    schema: SCHEMA,
    sourcePins,
    runId,
    throttle,
    fixedTimeStepSeconds,
    vessel: vesselRecord,
    propulsion: propulsionRecord,
    environment: environmentRecord,
    initialState,
    achievedState,
    steps: Object.freeze(steps)
  });
}

/** A deterministic cursor over recorded Physics results; no clock, interpolation, or second solver. */
export function createSpaceTrialPlayback(replay) {
  if (!replay || replay.schema !== SCHEMA || !Array.isArray(replay.steps) || replay.steps.length === 0)
    throw new TypeError("A validated ShipBuilder space-trial replay is required.");
  let stepIndex = 0;
  let playing = false;
  const last = replay.steps.length;
  function current() {
    return Object.freeze({
      stepIndex,
      elapsedTimeSeconds: stepIndex * replay.fixedTimeStepSeconds,
      playing,
      state: stepIndex === 0 ? replay.initialState : replay.steps[stepIndex - 1].state,
      evidence: stepIndex === 0 ? null : replay.steps[stepIndex - 1]
    });
  }
  return Object.freeze({
    play() { playing = true; return current(); },
    pause() { playing = false; return current(); },
    seek(index) {
      if (!Number.isSafeInteger(index) || index < 0 || index > last) throw new RangeError("Playback step is outside the recorded replay.");
      stepIndex = index;
      return current();
    },
    advance() {
      if (!playing) return current();
      stepIndex = Math.min(last, stepIndex + 1);
      if (stepIndex === last) playing = false;
      return current();
    },
    get current() { return current(); },
    get stepCount() { return last; }
  });
}
