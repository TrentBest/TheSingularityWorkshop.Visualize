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

function require(condition, message) {
  if (!condition) throw new TypeError("Invalid Visualize WebGPU submission: " + message);
}

function resourceById(resources, id) {
  return resources.find(resource => resource.id === id);
}

/**
 * Creates a Visualize-owned browser WebGPU consumer for an ordered multi-command frame.
 *
 * The host supplies an already requested device and an already configured GPUCanvasContext.
 * Visualize owns resource realization, depth attachment, ordered draw execution, and GPU
 * resource disposal. The host retains device/context acquisition, resize notification via
 * the current surface texture, and host lifecycle.
 *
 * This first multi-command slice supports indexed, non-instanced draws. Instanced commands
 * remain explicitly rejected until the instance-buffer layout is wired into the vertex stage.
 */
export function createVisualizerWebGpuBackend({ device, context, format }) {
  if (!device || !device.queue) throw new TypeError("A host-supplied WebGPU device is required.");
  if (!context || typeof context.getCurrentTexture !== "function")
    throw new TypeError("A host-supplied configured GPUCanvasContext is required.");
  if (typeof format !== "string" || !format.trim())
    throw new TypeError("The host-supplied canvas texture format is required.");

  const geometryBuffers = new Map();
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

  function pipelineFor(material) {
    const transparent = material.baseColorLinear[3] < 1;
    const key = (material.isDoubleSided ? "double" : "culled") + (transparent ? "-alpha" : "-opaque");
    if (pipelineVariants.has(key)) return pipelineVariants.get(key);

    const shader = device.createShaderModule({ code: SHADER, label: "visualize-v1-multi-command" });
    const pipeline = device.createRenderPipeline({
      label: `visualize-v1-${key}`,
      layout: "auto",
      vertex: {
        module: shader,
        entryPoint: "vs",
        buffers: [{
          arrayStride: 12,
          stepMode: "vertex",
          attributes: [{ shaderLocation: 0, offset: 0, format: "float32x3" }]
        }]
      },
      fragment: {
        module: shader,
        entryPoint: "fs",
        targets: [{
          format,
          ...(transparent ? {
            blend: {
              color: { srcFactor: "src-alpha", dstFactor: "one-minus-src-alpha", operation: "add" },
              alpha: { srcFactor: "one", dstFactor: "one-minus-src-alpha", operation: "add" }
            }
          } : {})
        }]
      },
      primitive: {
        topology: "triangle-list",
        frontFace: "ccw",
        cullMode: material.isDoubleSided ? "none" : "back"
      },
      depthStencil: {
        format: "depth24plus",
        depthWriteEnabled: !transparent,
        depthCompare: "less-equal"
      }
    });
    const result = { key, pipeline };
    pipelineVariants.set(key, result);
    return result;
  }

  function bindingFor(commandIndex, pipeline) {
    let binding = commandBindings.get(commandIndex);
    if (!binding) {
      const buffer = device.createBuffer({
        size: 208,
        usage: BUFFER_USAGE.UNIFORM | BUFFER_USAGE.COPY_DST,
        label: `visualize-command-${commandIndex}-uniforms`
      });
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
        format: "depth24plus",
        usage: TEXTURE_USAGE.RENDER_ATTACHMENT,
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
      require(command.instanceResourceId === null && command.instanceCount === 1 && command.firstInstance === 0,
        `command ${commandIndex} uses instancing; the current backend slice is non-instanced.`);
      require(Number.isSafeInteger(command.baseVertex) &&
        command.baseVertex >= -0x80000000 && command.baseVertex <= 0x7fffffff,
        `command ${commandIndex} baseVertex is outside the WebGPU signed 32-bit range.`);
      require(command.indexCount <= 0xffffffff && command.firstIndex <= 0xffffffff,
        `command ${commandIndex} index range exceeds WebGPU uint32 limits.`);
      const geometry = resourceById(submission.geometries, command.geometryId);
      const material = resourceById(submission.materials, command.materialId);
      require(geometry && material, `command ${commandIndex} references a missing geometry or material.`);
      return { command, commandIndex, geometry, material };
    });

    const colorTexture = context.getCurrentTexture();
    const colorView = colorTexture.createView();
    const depthView = ensureDepthView(colorTexture.width, colorTexture.height);
    const encoder = device.createCommandEncoder({ label: "visualize-v1-frame" });
    const pass = encoder.beginRenderPass({
      colorAttachments: [{
        view: colorView,
        clearValue: { r: 0.012, g: 0.018, b: 0.03, a: 1 },
        loadOp: "clear",
        storeOp: "store"
      }],
      depthStencilAttachment: {
        view: depthView,
        depthClearValue: 1,
        depthLoadOp: "clear",
        depthStoreOp: "store"
      }
    });

    let totalIndexCount = 0;
    let geometryUploadCount = 0;
    const draws = [];
    for (const entry of resolved) {
      const { command, commandIndex, geometry, material } = entry;
      const { buffers, uploaded } = uploadGeometry(geometry);
      if (uploaded) geometryUploadCount++;
      const variant = pipelineFor(material);
      const binding = bindingFor(commandIndex, variant);
      writeUniforms(binding.buffer, command, submission.view, material);

      pass.setPipeline(variant.pipeline);
      pass.setBindGroup(0, binding.bindGroup);
      pass.setVertexBuffer(0, buffers.vertexBuffer);
      pass.setIndexBuffer(buffers.indexBuffer, "uint32");
      pass.drawIndexed(command.indexCount, 1, command.firstIndex, command.baseVertex, 0);

      totalIndexCount += command.indexCount;
      draws.push(Object.freeze({
        commandIndex,
        indexCount: command.indexCount,
        geometryId: geometry.id,
        geometryRevision: geometry.revision,
        materialId: material.id,
        materialRevision: material.revision,
        entityId: command.entityId,
        partId: command.partId,
        representation: command.representation,
        geometryUploaded: uploaded
      }));
    }
    pass.end();
    device.queue.submit([encoder.finish()]);

    return Object.freeze({
      drawCalls: draws.length,
      indexCount: totalIndexCount,
      geometryUploadCount,
      draws: Object.freeze(draws),
      sourceId: submission.source.sourceId,
      sourceRevision: submission.source.sourceRevision
    });
  }

  function dispose() {
    if (disposed) return;
    disposed = true;
    for (const entry of geometryBuffers.values()) {
      entry.vertexBuffer.destroy();
      entry.indexBuffer.destroy();
    }
    for (const entry of commandBindings.values())
      entry.buffer.destroy();
    depthTexture?.destroy();
    geometryBuffers.clear();
    commandBindings.clear();
    pipelineVariants.clear();
    depthTexture = null;
    depthWidth = 0;
    depthHeight = 0;
  }

  return Object.freeze({ render, dispose });
}
