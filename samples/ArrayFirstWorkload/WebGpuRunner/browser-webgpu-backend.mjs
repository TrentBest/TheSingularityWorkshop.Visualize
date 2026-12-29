const SCHEMA = "visualize.browser-submission.v1";
const BUFFER_USAGE = Object.freeze({ INDEX: 0x10, VERTEX: 0x20, UNIFORM: 0x40, COPY_DST: 0x08 });
const TEXTURE_USAGE = Object.freeze({ RENDER_ATTACHMENT: 0x10 });

const SHADER = `
struct DrawUniforms {
  world: mat4x4<f32>,
  view: mat4x4<f32>,
  projection: mat4x4<f32>,
  color: vec4<f32>,
};
@group(0) @binding(0) var<uniform> draw: DrawUniforms;

struct VertexOutput {
  @builtin(position) position: vec4<f32>,
  @location(0) color: vec4<f32>,
};

@vertex fn vs(@location(0) position: vec3<f32>) -> VertexOutput {
  var output: VertexOutput;
  output.position = draw.projection * draw.view * draw.world * vec4<f32>(position, 1.0);
  output.color = draw.color;
  return output;
}

@fragment fn fs(input: VertexOutput) -> @location(0) vec4<f32> {
  return input.color;
}
`;

const INSTANCED_SHADER = `
struct DrawUniforms {
  world: mat4x4<f32>,
  view: mat4x4<f32>,
  projection: mat4x4<f32>,
  color: vec4<f32>,
};
@group(0) @binding(0) var<uniform> draw: DrawUniforms;

struct VertexOutput {
  @builtin(position) position: vec4<f32>,
  @location(0) color: vec4<f32>,
};

@vertex fn vs(
  @location(0) position: vec3<f32>,
  @location(1) row0: vec4<f32>,
  @location(2) row1: vec4<f32>,
  @location(3) row2: vec4<f32>,
  @location(4) row3: vec4<f32>,
  @location(5) instanceColor: vec4<f32>
) -> VertexOutput {
  var output: VertexOutput;
  let instanceWorld = mat4x4<f32>(
    vec4<f32>(row0.x, row1.x, row2.x, row3.x),
    vec4<f32>(row0.y, row1.y, row2.y, row3.y),
    vec4<f32>(row0.z, row1.z, row2.z, row3.z),
    vec4<f32>(row0.w, row1.w, row2.w, row3.w)
  );
  output.position = draw.projection * draw.view * draw.world * instanceWorld * vec4<f32>(position, 1.0);
  output.color = draw.color * instanceColor;
  return output;
}

@fragment fn fs(input: VertexOutput) -> @location(0) vec4<f32> {
  return input.color;
}
`;

function require(condition, message) {
  if (!condition) throw new TypeError("Invalid Visualize WebGPU submission: " + message);
}

function resourceById(resources, id) {
  return resources.find(resource => resource.id === id);
}

export function createVisualizerWebGpuBackend({ device, context, format }) {
  if (!device || !device.queue) throw new TypeError("A host-supplied WebGPU device is required.");
  if (!context || typeof context.getCurrentTexture !== "function")
    throw new TypeError("A host-supplied configured GPUCanvasContext is required.");
  if (typeof format !== "string" || !format.trim())
    throw new TypeError("The host-supplied canvas texture format is required.");

  const geometryBuffers = new Map();
  const instanceBuffers = new Map();
  const pipelineVariants = new Map();
  const commandBindings = new Map();
  let depthTexture = null;
  let depthWidth = 0;
  let depthHeight = 0;
  let disposed = false;

  function ensureActive() {
    if (disposed) throw new Error("The Visualize WebGPU backend has been disposed.");
  }

  function uploadGeometry(geometry) {
    const existing = geometryBuffers.get(geometry.id);
    const vertexBytes = geometry.positions.length * 4;
    const indexBytes = geometry.indices.length * 4;
    if (existing && existing.revision === geometry.revision &&
        existing.vertexBytes === vertexBytes && existing.indexBytes === indexBytes)
      return { buffers: existing, uploaded: false };

    const positions = new Float32Array(geometry.positions);
    const indices = new Uint32Array(geometry.indices);
    let vertexBuffer = existing?.vertexBuffer;
    let indexBuffer = existing?.indexBuffer;
    if (!vertexBuffer || existing.vertexBytes !== vertexBytes) {
      vertexBuffer?.destroy();
      vertexBuffer = device.createBuffer({ size: Math.max(4, vertexBytes), usage: BUFFER_USAGE.VERTEX | BUFFER_USAGE.COPY_DST, label: `visualize-geometry-${geometry.id}-vertices` });
    }
    if (!indexBuffer || existing.indexBytes !== indexBytes) {
      indexBuffer?.destroy();
      indexBuffer = device.createBuffer({ size: Math.max(4, indexBytes), usage: BUFFER_USAGE.INDEX | BUFFER_USAGE.COPY_DST, label: `visualize-geometry-${geometry.id}-indices` });
    }
    device.queue.writeBuffer(vertexBuffer, 0, positions);
    device.queue.writeBuffer(indexBuffer, 0, indices);
    const next = { revision: geometry.revision, vertexBytes, indexBytes, vertexBuffer, indexBuffer };
    geometryBuffers.set(geometry.id, next);
    return { buffers: next, uploaded: true };
  }

  function uploadInstances(resource) {
    const existing = instanceBuffers.get(resource.id);
    const data = new Float32Array(resource.values.length * 20);
    let offset = 0;
    for (const instance of resource.values) {
      data.set(instance.worldTransform, offset);
      data.set(instance.colorLinear, offset + 16);
      offset += 20;
    }
    const byteLength = data.byteLength;
    if (existing && existing.revision === resource.revision && existing.byteLength === byteLength)
      return { buffer: existing.buffer, uploaded: false };
    existing?.buffer.destroy();
    const buffer = device.createBuffer({
      size: Math.max(4, byteLength),
      usage: BUFFER_USAGE.VERTEX | BUFFER_USAGE.COPY_DST,
      label: `visualize-instances-${resource.id}`
    });
    device.queue.writeBuffer(buffer, 0, data);
    instanceBuffers.set(resource.id, { revision: resource.revision, byteLength, buffer });
    return { buffer, uploaded: true };
  }

  function pipelineFor(material, instanced) {
    const transparent = material.baseColorLinear[3] < 1;
    const key = (instanced ? "instanced-" : "single-") +
      (material.isDoubleSided ? "double" : "culled") + (transparent ? "-alpha" : "-opaque");
    if (pipelineVariants.has(key)) return pipelineVariants.get(key);
    const shader = device.createShaderModule({ code: instanced ? INSTANCED_SHADER : SHADER, label: "visualize-v1-frame" });
    const buffers = [{
      arrayStride: 12, stepMode: "vertex",
      attributes: [{ shaderLocation: 0, offset: 0, format: "float32x3" }]
    }];
    if (instanced) buffers.push({
      arrayStride: 80, stepMode: "instance",
      attributes: [
        { shaderLocation: 1, offset: 0, format: "float32x4" },
        { shaderLocation: 2, offset: 16, format: "float32x4" },
        { shaderLocation: 3, offset: 32, format: "float32x4" },
        { shaderLocation: 4, offset: 48, format: "float32x4" },
        { shaderLocation: 5, offset: 64, format: "float32x4" }
      ]
    });
    const pipeline = device.createRenderPipeline({
      label: `visualize-v1-${key}`, layout: "auto",
      vertex: { module: shader, entryPoint: "vs", buffers },
      fragment: {
        module: shader, entryPoint: "fs",
        targets: [{
          format,
          ...(transparent ? { blend: {
            color: { srcFactor: "src-alpha", dstFactor: "one-minus-src-alpha", operation: "add" },
            alpha: { srcFactor: "one", dstFactor: "one-minus-src-alpha", operation: "add" }
          } } : {})
        }]
      },
      primitive: { topology: "triangle-list", frontFace: "ccw", cullMode: material.isDoubleSided ? "none" : "back" },
      depthStencil: { format: "depth24plus", depthWriteEnabled: !transparent, depthCompare: "less-equal" }
    });
    const result = { key, pipeline };
    pipelineVariants.set(key, result);
    return result;
  }

  function bindingFor(commandIndex, pipeline) {
    let binding = commandBindings.get(commandIndex);
    if (!binding) {
      const buffer = device.createBuffer({ size: 208, usage: BUFFER_USAGE.UNIFORM | BUFFER_USAGE.COPY_DST, label: `visualize-command-${commandIndex}-uniforms` });
      binding = { buffer, bindGroup: null, pipelineKey: null };
      commandBindings.set(commandIndex, binding);
    }
    if (binding.pipelineKey !== pipeline.key) {
      binding.bindGroup = device.createBindGroup({
        layout: pipeline.pipeline.getBindGroupLayout(0),
        entries: [{ binding: 0, resource: { buffer: binding.buffer } }]
      });
      binding.pipelineKey = pipeline.key;
    }
    return binding;
  }

  function writeUniforms(buffer, command, view, material) {
    const data = new Float32Array(52);
    data.set(command.worldTransform, 0);
    data.set(view.viewMatrix, 16);
    data.set(view.projectionMatrix, 32);
    data.set(material.baseColorLinear, 48);
    device.queue.writeBuffer(buffer, 0, data);
  }

  function ensureDepthView(width, height) {
    const safeWidth = Math.max(1, width | 0);
    const safeHeight = Math.max(1, height | 0);
    if (!depthTexture || depthWidth !== safeWidth || depthHeight !== safeHeight) {
      depthTexture?.destroy();
      depthTexture = device.createTexture({
        size: { width: safeWidth, height: safeHeight, depthOrArrayLayers: 1 },
        format: "depth24plus", usage: TEXTURE_USAGE.RENDER_ATTACHMENT,
        label: "visualize-frame-depth"
      });
      depthWidth = safeWidth;
      depthHeight = safeHeight;
    }
    return depthTexture.createView();
  }

  function render(submission) {
    ensureActive();
    require(submission?.schema === SCHEMA && Object.isFrozen(submission),
      "expected a validated immutable v1 snapshot from parseVisualizerBrowserSubmission.");
    const resolved = submission.commands.map((command, commandIndex) => {
      require(Number.isSafeInteger(command.baseVertex) && command.baseVertex >= -0x80000000 && command.baseVertex <= 0x7fffffff,
        `command ${commandIndex} baseVertex is outside the WebGPU signed 32-bit range.`);
      require(command.indexCount <= 0xffffffff && command.firstIndex <= 0xffffffff,
        `command ${commandIndex} index range exceeds WebGPU uint32 limits.`);
      const geometry = resourceById(submission.geometries, command.geometryId);
      const material = resourceById(submission.materials, command.materialId);
      const instanceResource = command.instanceResourceId === null ? null :
        resourceById(submission.instances, command.instanceResourceId);
      require(geometry && material, `command ${commandIndex} references a missing geometry or material.`);
      require(command.instanceResourceId === null || instanceResource,
        `command ${commandIndex} references a missing instance resource.`);
      return { command, commandIndex, geometry, material, instanceResource };
    });

    const colorTexture = context.getCurrentTexture();
    const colorView = colorTexture.createView();
    const depthView = ensureDepthView(colorTexture.width, colorTexture.height);
    const encoder = device.createCommandEncoder({ label: "visualize-v1-frame" });
    const pass = encoder.beginRenderPass({
      colorAttachments: [{ view: colorView, clearValue: { r: 0.012, g: 0.018, b: 0.03, a: 1 }, loadOp: "clear", storeOp: "store" }],
      depthStencilAttachment: { view: depthView, depthClearValue: 1, depthLoadOp: "clear", depthStoreOp: "store" }
    });

    const batches = [];
    for (const entry of resolved) {
      const previous = batches[batches.length - 1];
      const prior = previous?.entries[previous.entries.length - 1];
      const command = entry.command;
      const priorCommand = prior?.command;
      const canBatch = prior && command.instanceResourceId !== null &&
        priorCommand.instanceResourceId === command.instanceResourceId &&
        entry.geometry.id === prior.geometry.id && entry.geometry.revision === prior.geometry.revision &&
        entry.material.id === prior.material.id && entry.material.revision === prior.material.revision &&
        command.indexCount === priorCommand.indexCount && command.firstIndex === priorCommand.firstIndex &&
        command.baseVertex === priorCommand.baseVertex && command.representation === priorCommand.representation &&
        command.worldTransform.every((value, index) => value === priorCommand.worldTransform[index]) &&
        command.firstInstance === priorCommand.firstInstance + priorCommand.instanceCount &&
        entry.instanceResource?.identityMap !== undefined && prior.instanceResource?.identityMap !== undefined;
      if (canBatch) previous.entries.push(entry);
      else batches.push({ entries: [entry] });
    }

    let totalIndexCount = 0;
    let totalInstances = 0;
    let geometryUploadCount = 0;
    let instanceUploadCount = 0;
    const draws = [];
    for (const batch of batches) {
      const entry = batch.entries[0];
      const { command, commandIndex, geometry, material, instanceResource } = entry;
      const instanceCount = batch.entries.reduce((sum, item) => sum + item.command.instanceCount, 0);
      const { buffers, uploaded } = uploadGeometry(geometry);
      if (uploaded) geometryUploadCount++;
      const instanced = instanceResource !== null;
      let instanceBuffer = null;
      if (instanced) {
        const uploadedInstances = uploadInstances(instanceResource);
        instanceBuffer = uploadedInstances.buffer;
        if (uploadedInstances.uploaded) instanceUploadCount++;
      }
      const variant = pipelineFor(material, instanced);
      const binding = bindingFor(commandIndex, variant);
      writeUniforms(binding.buffer, command, submission.view, material);
      pass.setPipeline(variant.pipeline);
      pass.setBindGroup(0, binding.bindGroup);
      pass.setVertexBuffer(0, buffers.vertexBuffer);
      if (instanced) pass.setVertexBuffer(1, instanceBuffer);
      pass.setIndexBuffer(buffers.indexBuffer, "uint32");
      pass.drawIndexed(command.indexCount, instanceCount, command.firstIndex, command.baseVertex, command.firstInstance);
      totalIndexCount += batch.entries.reduce((sum, item) => sum + item.command.indexCount, 0);
      totalInstances += instanceCount;
      const instanceIdentities = instanced && instanceResource.identityMap
        ? instanceResource.identityMap.slice(command.firstInstance, command.firstInstance + instanceCount)
        : instanced && instanceCount > 1 ? null
        : batch.entries.map(item => ({
            entityId: item.command.entityId, partId: item.command.partId,
            representation: item.command.representation,
            ...(item.command.semanticRole === undefined ? {} : { semanticRole: item.command.semanticRole })
          }));
      draws.push(Object.freeze({
        commandIndex, sourceCommandIndices: Object.freeze(batch.entries.map(item => item.commandIndex)),
        indexCount: command.indexCount, instanceCount,
        geometryId: geometry.id, geometryRevision: geometry.revision,
        materialId: material.id, materialRevision: material.revision,
        instanceResourceId: command.instanceResourceId,
        entityId: command.entityId, partId: command.partId,
        representation: command.representation,
        semanticRole: command.semanticRole ?? null,
        sourceSemanticRoles: Object.freeze(batch.entries.map(item => item.command.semanticRole ?? null)),
        instanceIdentities: instanceIdentities === null ? null : Object.freeze(instanceIdentities),
        geometryUploaded: uploaded
      }));
    }
    pass.end();
    device.queue.submit([encoder.finish()]);
    return Object.freeze({
      drawCalls: draws.length, indexCount: totalIndexCount, totalInstances,
      geometryUploadCount, instanceUploadCount, draws: Object.freeze(draws),
      sourceId: submission.source.sourceId, sourceRevision: submission.source.sourceRevision,
      observerId: submission.observer?.observerId ?? null,
      observerRevision: submission.observer?.observerRevision ?? null
    });
  }

  function dispose() {
    if (disposed) return;
    disposed = true;
    for (const entry of geometryBuffers.values()) {
      entry.vertexBuffer.destroy();
      entry.indexBuffer.destroy();
    }
    for (const entry of instanceBuffers.values()) entry.buffer.destroy();
    for (const entry of commandBindings.values()) entry.buffer.destroy();
    depthTexture?.destroy();
    geometryBuffers.clear();
    instanceBuffers.clear();
    commandBindings.clear();
    pipelineVariants.clear();
    depthTexture = null;
    depthWidth = 0;
    depthHeight = 0;
  }

  return Object.freeze({ render, dispose });
}
