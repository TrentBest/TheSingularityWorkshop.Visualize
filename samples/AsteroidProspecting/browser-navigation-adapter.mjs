const MOVE_INTENT = "workshop.navigation.move";
const LOOK_INTENT = "workshop.navigation.look";
const PAYLOAD_SCHEMA = "fsm-userio.first-person-navigation.v1";
const KEY_AXES = new Map([
  ["KeyW", [1, 0]], ["ArrowUp", [1, 0]],
  ["KeyS", [-1, 0]], ["ArrowDown", [-1, 0]],
  ["KeyA", [0, -1]], ["ArrowLeft", [0, -1]],
  ["KeyD", [0, 1]], ["ArrowRight", [0, 1]]
]);

const finite = value => typeof value === "number" && Number.isFinite(value);
const clamp = (value, min, max) => Math.min(max, Math.max(min, value));

function freezeInteraction({ source, observationName, expressionName, intentName, delta, timestamp, sequence }) {
  const iso = new Date(timestamp).toISOString();
  return Object.freeze({
    intent: Object.freeze({ name: intentName }),
    context: Object.freeze({ correlationId: `web-navigation:${timestamp}:${sequence}` }),
    observation: Object.freeze({ name: observationName, timestamp: iso, source, confidence: 1 }),
    expression: Object.freeze({ name: expressionName, timestamp: iso, source }),
    payload: Object.freeze({
      mediaType: "application/json",
      schema: PAYLOAD_SCHEMA,
      data: Object.freeze({
        Forward: delta.forward,
        Strafe: delta.strafe,
        YawDegrees: delta.yawDegrees,
        PitchDegrees: delta.pitchDegrees
      })
    })
  });
}

/**
 * Browser source adapter for the FSM_UserIO first-person navigation contract.
 * It observes input and emits semantic proposals only. The consuming host owns
 * policy, movement, collision/Physics, player state, camera state and feedback.
 */
export function createAsteroidProspectingBrowserInputAdapter({ onInteraction, now = () => Date.now() } = {}) {
  if (typeof onInteraction !== "function") throw new TypeError("onInteraction callback is required.");
  if (typeof now !== "function") throw new TypeError("now must be a function.");

  const held = new Set();
  let target = null;
  let documentTarget = null;
  let windowTarget = null;
  let pointerId = null;
  let lastPointer = null;
  let sequence = 0;
  let disposed = false;

  function emit(source, observationName, expressionName, intentName, delta) {
    const timestamp = now();
    if (!finite(timestamp) || timestamp < 0) throw new TypeError("Input timestamp must be a finite non-negative number.");
    onInteraction(freezeInteraction({
      source, observationName, expressionName, intentName, delta,
      timestamp, sequence: ++sequence
    }));
  }

  function movementAxes() {
    let forward = 0, strafe = 0;
    for (const code of held) {
      const axis = KEY_AXES.get(code);
      if (axis) { forward += axis[0]; strafe += axis[1]; }
    }
    const length = Math.hypot(forward, strafe);
    if (length > 1) { forward /= length; strafe /= length; }
    return { forward, strafe, yawDegrees: 0, pitchDegrees: 0 };
  }

  function clearMovement(source, observationName) {
    if (held.size === 0) return;
    held.clear();
    emit(source, observationName, "move.axis", MOVE_INTENT, movementAxes());
  }

  function onKeyDown(event) {
    if (!KEY_AXES.has(event.code)) return;
    event.preventDefault?.();
    if (event.repeat || held.has(event.code)) return;
    held.add(event.code);
    emit("keyboard", "keyboard.key-down", "move.axis", MOVE_INTENT, movementAxes());
  }

  function onKeyUp(event) {
    if (!KEY_AXES.has(event.code) || !held.has(event.code)) return;
    event.preventDefault?.();
    held.delete(event.code);
    emit("keyboard", "keyboard.key-up", "move.axis", MOVE_INTENT, movementAxes());
  }

  function releasePointer() {
    if (pointerId === null) return;
    const released = pointerId;
    pointerId = null;
    lastPointer = null;
    try {
      if (target?.hasPointerCapture?.(released)) target.releasePointerCapture(released);
    } catch { /* The browser may already have released capture during teardown. */ }
  }

  function onPointerDown(event) {
    if (event.button !== 0 || pointerId !== null) return;
    target.focus?.({ preventScroll: true });
    pointerId = event.pointerId;
    lastPointer = { x: event.clientX, y: event.clientY };
    try { target.setPointerCapture?.(pointerId); } catch { releasePointer(); }
  }

  function onPointerMove(event) {
    if (event.pointerId !== pointerId || !lastPointer) return;
    const dx = event.clientX - lastPointer.x;
    const dy = event.clientY - lastPointer.y;
    lastPointer = { x: event.clientX, y: event.clientY };
    if (!finite(dx) || !finite(dy)) return;
    const yawDegrees = clamp(dx * 0.15, -360, 360);
    const pitchDegrees = clamp(-dy * 0.15, -180, 180);
    if (yawDegrees === 0 && pitchDegrees === 0) return;
    emit("pointer", "pointer.relative-motion", "look.delta", LOOK_INTENT,
      { forward: 0, strafe: 0, yawDegrees, pitchDegrees });
  }

  function onPointerEnd(event) {
    if (event.pointerId === pointerId) releasePointer();
  }

  function onBlur() {
    clearMovement("keyboard", "keyboard.focus-lost");
    releasePointer();
  }

  function onVisibilityChange() {
    if (documentTarget?.hidden) onBlur();
  }

  function attach(nextTarget, { document: nextDocument = null, window: nextWindow = null } = {}) {
    if (disposed) throw new Error("The browser input adapter has been disposed.");
    if (target) throw new Error("The browser input adapter is already attached.");
    if (!nextTarget || typeof nextTarget.addEventListener !== "function" ||
        typeof nextTarget.removeEventListener !== "function") {
      throw new TypeError("A browser event target is required.");
    }
    target = nextTarget;
    documentTarget = nextDocument;
    windowTarget = nextWindow;
    target.addEventListener("keydown", onKeyDown);
    target.addEventListener("keyup", onKeyUp);
    target.addEventListener("blur", onBlur);
    target.addEventListener("pointerdown", onPointerDown);
    target.addEventListener("pointermove", onPointerMove);
    target.addEventListener("pointerup", onPointerEnd);
    target.addEventListener("pointercancel", onPointerEnd);
    windowTarget?.addEventListener?.("keyup", onKeyUp);
    windowTarget?.addEventListener?.("blur", onBlur);
    documentTarget?.addEventListener?.("visibilitychange", onVisibilityChange);
    return api;
  }

  function dispose() {
    if (disposed) return;
    if (target) {
      target.removeEventListener("keydown", onKeyDown);
      target.removeEventListener("keyup", onKeyUp);
      target.removeEventListener("blur", onBlur);
      target.removeEventListener("pointerdown", onPointerDown);
      target.removeEventListener("pointermove", onPointerMove);
      target.removeEventListener("pointerup", onPointerEnd);
      target.removeEventListener("pointercancel", onPointerEnd);
    }
    windowTarget?.removeEventListener?.("keyup", onKeyUp);
    windowTarget?.removeEventListener?.("blur", onBlur);
    documentTarget?.removeEventListener?.("visibilitychange", onVisibilityChange);
    clearMovement("keyboard", "keyboard.adapter-disposed");
    releasePointer();
    target = null;
    documentTarget = null;
    windowTarget = null;
    disposed = true;
  }

  function submitTouchMove(forward, strafe) {
    if (disposed) throw new Error("The browser input adapter has been disposed.");
    if (!finite(forward) || !finite(strafe) || Math.abs(forward) > 1 || Math.abs(strafe) > 1) {
      throw new RangeError("Touch movement axes must be finite and within [-1, 1].");
    }
    const length = Math.hypot(forward, strafe);
    if (length > 1) { forward /= length; strafe /= length; }
    emit("touch", "touch.control-change", "move.axis", MOVE_INTENT,
      { forward, strafe, yawDegrees: 0, pitchDegrees: 0 });
  }

  const api = Object.freeze({
    attach,
    dispose,
    submitTouchMove,
    get activeKeyboardKeys() { return Object.freeze([...held]); },
    get isDisposed() { return disposed; }
  });
  return api;
}
