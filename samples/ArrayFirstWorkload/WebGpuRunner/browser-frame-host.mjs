import { parseVisualizerBrowserSubmission } from "./browser-submission.mjs";

/**
 * Serializes successive immutable v1 submissions into an existing Visualize backend.
 *
 * The caller owns device/context creation, canvas sizing, camera/observer acquisition,
 * and the producer that obtains Renderer-selected frames. This controller owns only
 * validation, ordered backend delivery, cancellation of queued work, and disposal.
 */
export function createVisualizerBrowserFrameHost({
  backend,
  parseSubmission = parseVisualizerBrowserSubmission
}) {
  if (!backend || typeof backend.render !== "function" || typeof backend.dispose !== "function") {
    throw new TypeError("A Visualize backend with render() and dispose() is required.");
  }
  if (typeof parseSubmission !== "function") {
    throw new TypeError("A Visualize submission parser is required.");
  }

  let disposed = false;
  let generation = 0;
  let sequence = 0;
  let tail = Promise.resolve();

  function submit(input) {
    if (disposed) return Promise.reject(new Error("The Visualize browser frame host has been disposed."));

    // Validate and detach the producer's mutable object before it enters the queue.
    let snapshot;
    try {
      snapshot = parseSubmission(input);
    } catch (error) {
      return Promise.reject(error);
    }
    if (!Object.isFrozen(snapshot)) {
      return Promise.reject(new TypeError("The Visualize browser frame host requires an immutable validated snapshot."));
    }

    const acceptedGeneration = generation;
    const acceptedSequence = ++sequence;
    const operation = tail.then(async () => {
      if (disposed || acceptedGeneration !== generation) {
        return Object.freeze({ sequence: acceptedSequence, cancelled: true });
      }
      const result = await backend.render(snapshot);
      return Object.freeze({
        sequence: acceptedSequence,
        cancelled: false,
        sourceId: snapshot.source.sourceId,
        sourceRevision: snapshot.source.sourceRevision,
        observerId: snapshot.observer?.observerId ?? null,
        observerRevision: snapshot.observer?.observerRevision ?? null,
        result
      });
    });
    // Keep later frames flowing after an individual rejected submission/render.
    tail = operation.catch(() => undefined);
    return operation;
  }

  function cancelPending() {
    if (disposed) return;
    generation += 1;
  }

  async function dispose() {
    if (disposed) return;
    disposed = true;
    generation += 1;
    await tail;
    backend.dispose();
  }

  return Object.freeze({
    submit,
    cancelPending,
    dispose,
    get acceptedFrameCount() { return sequence; },
    get isDisposed() { return disposed; }
  });
}
