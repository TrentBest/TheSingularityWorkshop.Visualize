import test from "node:test";
import assert from "node:assert/strict";
import { parseVisualizerBrowserSubmission } from "./browser-submission.mjs";
import { createVisualizerWebGpuBackend } from "./browser-webgpu-backend.mjs";

const identity = [1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1];
function fixture({ revision = 1, instanceResourceId = null } = {}) {
  return parseVisualizerBrowserSubmission({
    schema: "visualize.browser-submission.v1",
    source: { sourceId: "browser-backend-fixture", sourceRevision: 4, sourceRevisionId: "fixture:4" },
    view: { observerPosition: [0,0,5], viewMatrix: [...identity], projectionMatrix: [...identity] },
    commands: [{
      geometryId: 11, materialId: 22, worldTransform: [...identity],
      indexCount: 3, firstIndex: 0, baseVertex: 0, representation: "interactive",
      instanceResourceId, instanceCount: 1, firstInstance: 0, entityId: 31, partId: 32
    }],
    geometries: [{
      id: 11, revision, vertexLayout: "position.xyz.float32",
      positions: [-0.5,-0.5,0, 0.5,-0.5,0, 0,0.5,0],
      indexFormat: "uint32", indices: [0,1,2]
    }],
    materials: [{ id: 22, revision: 1, baseColorLinear: [0.2,0.7,0.9,1], isDoubleSided: false }],
    instances: instanceResourceId === null ? [] : [{
      id: instanceResourceId, revision: 1,
      instanceLayout: "matrix4x4.row-major.float32+rgba.float32",
      values: [{ worldTransform: [...identity], colorLinear: [1,1,1,1] }]
    }],
    imageCompositions: []
  });
}

function fakeGpu() {
  const buffers = [];
  const writes = [];
  const submissions = [];
  const draws = [];
  const pipelines = [];
  const device = {
    queue: {
      writeBuffer(buffer, offset, data) {
        writes.push({ buffer, offset, bytes: data.byteLength });
      },
      submit(commands) { submissions.push(commands); }
    },
    createBuffer(descriptor) {
      const buffer = { descriptor, destroyed: false, destroy() { this.destroyed = true; } };
      buffers.push(buffer);
      return buffer;
    },
    createShaderModule(descriptor) { return { descriptor }; },
    createRenderPipeline(descriptor) {
      const pipeline = { descriptor, getBindGroupLayout: () => ({}) };
      pipelines.push(pipeline);
      return pipeline;
    },
    createBindGroup(descriptor) { return { descriptor }; },
    createCommandEncoder() {
      return {
        beginRenderPass(descriptor) {
          return {
            descriptor,
            setPipeline() {},
            setBindGroup() {},
            setVertexBuffer() {},
            setIndexBuffer() {},
            drawIndexed(...args) { draws.push(args); },
            end() {}
          };
        },
        finish() { return { finished: true }; }
      };
    }
  };
  const context = {
    getCurrentTexture() { return { createView: () => ({ view: true }) }; }
  };
  return { device, context, buffers, writes, submissions, draws, pipelines };
}

test("renders one indexed draw from the immutable Visualize envelope", () => {
  const gpu = fakeGpu();
  const backend = createVisualizerWebGpuBackend({ device: gpu.device, context: gpu.context, format: "bgra8unorm" });
  const result = backend.render(fixture());

  assert.deepEqual(gpu.draws, [[3, 1, 0, 0, 0]]);
  assert.equal(gpu.submissions.length, 1);
  assert.equal(result.drawCalls, 1);
  assert.equal(result.geometryId, 11);
  assert.equal(result.geometryRevision, 1);
  assert.equal(result.materialId, 22);
  assert.equal(result.entityId, 31);
  assert.equal(result.partId, 32);
  assert.equal(result.sourceId, "browser-backend-fixture");
  assert.equal(result.sourceRevision, 4);
  assert.equal(result.geometryUploaded, true);
  assert.ok(gpu.writes.some(write => write.bytes === 208));
});

test("reuses unchanged geometry and uploads a changed geometry revision", () => {
  const gpu = fakeGpu();
  const backend = createVisualizerWebGpuBackend({ device: gpu.device, context: gpu.context, format: "rgba8unorm" });

  assert.equal(backend.render(fixture()).geometryUploaded, true);
  assert.equal(backend.render(fixture()).geometryUploaded, false);
  assert.equal(gpu.buffers.length, 3, "uniform plus one vertex and one index buffer");

  const changed = fixture({ revision: 2 });
  assert.equal(backend.render(changed).geometryUploaded, true);
  assert.equal(gpu.buffers.length, 3, "same-sized revision replaces contents without reallocating");
  assert.equal(gpu.writes.filter(write => write.bytes === 36).length, 2);
  assert.equal(gpu.writes.filter(write => write.bytes === 12).length, 2);
});

test("rejects instanced commands until the instancing slice is implemented", () => {
  const gpu = fakeGpu();
  const backend = createVisualizerWebGpuBackend({ device: gpu.device, context: gpu.context, format: "rgba8unorm" });
  assert.throws(() => backend.render(fixture({ instanceResourceId: 33 })), /non-instanced draw only/);
  assert.equal(gpu.submissions.length, 0);
});

test("requires a parsed immutable snapshot and a valid command index", () => {
  const gpu = fakeGpu();
  const backend = createVisualizerWebGpuBackend({ device: gpu.device, context: gpu.context, format: "rgba8unorm" });
  const parsed = fixture();
  assert.throws(() => backend.render({ ...parsed }), /immutable v1 snapshot/);
  assert.throws(() => backend.render(parsed, 1), /commandIndex/);
  assert.equal(gpu.submissions.length, 0);
});

test("disposes owned GPU resources idempotently without destroying the host device", () => {
  const gpu = fakeGpu();
  const backend = createVisualizerWebGpuBackend({ device: gpu.device, context: gpu.context, format: "rgba8unorm" });
  backend.render(fixture());
  backend.dispose();
  backend.dispose();

  assert.equal(gpu.buffers.length, 3);
  assert.ok(gpu.buffers.every(buffer => buffer.destroyed));
  assert.throws(() => backend.render(fixture()), /disposed/);
  assert.equal(gpu.submissions.length, 1);
});
