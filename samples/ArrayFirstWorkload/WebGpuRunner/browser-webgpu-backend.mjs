const SCHEMA = "visualize.browser-submission.v1";
const BUFFER_USAGE = Object.freeze({ INDEX: 0x10, VERTEX: 0x20, UNIFORM: 0x40, COPY_DST: 0x08 });

const SHADER = `
struct DrawUniforms {
  world: mat4x4f,
  view: mat4x4f,
  projection: mat4x4f,
  color: vec4f,
};
@group(0) @binding(0) var<uniform> draw: DrawUniforms;

struct VertexOutput {
  @builtin(position) position: vec4f,
};

@vertex fn vs(@location(0) position: vec3f) -> VertexOutput {
  var output: VertexOutput;
  output.position = draw.projection * draw.view * draw.world * vec4f(position, 1.0);
  return output;
}

@fragment fn fs() -> @location(0) vec4f {
  return draw.color;
}
`;

function require(condition, message) {
  if (!condition) throw new TypeError("Invalid Visualize WebGPU submission: " + message);
}

function resourceById(resources, id) {
  return resources.find(resource => resource.id === id);
}

/**
 * Creates a small WebGPU consumer for one indexed, non-instanced draw.
 *
 * The host supplies an already requested device and an already configured
 * GPUCanvasContext. This backend never acquires/configures/destroys either.
 * Input must be the detached immutable snapshot returned by
 * parseVisualizerBrowserSubmission.
 */
export function createVisualizerWebGpuBackend({ device, context, format }) {
  if (!device || !device.queue) throw new TypeError("A host-supplied WebGPU device is required.");
  if (!context || typeof context.getCurrentTexture !== "function")
    throw new TypeError("A host-supplied configured GPUCanvasContext is required.");
  if (typeof format !== "string" || !format.trim())
    throw new TypeError("The host-supplied canvas texture format is required.");

  const geometryBuffers = new Map();
  const pipelineVariants = new Map();
  const uniformBuffer = device.createBuffer({
    size: 208,
    usage: BUFFER_USAGE.UNIFORM | BUFFER_USAGE.COPY_DST,
    label: "visualize-draw-uniforms"
  });
  let disposed = false;

  function ensureActive() {
    if (disposed) throw new Error("The Visualize WebGPU backend has been disposed.");
  }

  function uploadGeometry(geometry) {
    const existing = geometryBuffers.get(geometry.id);
    const vertexBytes = geometry.positions.length * Float32Array.BYTES_PER_ELEMENT;
    const indexBytes = geometry.indices.length * Uint32Array.BYTES_PER_ELEMENT;
    if (existing && existing.revision === geometry.revision &&
        existing.vertexBytes === vertexBytes && existing.indexBytes === indexBytes) {
      return { buffers: existing, uploaded: false };
    }

    const positions = new Float32Array(geometry.positions);
    const indices = new Uint32Array(geometry.indices);
    let vertexBuffer = existing?.vertexBuffer;
    let indexBuffer = existing?.indexBuffer;

    if (!vertexBuffer || existing.vertexBytes !== vertexBytes) {
      vertexBuffer?.destroy();
      vertexBuffer = device.createBuffer({
        size: Math.max(4, vertexBytes),
        usage: BUFFER_USAGE.VERTEX | BUFFER_USAGE.COPY_DST,
        label: `visualize-geometry-${geometry.id}-vertices`
      });
    }
    if (!indexBuffer || existing.indexBytes !== indexBytes) {
      indexBuffer?.destroy();
      indexBuffer = device.createBuffer({
        size: Math.max(4, indexBytes),
        usage: BUFFER_USAGE.INDEX | BUFFER_USAGE.COPY_DST,
        label: `visualize-geometry-${geometry.id}-indices`
      });
    }

    device.queue.writeBuffer(vertexBuffer, 0, positions);
    device.queue.writeBuffer(indexBuffer, 0, indices);
    const next = { revision: geometry.revision, vertexBytes, indexBytes, vertexBuffer, indexBuffer };
    geometryBuffers.set(geometry.id, next);
    return { buffers: next, uploaded: true };
  }

  function pipelineFor(isDoubleSided) {
    const key = isDoubleSided ? "double-sided" : "back-face-culled";
    if (pipelineVariants.has(key)) return pipelineVariants.get(key);
    const shader = device.createShaderModule({ code: SHADER, label: "visualize-v1-indexed-draw" });
    const pipeline = device.createRenderPipeline({
      label: `visualize-v1-${key}`,
      layout: "auto",
      vertex: {
        module: shader,
        entryPoint: "vs",
        buffers: [{
          arrayStride: 12,
          attributes: [{ shaderLocation: 0, offset: 0, format: "float32x3" }]
        }]
      },
      fragment: { module: shader, entryPoint: "fs", targets: [{ format }] },
      primitive: {
        topology: "triangle-list",
        frontFace: "ccw",
        cullMode: isDoubleSided ? "none" : "back"
      }
    });
    const bindGroup = device.createBindGroup({
      layout: pipeline.getBindGroupLayout(0),
      entries: [{ binding: 0, resource: { buffer: uniformBuffer } }]
    });
    const result = { pipeline, bindGroup };
    pipelineVariants.set(key, result);
    return result;
  }

  function writeUniforms(command, view, material) {
    const data = new Float32Array(52);
    data.set(command.worldTransform, 0);
    data.set(view.viewMatrix, 16);
    data.set(view.projectionMatrix, 32);
    data.set(material.baseColorLinear, 48);
    device.queue.writeBuffer(uniformBuffer, 0, data);
  }

  function render(submission, commandIndex = 0) {
    ensureActive();
    require(submission?.schema === SCHEMA && Object.isFrozen(submission),
      "expected a validated immutable v1 snapshot from parseVisualizerBrowserSubmission.");
    require(Number.isSafeInteger(commandIndex) && commandIndex >= 0 &&
      commandIndex < submission.commands.length, "commandIndex is outside the ordered command list.");

    const command = submission.commands[commandIndex];
    require(command.instanceResourceId === null && command.instanceCount === 1 && command.firstInstance === 0,
      "the first backend slice supports one non-instanced draw only.");
    const geometry = resourceById(submission.geometries, command.geometryId);
    const material = resourceById(submission.materials, command.materialId);
    require(geometry && material, "the command's geometry or material resource is missing.");

    const { buffers, uploaded } = uploadGeometry(geometry);
    const variant = pipelineFor(material.isDoubleSided);
    writeUniforms(command, submission.view, material);

    const encoder = device.createCommandEncoder({ label: "visualize-v1-frame" });
    const pass = encoder.beginRenderPass({
      colorAttachments: [{
        view: context.getCurrentTexture().createView(),
        clearValue: { r: 0.012, g: 0.018, b: 0.03, a: 1 },
        loadOp: "clear",
        storeOp: "store"
      }]
    });
    pass.setPipeline(variant.pipeline);
    pass.setBindGroup(0, variant.bindGroup);
    pass.setVertexBuffer(0, buffers.vertexBuffer);
    pass.setIndexBuffer(buffers.indexBuffer, "uint32");
    pass.drawIndexed(command.indexCount, 1, command.firstIndex, command.baseVertex, 0);
    pass.end();
    device.queue.submit([encoder.finish()]);

    return Object.freeze({
      drawCalls: 1,
      indexCount: command.indexCount,
      geometryId: geometry.id,
      geometryRevision: geometry.revision,
      materialId: material.id,
      materialRevision: material.revision,
      entityId: command.entityId,
      partId: command.partId,
      representation: command.representation,
      sourceId: submission.source.sourceId,
      sourceRevision: submission.source.sourceRevision,
      geometryUploaded: uploaded
    });
  }

  function dispose() {
    if (disposed) return;
    disposed = true;
    for (const entry of geometryBuffers.values()) {
      entry.vertexBuffer.destroy();
      entry.indexBuffer.destroy();
    }
    geometryBuffers.clear();
    pipelineVariants.clear();
    uniformBuffer.destroy();
  }

  return Object.freeze({ render, dispose });
}
