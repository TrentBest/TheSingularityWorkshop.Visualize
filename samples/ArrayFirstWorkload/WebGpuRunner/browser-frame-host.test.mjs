import test from "node:test";
import assert from "node:assert/strict";
import { createVisualizerBrowserFrameHost } from "./browser-frame-host.mjs";
import { parseVisualizerBrowserSubmission } from "./browser-submission.mjs";

const identity = [1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1];
function submission(revision, observerRevision = revision) {
  return {
    schema: "visualize.browser-submission.v1",
    source: { sourceId: "live-host-fixture", sourceRevision: revision, sourceRevisionId: `fixture:${revision}` },
    observer: { observerId: "visitor-a", observerRevision },
    view: { observerPosition: [0,0,5], viewMatrix: [...identity], projectionMatrix: [...identity] },
    commands: [{
      geometryId: 1, materialId: 2, worldTransform: [...identity],
      indexCount: 3, firstIndex: 0, baseVertex: 0, representation: "interactive",
      instanceResourceId: null, instanceCount: 1, firstInstance: 0, entityId: 3, partId: 4
    }],
    geometries: [{
      id: 1, revision: 1, vertexLayout: "position.xyz.float32",
      positions: [0,0,0, 1,0,0, 0,1,0], indexFormat: "uint32", indices: [0,1,2]
    }],
    materials: [{ id: 2, revision: 1, baseColorLinear: [1,1,1,1], isDoubleSided: false }],
    instances: [],
    imageCompositions: []
  };
}

function fakeBackend({ failRevision = null, delay = () => Promise.resolve() } = {}) {
  const rendered = [];
  let disposed = 0;
  return {
    rendered,
    get disposedCount() { return disposed; },
    async render(frame) {
      await delay(frame.source.sourceRevision);
      if (frame.source.sourceRevision === failRevision) throw new Error("synthetic backend failure");
      rendered.push(frame.source.sourceRevision);
      return { drawCalls: frame.commands.length };
    },
    dispose() { disposed += 1; }
  };
}

test("validates and delivers successive immutable v1 frames in accepted order", async () => {
  const backend = fakeBackend();
  const host = createVisualizerBrowserFrameHost({ backend });
  const first = await host.submit(submission(1, 10));
  const second = await host.submit(submission(2, 11));

  assert.deepEqual(backend.rendered, [1, 2]);
  assert.equal(first.sequence, 1);
  assert.equal(first.sourceRevision, 1);
  assert.equal(first.observerId, "visitor-a");
  assert.equal(first.observerRevision, 10);
  assert.equal(second.sequence, 2);
  assert.equal(host.acceptedFrameCount, 2);
  assert.equal(backend.disposedCount, 0);
  await host.dispose();
  assert.equal(backend.disposedCount, 1);
});

test("serializes asynchronous backend work and does not poison the queue after failure", async () => {
  const order = [];
  const backend = fakeBackend({
    failRevision: 2,
    delay: async revision => {
      order.push(`start-${revision}`);
      await Promise.resolve();
      order.push(`end-${revision}`);
    }
  });
  const host = createVisualizerBrowserFrameHost({ backend });
  const first = host.submit(submission(1));
  const failed = host.submit(submission(2));
  const third = host.submit(submission(3));

  await first;
  await assert.rejects(failed, /synthetic backend failure/);
  await third;
  assert.deepEqual(order, ["start-1", "end-1", "start-2", "end-2", "start-3", "end-3"]);
  assert.deepEqual(backend.rendered, [1, 3]);
  await host.dispose();
});

test("rejects malformed frames before backend submission", async () => {
  const backend = fakeBackend();
  const host = createVisualizerBrowserFrameHost({ backend });
  const invalid = submission(1);
  invalid.commands[0].geometryId = 999;
  await assert.rejects(host.submit(invalid), /geometry resource 999 is missing/);
  assert.deepEqual(backend.rendered, []);
  assert.equal(host.acceptedFrameCount, 0);
  await host.dispose();
});

test("cancels queued frames without cancelling the frame already in backend execution", async () => {
  let releaseFirst;
  let signalFirstStarted;
  const firstGate = new Promise(resolve => { releaseFirst = resolve; });
  const firstStarted = new Promise(resolve => { signalFirstStarted = resolve; });
  const backend = fakeBackend({
    delay: revision => {
      if (revision === 1) {
        signalFirstStarted();
        return firstGate;
      }
      return Promise.resolve();
    }
  });
  const host = createVisualizerBrowserFrameHost({ backend });
  const first = host.submit(submission(1));
  await firstStarted;
  const second = host.submit(submission(2));
  const third = host.submit(submission(3));
  host.cancelPending();
  releaseFirst();

  const firstResult = await first;
  const secondResult = await second;
  const thirdResult = await third;
  assert.equal(firstResult.cancelled, false);
  assert.equal(secondResult.cancelled, true);
  assert.equal(thirdResult.cancelled, true);
  assert.deepEqual(backend.rendered, [1]);
  await host.dispose();
});

test("disposal is idempotent and rejects later submissions", async () => {
  const backend = fakeBackend();
  const host = createVisualizerBrowserFrameHost({ backend });
  await host.submit(submission(1));
  await host.dispose();
  await host.dispose();

  assert.equal(host.isDisposed, true);
  assert.equal(backend.disposedCount, 1);
  await assert.rejects(host.submit(submission(2)), /disposed/);
});
