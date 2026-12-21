import { createVisualizerWebGpuBackend } from "./browser-webgpu-backend.mjs";
import { createVisualizerBrowserFrameHost } from "./browser-frame-host.mjs";
import { createVisualizerBrowserObserver } from "./browser-observer.mjs";

/**
 * Owns the browser WebGPU device/context lifecycle around Visualize's existing
 * backend and ordered frame controller. It deliberately does not acquire an
 * observer, select Renderer frames, or own gameplay/input policy.
 */
export function createVisualizerBrowserRuntime({
  canvas,
  gpu = globalThis.navigator?.gpu,
  backendFactory = createVisualizerWebGpuBackend,
  parseSubmission,
  resizeObserverFactory = callback => new ResizeObserver(callback),
  getPixelRatio = () => globalThis.devicePixelRatio || 1,
  onStateChange = () => {}
}) {
  if (!canvas || typeof canvas.getContext !== "function") {
    throw new TypeError("A canvas with getContext() is required.");
  }
  if (!gpu || typeof gpu.requestAdapter !== "function" ||
      typeof gpu.getPreferredCanvasFormat !== "function") {
    throw new TypeError("A browser GPU provider is required.");
  }
  if (typeof backendFactory !== "function") {
    throw new TypeError("A Visualize backend factory is required.");
  }

  let state = "idle";
  let disposed = false;
  let initPromise = null;
  let recoveryPromise = null;
  let disposalPromise = null;
  let device = null;
  let context = null;
  let backend = null;
  let frameHost = null;
  let resizeObserver = null;
  let lastLoss = null;
  const observer = createVisualizerBrowserObserver();

  function publish(nextState, detail = null) {
    state = nextState;
    onStateChange(Object.freeze({ state, detail }));
  }

  function resize() {
    if (disposed) return Object.freeze({ width: canvas.width, height: canvas.height });
    const ratio = Math.max(0.1, Number(getPixelRatio()) || 1);
    const bounds = typeof canvas.getBoundingClientRect === "function"
      ? canvas.getBoundingClientRect()
      : { width: canvas.clientWidth || canvas.width, height: canvas.clientHeight || canvas.height };
    const width = Math.max(1, Math.round((bounds.width || canvas.width || 1) * ratio));
    const height = Math.max(1, Math.round((bounds.height || canvas.height || 1) * ratio));
    if (canvas.width !== width) canvas.width = width;
    if (canvas.height !== height) canvas.height = height;
    return Object.freeze({ width, height });
  }

  async function releaseCurrent(expectedDevice = null) {
    if (expectedDevice && device !== expectedDevice) return;
    const oldHost = frameHost;
    const oldBackend = backend;
    const oldContext = context;
    const oldDevice = device;
    frameHost = null;
    backend = null;
    context = null;
    device = null;
    try {
      if (oldHost) await oldHost.dispose();
      else oldBackend?.dispose?.();
    } finally {
      try { oldContext?.unconfigure?.(); } catch { /* Context may already be lost. */ }
      try { oldDevice?.destroy?.(); } catch { /* Device may already be lost. */ }
    }
  }

  async function initialize(recovering = false) {
    if (disposed) throw new Error("The Visualize browser runtime has been disposed.");
    if (recoveryPromise && !recovering) {
      await recoveryPromise;
      if (frameHost && state === "ready") return runtime;
    }
    if (frameHost && state === "ready") return runtime;
    if (initPromise) return initPromise;

    initPromise = (async () => {
      publish("initializing");
      const adapter = await gpu.requestAdapter();
      if (!adapter) throw new Error("The browser did not provide a compatible WebGPU adapter.");
      const nextDevice = await adapter.requestDevice();
      if (disposed) {
        nextDevice.destroy?.();
        throw new Error("The Visualize browser runtime was disposed during initialization.");
      }
      const nextContext = canvas.getContext("webgpu");
      if (!nextContext || typeof nextContext.configure !== "function") {
        nextDevice.destroy?.();
        throw new Error("Could not acquire the canvas WebGPU context.");
      }
      const format = gpu.getPreferredCanvasFormat();
      let nextBackend;
      let nextHost;
      try {
        resize();
        nextContext.configure({ device: nextDevice, format, alphaMode: "opaque" });
        nextBackend = backendFactory({ device: nextDevice, context: nextContext, format });
        nextHost = createVisualizerBrowserFrameHost({
          backend: nextBackend,
          ...(parseSubmission ? { parseSubmission } : {})
        });
      } catch (error) {
        try {
          if (nextHost) await nextHost.dispose();
          else nextBackend?.dispose?.();
        } catch { /* Preserve initialization error. */ }
        try { nextContext.unconfigure?.(); } catch { /* Preserve initialization error. */ }
        try { nextDevice.destroy?.(); } catch { /* Preserve initialization error. */ }
        throw error;
      }
      device = nextDevice;
      context = nextContext;
      backend = nextBackend;
      frameHost = nextHost;
      publish("ready");
      const ownedDevice = nextDevice;
      Promise.resolve(ownedDevice.lost).then(info => {
        if (disposed || device !== ownedDevice) return;
        lastLoss = info ?? Object.freeze({ message: "WebGPU device lost." });
        void recover(ownedDevice);
      }).catch(error => {
        if (!disposed && device === ownedDevice) {
          lastLoss = error;
          publish("lost", error);
        }
      });
      return runtime;
    })();

    try {
      return await initPromise;
    } catch (error) {
      if (!disposed) publish("unavailable", error);
      throw error;
    } finally {
      initPromise = null;
    }
  }

  async function recover(lostDevice) {
    if (disposed || device !== lostDevice) return;
    if (recoveryPromise) return recoveryPromise;
    const operation = (async () => {
      publish("recovering", lastLoss);
      await releaseCurrent(lostDevice);
      if (disposed) return;
      try {
        await initialize(true);
      } catch (error) {
        if (!disposed) publish("unavailable", error);
      }
    })();
    recoveryPromise = operation;
    try {
      await operation;
    } finally {
      if (recoveryPromise === operation) recoveryPromise = null;
    }
  }

  function setObserverSample(sample) { return observer.set(sample); }

  function clearObserverSample() { observer.clear(); }

  async function submit(envelope) {
    if (disposed) throw new Error("The Visualize browser runtime has been disposed.");
    if (!frameHost || state !== "ready") await initialize();
    if (disposed || !frameHost || state !== "ready") {
      throw new Error("The Visualize browser runtime is not ready to accept frames.");
    }
    return frameHost.submit(envelope);
  }

  function observeSize() {
    if (resizeObserver || typeof resizeObserverFactory !== "function") return;
    resizeObserver = resizeObserverFactory(() => resize());
    resizeObserver?.observe?.(canvas);
  }

  async function dispose() {
    if (disposalPromise) return disposalPromise;
    disposed = true;
    publish("disposing");
    resizeObserver?.disconnect?.();
    resizeObserver = null;
    disposalPromise = (async () => {
      if (initPromise) {
        try { await initPromise; } catch { /* Initialization failure is already reported. */ }
      }
      if (recoveryPromise) {
        try { await recoveryPromise; } catch { /* Recovery failure is already reported. */ }
      }
      await releaseCurrent();
      publish("disposed");
    })();
    return disposalPromise;
  }

  const runtime = Object.freeze({
    initialize: () => initialize(),
    setObserverSample,
    clearObserverSample,
    get observerSample() { return observer.current; },
    submit,
    resize,
    observeSize,
    dispose,
    get state() { return state; },
    get lastDeviceLoss() { return lastLoss; }
  });
  return runtime;
}
