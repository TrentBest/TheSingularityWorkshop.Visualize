# UML source documentation

This folder records source-backed UML for individual C# files. Pages describe implementation at the audited branch revision, not intended future behavior. The automated coverage gate currently enforces every root-level production contract, every production C# file under `src/GPU` (including Vulkan), and the top-level C# implementation files in the GUI.SVG and Renderer adapters.

## Core production contract coverage

| Source file | UML page | Coverage |
|---|---|---|
| `IVisualizerBackend.cs` | [IVisualizerBackend](IVisualizerBackend.cs.md) | Documented |
| `IVisualizerFrameAdapter.cs` | [IVisualizerFrameAdapter](IVisualizerFrameAdapter.cs.md) | Documented |
| `IVisualizerImageResourceProvider.cs` | [IVisualizerImageResourceProvider](IVisualizerImageResourceProvider.cs.md) | Documented |
| `IVisualizerResourceProvider.cs` | [IVisualizerResourceProvider](IVisualizerResourceProvider.cs.md) | Documented |
| `SvgVisualizerBackend.cs` | [SvgVisualizerBackend](SvgVisualizerBackend.cs.md) | Documented |
| `VisualizeMicroBundle.cs` | [VisualizeMicroBundle](VisualizeMicroBundle.cs.md) | Documented |
| `Visualizer.cs` | [Visualizer](Visualizer.cs.md) | Documented |
| `VisualizerBucketCache.cs` | [VisualizerBucketCache](VisualizerBucketCache.cs.md) | Documented |
| `VisualizerBucketFrameSnapshot.cs` | [VisualizerBucketFrameSnapshot](VisualizerBucketFrameSnapshot.cs.md) | Documented |
| `VisualizerCapabilities.cs` | [VisualizerCapabilities](VisualizerCapabilities.cs.md) | Documented |
| `VisualizerExecution.cs` | [VisualizerExecution](VisualizerExecution.cs.md) | Documented |
| `VisualizerFrame.cs` | [VisualizerFrame](VisualizerFrame.cs.md) | Documented |
| `VisualizerFrameResult.cs` | [VisualizerFrameResult](VisualizerFrameResult.cs.md) | Documented |\n| `VisualizerFrameSequenceExporter.cs` | [VisualizerFrameSequenceExporter](VisualizerFrameSequenceExporter.cs.md) | Documented |
| `VisualizerGeometry.cs` | [VisualizerGeometry](VisualizerGeometry.cs.md) | Documented |
| `VisualizerImageFrameResourcePlanner.cs` | [VisualizerImageFrameResourcePlanner](VisualizerImageFrameResourcePlanner.cs.md) | Documented |
| `VisualizerInstanceBuffer.cs` | [VisualizerInstanceBuffer](VisualizerInstanceBuffer.cs.md) | Documented |
| `VisualizerMaterial.cs` | [VisualizerMaterial](VisualizerMaterial.cs.md) | Documented |
| `VisualizerProjectionBatch.cs` | [VisualizerProjectionBatch](VisualizerProjectionBatch.cs.md) | Documented |
| `VisualizerProjectionRequest.cs` | [VisualizerProjectionRequest](VisualizerProjectionRequest.cs.md) | Documented |
| `VisualizerResourceCatalog.cs` | [VisualizerResourceCatalog](VisualizerResourceCatalog.cs.md) | Documented |
| `VisualizerResourceId.cs` | [VisualizerResourceId](VisualizerResourceId.cs.md) | Documented |
| `VisualizerRetainedImage.cs` | [VisualizerRetainedImage](VisualizerRetainedImage.cs.md) | Documented |
| `VisualizerRetainedImageCoverage.cs` | [VisualizerRetainedImageCoverage](VisualizerRetainedImageCoverage.cs.md) | Documented |
| `VisualizerRetainedImagePayload.cs` | [VisualizerRetainedImagePayload](VisualizerRetainedImagePayload.cs.md) | Documented |
| `VisualizerRetainedImageReprojector.cs` | [VisualizerRetainedImageReprojector](VisualizerRetainedImageReprojector.cs.md) | Documented |\n| `VisualizerRetainedImageCompositor.cs` | [VisualizerRetainedImageCompositor](VisualizerRetainedImageCompositor.cs.md) | Documented |
| `VisualizerSceneSnapshot.cs` | [VisualizerSceneSnapshot](VisualizerSceneSnapshot.cs.md) | Documented |
| `VisualizerSvgDocument.cs` | [VisualizerSvgDocument](VisualizerSvgDocument.cs.md) | Documented |
| `StoryBuilderAuthoredSceneBeatManifest.cs` | [StoryBuilderAuthoredSceneBeatManifest](StoryBuilderAuthoredSceneBeatManifest.cs.md) | Documented |

## GPU abstraction and Vulkan implementation

| Source path | UML page |
|---|---|
| `src/GPU/GpuAdapterInfo.cs` | [GpuAdapterInfo](GPU/GpuAdapterInfo.cs.md) |
| `src/GPU/GpuBufferDescriptor.cs` | [GpuBufferDescriptor](GPU/GpuBufferDescriptor.cs.md) |
| `src/GPU/GpuBufferUsage.cs` | [GpuBufferUsage](GPU/GpuBufferUsage.cs.md) |
| `src/GPU/GpuDeviceInfo.cs` | [GpuDeviceInfo](GPU/GpuDeviceInfo.cs.md) |
| `src/GPU/GpuHostInfo.cs` | [GpuHostInfo](GPU/GpuHostInfo.cs.md) |
| `src/GPU/GpuSystemDetectionResult.cs` | [GpuSystemDetectionResult](GPU/GpuSystemDetectionResult.cs.md) |
| `src/GPU/GpuSystemDetector.cs` | [GpuSystemDetector](GPU/GpuSystemDetector.cs.md) |
| `src/GPU/IGpuAdapterProvider.cs` | [IGpuAdapterProvider](GPU/IGpuAdapterProvider.cs.md) |
| `src/GPU/IGpuBuffer.cs` | [IGpuBuffer](GPU/IGpuBuffer.cs.md) |
| `src/GPU/IGpuDevice.cs` | [IGpuDevice](GPU/IGpuDevice.cs.md) |
| `src/GPU/ResolvedVisualizerDrawCommand.cs` | [ResolvedVisualizerDrawCommand](GPU/ResolvedVisualizerDrawCommand.cs.md) |
| `src/GPU/VisualizerFrameResolver.cs` | [VisualizerFrameResolver](GPU/VisualizerFrameResolver.cs.md) |
| `src/GPU/VisualizerFrameSubmissionExporter.cs` | [VisualizerFrameSubmissionExporter](GPU/VisualizerFrameSubmissionExporter.cs.md) |
| `src/GPU/VisualizerFrameResourcePlanner.cs` | [VisualizerFrameResourcePlanner](GPU/VisualizerFrameResourcePlanner.cs.md) |
| `src/GPU/VisualizerWorkloadEncoder.cs` | [VisualizerWorkloadEncoder](GPU/VisualizerWorkloadEncoder.cs.md) |
| `src/GPU/VisualizerFrameWorkloadEncoder.cs` | [VisualizerFrameWorkloadEncoder](GPU/VisualizerFrameWorkloadEncoder.cs.md) |

| `src/GPU/Vulkan/VulkanBorrowedDeviceContext.cs` | [VulkanBorrowedDeviceContext](GPU/Vulkan/VulkanBorrowedDeviceContext.cs.md) |
| `src/GPU/Vulkan/IVulkanBorrowedImageLease.cs` | [IVulkanBorrowedImageLease](GPU/Vulkan/IVulkanBorrowedImageLease.cs.md) |
| `src/GPU/Vulkan/VulkanBorrowedImageTarget.cs` | [VulkanBorrowedImageTarget](GPU/Vulkan/VulkanBorrowedImageTarget.cs.md) |
| `src/GPU/Vulkan/VulkanBorrowedImageView.cs` | [VulkanBorrowedImageView](GPU/Vulkan/VulkanBorrowedImageView.cs.md) |
| `src/GPU/Vulkan/VulkanBorrowedDepthAttachment.cs` | [VulkanBorrowedDepthAttachment](GPU/Vulkan/VulkanBorrowedDepthAttachment.cs.md) |
| `src/GPU/Vulkan/VulkanBorrowedRenderCompletion.cs` | [VulkanBorrowedRenderCompletion](GPU/Vulkan/VulkanBorrowedRenderCompletion.cs.md) |
| `src/GPU/Vulkan/VulkanGpuDevice.BorrowedDepthAttachments.cs` | [VulkanGpuDevice.BorrowedDepthAttachments](GPU/Vulkan/VulkanGpuDevice.BorrowedDepthAttachments.cs.md) |
| `src/GPU/Vulkan/VulkanRenderTargetDescription.cs` | [VulkanRenderTargetDescription](GPU/Vulkan/VulkanRenderTargetDescription.cs.md) |
| `src/GPU/Vulkan/VulkanGpuDevice.BorrowedImages.cs` | [VulkanGpuDevice.BorrowedImages](GPU/Vulkan/VulkanGpuDevice.BorrowedImages.cs.md) |
| `src/GPU/Vulkan/VulkanAdapterProvider.cs` | [VulkanAdapterProvider](GPU/Vulkan/VulkanAdapterProvider.cs.md) |
| `src/GPU/Vulkan/VulkanBufferUsageMapper.cs` | [VulkanBufferUsageMapper](GPU/Vulkan/VulkanBufferUsageMapper.cs.md) |
| `src/GPU/Vulkan/VulkanGpuBuffer.cs` | [VulkanGpuBuffer](GPU/Vulkan/VulkanGpuBuffer.cs.md) |
| `src/GPU/Vulkan/VulkanGpuDevice.cs` | [VulkanGpuDevice](GPU/Vulkan/VulkanGpuDevice.cs.md) |
| `src/GPU/Vulkan/VulkanGpuDevice.Rendering.cs` | [VulkanGpuDevice.Rendering](GPU/Vulkan/VulkanGpuDevice.Rendering.cs.md) |
| `src/GPU/Vulkan/VulkanGpuDevice.RenderingCache.cs` | [VulkanGpuDevice.RenderingCache](GPU/Vulkan/VulkanGpuDevice.RenderingCache.cs.md) |
| `src/GPU/Vulkan/VulkanMemoryTypeSelector.cs` | [VulkanMemoryTypeSelector](GPU/Vulkan/VulkanMemoryTypeSelector.cs.md) |
| `src/GPU/Vulkan/VulkanOffscreenColorFormatSelector.cs` | [VulkanOffscreenColorFormatSelector](GPU/Vulkan/VulkanOffscreenColorFormatSelector.cs.md) |
| `src/GPU/Vulkan/VulkanOffscreenDepthFormatSelector.cs` | [VulkanOffscreenDepthFormatSelector](GPU/Vulkan/VulkanOffscreenDepthFormatSelector.cs.md) |
| `src/GPU/Vulkan/VulkanOffscreenImage.cs` | [VulkanOffscreenImage](GPU/Vulkan/VulkanOffscreenImage.cs.md) |
| `src/GPU/Vulkan/VulkanQueueFamilySelector.cs` | [VulkanQueueFamilySelector](GPU/Vulkan/VulkanQueueFamilySelector.cs.md) |

**Automated check:** `node scripts/test_uml_coverage.cjs` discovers root-level C# contracts, all C# files under `src/GPU`, and top-level adapter implementation files in `integrations/GuiSvg` and `integrations/RendererAdapter`; it requires a path-preserving UML companion and an index entry for each.


## Cross-package integration adapters

| Source path | UML page |
|---|---|
| `integrations/GuiSvg/GuiSvgVisualizerBackend.cs` | [GuiSvgVisualizerBackend](integrations/GuiSvg/GuiSvgVisualizerBackend.cs.md) |
| `integrations/RendererAdapter/IRendererResourceIdMapper.cs` | [IRendererResourceIdMapper](integrations/RendererAdapter/IRendererResourceIdMapper.cs.md) |
| `integrations/RendererAdapter/IRendererImageIdMapper.cs` | [IRendererImageIdMapper](integrations/RendererAdapter/IRendererImageIdMapper.cs.md) |
| `integrations/RendererAdapter/RendererFrameAdapter.cs` | [RendererFrameAdapter](integrations/RendererAdapter/RendererFrameAdapter.cs.md) |
| `integrations/RendererAdapter/RendererVisualizerFrame.cs` | [RendererVisualizerFrame](integrations/RendererAdapter/RendererVisualizerFrame.cs.md) |
| `integrations/RendererAdapter/RendererFrameSubmissionExporter.cs` | [RendererFrameSubmissionExporter](integrations/RendererAdapter/RendererFrameSubmissionExporter.cs.md) |

The gate intentionally selects only top-level implementation files in these adapter folders. Nested `Proof/**` programs are executable evidence harnesses, not production adapter contracts; they are tracked separately with sample/proof documentation.

## Sample behavior documentation

Executable sample pages, browser WebGPU workloads, native proof programs and their evidence boundaries are mapped in [SAMPLE_BEHAVIOR_MAP.md](../SAMPLE_BEHAVIOR_MAP.md). This inventory is separate from the production UML gate and from the automated test behavior map.

## Test behavior documentation

The checked-in automated test suites are mapped by behavior and evidence boundary in [TEST_BEHAVIOR_MAP.md](../TEST_BEHAVIOR_MAP.md). Tests remain executable specifications rather than production UML contracts; the map is maintained separately so a passing unit test is not mistaken for physical-GPU, native presentation, or browser parity evidence.

## Remaining implementation and verification surfaces

The following are inventoried but are not yet enforced by the UML coverage gate:

- **Integration proof programs:** nested `integrations/**/Proof/*.cs` and named proof projects — executable evidence harnesses, documented separately from production adapter contracts.
- **Samples and proofs:** `samples/**/*.cs` — runnable demonstrations and proof harnesses; the [Proof and Sample Catalog](../PROOF_CATALOG.md) records their tested contracts and evidence boundaries.
- **Tests:** `tests/**/*.cs` — executable specifications; inventory them in test documentation rather than treating them as production API UML.
- **WebGPU/host samples:** JavaScript, HTML, shader, and JSON sources are behavior-bearing artifacts too; their own test and sample documentation should account for them. The catalog is an initial behavior/evidence map, not a source-level coverage gate.

## Rules

- One page per in-scope production `.cs` file; preserve its source path in the page title.
- Include a class/interface diagram, responsibilities, public contract, dependencies, and observed constraints.
- Distinguish executable behavior from architectural intent and from future work.
- Link evidence to exact source paths and tests where known; do not infer GPU output from API presence or software-renderer correctness.
- Do not close repository-wide UML coverage until integration, sample, and test surfaces have explicit coverage or reasoned exclusions.
