const POSITION_LENGTH = 3;
const MATRIX_LENGTH = 16;

function vector(value, length, label) {
  if (!Array.isArray(value) || value.length !== length ||
      value.some(component => typeof component !== "number" || !Number.isFinite(component))) {
    throw new TypeError(`Observer ${label} must contain exactly ${length} finite numbers.`);
  }
  return Object.freeze([...value]);
}

/**
 * Stores validated, immutable host observer samples using the existing v1
 * observer/view fields. This validates host input; it does not acquire a camera
 * or decide which Renderer frame is correct for that observer.
 */
export function createVisualizerBrowserObserver() {
  let current = null;

  function set(sample) {
    if (!sample || typeof sample !== "object") {
      throw new TypeError("A host observer sample is required.");
    }
    if (typeof sample.observerId !== "string" || !sample.observerId.trim()) {
      throw new TypeError("Observer observerId must be a non-empty string.");
    }
    if (!Number.isSafeInteger(sample.observerRevision) || sample.observerRevision < 0) {
      throw new TypeError("Observer observerRevision must be a non-negative safe integer.");
    }

    const next = Object.freeze({
      observerId: sample.observerId,
      observerRevision: sample.observerRevision,
      observerPosition: vector(sample.observerPosition, POSITION_LENGTH, "observerPosition"),
      viewMatrix: vector(sample.viewMatrix, MATRIX_LENGTH, "viewMatrix"),
      projectionMatrix: vector(sample.projectionMatrix, MATRIX_LENGTH, "projectionMatrix")
    });

    if (current?.observerId === next.observerId) {
      if (next.observerRevision < current.observerRevision) {
        throw new RangeError("Observer revisions cannot move backwards.");
      }
      if (next.observerRevision === current.observerRevision) {
        const same = next.observerPosition.every((value, index) => value === current.observerPosition[index]) &&
          next.viewMatrix.every((value, index) => value === current.viewMatrix[index]) &&
          next.projectionMatrix.every((value, index) => value === current.projectionMatrix[index]);
        if (!same) throw new RangeError("An observer sample cannot change without advancing its revision.");
        return current;
      }
    }

    current = next;
    return current;
  }

  function clear() {
    current = null;
  }

  return Object.freeze({
    set,
    clear,
    get current() { return current; }
  });
}
