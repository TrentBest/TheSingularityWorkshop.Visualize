const WALK_BOUNDS = Object.freeze({ minX: -5.0, maxX: 5.0, minZ: 4.8, maxZ: 13.2 });
const WORLD_UP = Object.freeze([0, 1, 0]);

function vector3(value, name) {
  if (!Array.isArray(value) || value.length !== 3 || !value.every(Number.isFinite)) {
    throw new TypeError(name + " must be a finite three-number array.");
  }
  return value.map(Number);
}

function clamp(value, min, max) { return Math.max(min, Math.min(max, value)); }

/**
 * Move the Starbase hangar observer in its horizontal plane.
 * This is bounded presentation-camera navigation, not Physics locomotion or collision.
 */
export function moveStarbaseHangarObserverPose(pose, movement, deltaSeconds, speed = 2.4) {
  if (!pose || typeof pose !== "object") throw new TypeError("An observer pose is required.");
  if (!movement || typeof movement !== "object") throw new TypeError("Movement axes are required.");
  if (!Number.isFinite(deltaSeconds) || deltaSeconds < 0) throw new RangeError("deltaSeconds must be finite and non-negative.");
  if (!Number.isFinite(speed) || speed <= 0) throw new RangeError("Observer speed must be positive and finite.");

  const position = vector3(pose.position, "pose.position");
  const target = vector3(pose.target, "pose.target");
  const forwardAxis = movement.forward ?? 0;
  const strafeAxis = movement.strafe ?? 0;
  if (!Number.isFinite(forwardAxis) || !Number.isFinite(strafeAxis)) {
    throw new TypeError("Movement axes must be finite numbers.");
  }

  const direction = target.map((value, index) => value - position[index]);
  const horizontalLength = Math.hypot(direction[0], direction[2]);
  if (horizontalLength < 1e-8) throw new RangeError("Observer must have a horizontal viewing direction.");
  const forward = [direction[0] / horizontalLength, 0, direction[2] / horizontalLength];
  const right = [-forward[2], 0, forward[0]];
  let dx = forward[0] * forwardAxis + right[0] * strafeAxis;
  let dz = forward[2] * forwardAxis + right[2] * strafeAxis;
  const magnitude = Math.hypot(dx, dz);
  if (magnitude > 1) { dx /= magnitude; dz /= magnitude; }

  // Cap a suspended-tab delta so returning to the page cannot teleport the observer.
  const elapsed = Math.min(deltaSeconds, 0.1);
  const nextPosition = [
    clamp(position[0] + dx * speed * elapsed, WALK_BOUNDS.minX, WALK_BOUNDS.maxX),
    position[1],
    clamp(position[2] + dz * speed * elapsed, WALK_BOUNDS.minZ, WALK_BOUNDS.maxZ)
  ];
  const translation = nextPosition.map((value, index) => value - position[index]);
  return {
    ...pose,
    position: nextPosition,
    target: target.map((value, index) => value + translation[index])
  };
}

/** Rotate the observer's look direction while keeping its position fixed. */
export function lookStarbaseHangarObserverPose(pose, yawDelta, pitchDelta) {
  if (!pose || typeof pose !== "object") throw new TypeError("An observer pose is required.");
  if (!Number.isFinite(yawDelta) || !Number.isFinite(pitchDelta)) {
    throw new TypeError("Look deltas must be finite numbers.");
  }
  const position = vector3(pose.position, "pose.position");
  const target = vector3(pose.target, "pose.target");
  const direction = target.map((value, index) => value - position[index]);
  const distance = Math.hypot(...direction);
  if (distance < 1e-8) throw new RangeError("Observer position and target must differ.");
  const unit = direction.map(value => value / distance);
  const yaw = Math.atan2(unit[0], -unit[2]) + yawDelta;
  const pitch = clamp(Math.asin(clamp(unit[1], -1, 1)) + pitchDelta, -1.15, 1.15);
  const horizontal = Math.cos(pitch);
  const nextDirection = [
    Math.sin(yaw) * horizontal,
    Math.sin(pitch),
    -Math.cos(yaw) * horizontal
  ];
  return {
    ...pose,
    up: vector3(pose.up ?? WORLD_UP, "pose.up"),
    target: position.map((value, index) => value + nextDirection[index] * distance)
  };
}
