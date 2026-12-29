import test from "node:test";
import assert from "node:assert/strict";
import { parseVisualizerBrowserSubmission } from "./browser-submission.mjs";
import { createVisualizerWebGpuBackend } from "./browser-webgpu-backend.mjs";

const identity = [1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1];
function translated(x, y = 0, z = 0) {
  const matrix = [...identity];
  matrix[12] = x;
  matrix[13] = y;
  matrix[14] = z;
  return matrix;
}

function fixture({ revision = 1, instanceResourceId = null } = {}) {
  return parseVisualizerBrowserSubmission({
    schema: "visualize.browser-submission.v1",
    source: { sourceId: "browser-backend-fixture", sourceRevision: 4, sourceRevisionId: "fixture:4" },
    view: { observerPosition: [0,0,5], viewMatrix: [...identity], projectionMatrix: [...identity] },
    commands: [
      {
        geometryId: 11, materialId: 22, worldTransform: [...identity],
        indexCount: 3, firstIndex: 0, baseVertex: 0, representation: "interactive",
        instanceResourceId: null, instanceCount: 1, firstInstance: 0, entityId: 31, partId: 32
      },
      {
        geometryId: 11, materialId: 23, worldTransform: translated(0.3, 0, 0.2),
        indexCount: 3, firstIndex: 0, baseVertex: 0, representation: "interactive",
        instanceResourceId: null, instanceCount: 1, firstInstance: 0, entityId: 41, partId: 42
      },
      {
        geometryId: 12, materialId: 24, worldTransform: translated(-0.3, 0, 0.1),
        indexCount: 3, firstIndex: 0, baseVertex: 0, representation: "interactive",
        instanceResourceId, instanceCount: instanceResourceId === null ? 1 : 2, firstInstance: 0, entityId: 51, partId: 52
      }
    ],
    geometries: [
      {
        id: 11, revision, vertexLayout: "position.xyz.float32",
        positions: [-0.5,-0.5,0, 0.5,-0.5,0, 0,0.5,0],
        indexFormat: "uint32", indices: [0,1,2]
      },
      {
        id: 12, revision: 1, vertexLayout: "position.xyz.float32",
        positions: [-0.4,-0.4,0, 0.4,-0.4,0, 0,0.4,0],
        indexFormat: "uint32", indices: [0,1,2]
      }
    ],
    materials: [
      { id: 22, revision: 1, baseColorLinear: [0.2,0.7,0.9,1], isDoubleSided: false },
      { id: 23, revision: 1, baseColorLinear: [0.8,0.3,0.2,1], isDoubleSided: true },
      { id: 24, revision: 1, baseColorLinear: [0.6,0.4,0.9,0.35], isDoubleSided: true }
    ],
    instances: instanceResourceId === null ? [] : [{
      id: instanceResourceId, revision: 1,
      instanceLayout: "matrix4x4.row-major.float32+rgba.float32",
      values: [
        { worldTransform: [...identity], colorLinear: [1,1,1,1] },
        { worldTransform: translated(0.5, 0, 0), colorLinear: [0.5,1,0.5,1] }
      ]
    }],
    imageCompositions: []
  });
}

function batchedFixture() {
  const value = JSON.parse(JSON.stringify(fixture({ instanceResourceId: 33 })));
  const source = value.commands[2];
  value.commands = [
    { ...source, instanceCount: 1, firstInstance: 0, entityId: 51, partId: 52, semanticRole: "warren.occupant" },
    { ...source, instanceCount: 1, firstInstance: 1, entityId: 61, partId: 62, semanticRole: "warren.chamber" }
  ];
  value.instances[0].identityMap = [
    { entityId: 51, partId: 52, representation: "interactive", semanticRole: "warren.occupant" },
    { entityId: 61, partId: 62, representation: "interactive", semanticRole: "warren.chamber" }
  ];
  return parseVisualizerBrowserSubmission(value);
}

function fakeGpu() {
  const buffers = [];
  const textures = [];
  const writes = [];
  const submissions = [];
  const draws = [];
  const pipelines = [];
  const passes = [];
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
    createTexture(descriptor) {
      const texture = {
        descriptor,
        destroyed: false,
        createView() { return { texture: this }; },
        destroy() { this.destroyed = true; }
      };
      textures.push(texture);
      return texture;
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
          const pass = {
            descriptor,
            setPipeline() {},
            setBindGroup() {},
            setVertexBuffer() {},
            setIndexBuffer() {},
            drawIndexed(...args) { draws.push(args); },
            end() {}
          };
          passes.push(pass);
          return pass;
        },
        finish() { return { finished: true }; }
      };
    }
  };
  const surface = { width: 1280, height: 720 };
  const context = {
    getCurrentTexture() {
      return { width: surface.width, height: surface.height, createView: () => ({ view: true }) };
    }
  };
  return { device, context, surface, buffers, textures, writes, submissions, draws, pipelines, passes };
}

test("renders all ordered commands in one depth-tested render pass", () => {
  const gpu = fakeGpu();
  const backend = createVisualizerWebGpuBackend({ device: gpu.device, context: gpu.context, format: "bgra8unorm" });
  const result = backend.render(fixture());

  assert.deepEqual(gpu.draws, [
    [3, 1, 0, 0, 0],
    [3, 1, 0, 0, 0],
    [3, 1, 0, 0, 0]
  ]);
  assert.equal(gpu.submissions.length, 1);
  assert.equal(gpu.passes.length, 1);
  assert.ok(gpu.passes[0].descriptor.depthStencilAttachment);
  assert.equal(gpu.passes[0].descriptor.depthStencilAttachment.depthClearValue, 1);
  assert.equal(result.drawCalls, 3);
  assert.equal(result.indexCount, 9);
  assert.equal(result.geometryUploadCount, 2);
  assert.deepEqual(result.draws.map(draw => draw.entityId), [31, 41, 51]);
  assert.deepEqual(result.draws.map(draw => draw.partId), [32, 42, 52]);
  assert.equal(result.draws[0].geometryUploaded, true);
  assert.equal(result.draws[1].geometryUploaded, false);
  assert.equal(result.sourceId, "browser-backend-fixture");
  assert.equal(result.sourceRevision, 4);
  assert.equal(gpu.textures.length, 1);
  assert.equal(gpu.textures[0].descriptor.format, "depth24plus");
  assert.ok(gpu.pipelines.some(pipeline => pipeline.descriptor.depthStencil.depthWriteEnabled));
  const transparentPipeline = gpu.pipelines.find(pipeline => !pipeline.descriptor.depthStencil.depthWriteEnabled);
  assert.ok(transparentPipeline);
  assert.ok(transparentPipeline.descriptor.fragment.targets[0].blend);
});

test("reuses unchanged geometry and uploads a changed geometry revision", () => {
  const gpu = fakeGpu();
  const backend = createVisualizerWebGpuBackend({ device: gpu.device, context: gpu.context, format: "rgba8unorm" });

  const first = backend.render(fixture());
  const second = backend.render(fixture());
  assert.equal(first.geometryUploadCount, 2);
  assert.equal(second.geometryUploadCount, 0);
  assert.equal(gpu.buffers.filter(buffer => buffer.descriptor.usage === (0x40 | 0x08)).length, 3,
    "one uniform buffer is retained for each ordered command");

  const changed = backend.render(fixture({ revision: 2 }));
  assert.equal(changed.geometryUploadCount, 1);
  assert.equal(gpu.writes.filter(write => write.bytes === 36).length, 3);
  assert.equal(gpu.writes.filter(write => write.bytes === 12).length, 3);
});

test("resizes the depth attachment when the host canvas texture changes dimensions", () => {
  const gpu = fakeGpu();
  const backend = createVisualizerWebGpuBackend({ device: gpu.device, context: gpu.context, format: "rgba8unorm" });

  backend.render(fixture());
  const firstDepth = gpu.textures[0];
  gpu.surface.width = 640;
  gpu.surface.height = 480;
  backend.render(fixture());

  assert.equal(gpu.textures.length, 2);
  assert.equal(firstDepth.destroyed, true);
  assert.deepEqual(gpu.textures[1].descriptor.size, { width: 640, height: 480, depthOrArrayLayers: 1 });
});

test("renders instanced commands and reuses their revisioned instance buffer", () => {
  const gpu = fakeGpu();
  const backend = createVisualizerWebGpuBackend({ device: gpu.device, context: gpu.context, format: "rgba8unorm" });
  const first = backend.render(fixture({ instanceResourceId: 33 }));
  assert.deepEqual(gpu.draws[2], [3, 2, 0, 0, 0]);
  assert.equal(first.totalInstances, 4);
  assert.equal(first.instanceUploadCount, 1);
  const second = backend.render(fixture({ instanceResourceId: 33 }));
  assert.equal(second.instanceUploadCount, 0);
  assert.equal(gpu.submissions.length, 2);
  backend.dispose();
  assert.ok(gpu.buffers.some(buffer => buffer.descriptor.label === "visualize-instances-33" && buffer.destroyed));
});

test("batches adjacent compatible instances while preserving per-instance semantic identity", () => {
  const gpu = fakeGpu();
  const backend = createVisualizerWebGpuBackend({ device: gpu.device, context: gpu.context, format: "rgba8unorm" });
  const result = backend.render(batchedFixture());

  assert.deepEqual(gpu.draws, [[3, 2, 0, 0, 0]]);
  assert.equal(result.drawCalls, 1);
  assert.equal(result.totalInstances, 2);
  assert.deepEqual(result.draws[0].sourceCommandIndices, [0, 1]);
  assert.deepEqual(result.draws[0].instanceIdentities, [
    { entityId: 51, partId: 52, representation: "interactive", semanticRole: "warren.occupant" },
    { entityId: 61, partId: 62, representation: "interactive", semanticRole: "warren.chamber" }
  ]);
  assert.equal(result.draws[0].entityId, 51);
  assert.equal(result.draws[0].partId, 52);
  assert.deepEqual(result.draws[0].sourceSemanticRoles, ["warren.occupant", "warren.chamber"]);
});

test("requires a parsed immutable snapshot", () => {
  const gpu = fakeGpu();
  const backend = createVisualizerWebGpuBackend({ device: gpu.device, context: gpu.context, format: "rgba8unorm" });
  const parsed = fixture();
  assert.throws(() => backend.render({ ...parsed }), /immutable v1 snapshot/);
  assert.equal(gpu.submissions.length, 0);
});

test("disposes owned GPU resources idempotently without destroying the host device", () => {
  const gpu = fakeGpu();
  const backend = createVisualizerWebGpuBackend({ device: gpu.device, context: gpu.context, format: "rgba8unorm" });
  backend.render(fixture());
  backend.dispose();
  backend.dispose();

  assert.ok(gpu.buffers.length >= 5);
  assert.ok(gpu.buffers.every(buffer => buffer.destroyed));
  assert.ok(gpu.textures.every(texture => texture.destroyed));
  assert.throws(() => backend.render(fixture()), /disposed/);
  assert.equal(gpu.submissions.length, 1);
});
