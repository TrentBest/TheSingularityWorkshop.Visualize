# UML source documentation

This folder records source-backed UML for individual C# files. Pages describe implementation at the audited branch revision, not intended future behavior. The coverage test enforces companion pages and index entries for every root-level production C# source file.

## Core production contract coverage

| Source file | UML page | Coverage |
|---|---|---|
| `IVisualizerBackend.cs` | [`IVisualizerBackend.cs.md`](IVisualizerBackend.cs.md) | Documented |
| `IVisualizerFrameAdapter.cs` | [`IVisualizerFrameAdapter.cs.md`](IVisualizerFrameAdapter.cs.md) | Documented |
| `IVisualizerImageResourceProvider.cs` | [`IVisualizerImageResourceProvider.cs.md`](IVisualizerImageResourceProvider.cs.md) | Documented |
| `IVisualizerResourceProvider.cs` | [`IVisualizerResourceProvider.cs.md`](IVisualizerResourceProvider.cs.md) | Documented |
| `SvgVisualizerBackend.cs` | [`SvgVisualizerBackend.cs.md`](SvgVisualizerBackend.cs.md) | Documented |
| `VisualizeMicroBundle.cs` | [`VisualizeMicroBundle.cs.md`](VisualizeMicroBundle.cs.md) | Documented |
| `Visualizer.cs` | [`Visualizer.cs.md`](Visualizer.cs.md) | Documented |
| `VisualizerCapabilities.cs` | [`VisualizerCapabilities.cs.md`](VisualizerCapabilities.cs.md) | Documented |
| `VisualizerExecution.cs` | [`VisualizerExecution.cs.md`](VisualizerExecution.cs.md) | Documented |
| `VisualizerFrame.cs` | [`VisualizerFrame.cs.md`](VisualizerFrame.cs.md) | Documented |
| `VisualizerFrameResult.cs` | [`VisualizerFrameResult.cs.md`](VisualizerFrameResult.cs.md) | Documented |
| `VisualizerGeometry.cs` | [`VisualizerGeometry.cs.md`](VisualizerGeometry.cs.md) | Documented |
| `VisualizerImageFrameResourcePlanner.cs` | [`VisualizerImageFrameResourcePlanner.cs.md`](VisualizerImageFrameResourcePlanner.cs.md) | Documented |
| `VisualizerInstanceBuffer.cs` | [`VisualizerInstanceBuffer.cs.md`](VisualizerInstanceBuffer.cs.md) | Documented |
| `VisualizerMaterial.cs` | [`VisualizerMaterial.cs.md`](VisualizerMaterial.cs.md) | Documented |
| `VisualizerProjectionBatch.cs` | [`VisualizerProjectionBatch.cs.md`](VisualizerProjectionBatch.cs.md) | Documented |
| `VisualizerProjectionRequest.cs` | [`VisualizerProjectionRequest.cs.md`](VisualizerProjectionRequest.cs.md) | Documented |
| `VisualizerResourceCatalog.cs` | [`VisualizerResourceCatalog.cs.md`](VisualizerResourceCatalog.cs.md) | Documented |
| `VisualizerResourceId.cs` | [`VisualizerResourceId.cs.md`](VisualizerResourceId.cs.md) | Documented |
| `VisualizerRetainedImage.cs` | [`VisualizerRetainedImage.cs.md`](VisualizerRetainedImage.cs.md) | Documented |
| `VisualizerRetainedImageCoverage.cs` | [`VisualizerRetainedImageCoverage.cs.md`](VisualizerRetainedImageCoverage.cs.md) | Documented |
| `VisualizerRetainedImagePayload.cs` | [`VisualizerRetainedImagePayload.cs.md`](VisualizerRetainedImagePayload.cs.md) | Documented |
| `VisualizerSceneSnapshot.cs` | [`VisualizerSceneSnapshot.cs.md`](VisualizerSceneSnapshot.cs.md) | Documented |
| `VisualizerSvgDocument.cs` | [`VisualizerSvgDocument.cs.md`](VisualizerSvgDocument.cs.md) | Documented |

**Automated check:** `node scripts/test_uml_coverage.cjs` discovers root-level `.cs` files, requires a same-named UML companion, and requires each source to appear in this index.

## Additional implementation surfaces — separately inventoried

The following are production implementation areas, not part of the root-contract coverage gate yet. They must receive path-preserving UML pages before the full repository-wide coverage item can be closed:

- **GPU abstraction:** `src/GPU/*.cs` — adapter/device contracts, host/device detection, buffer descriptors, frame resolution, resource planning, workload encoding.
- **Vulkan backend:** `src/GPU/Vulkan/*.cs` — adapter provider, device/buffer implementations, memory/format/queue selection, offscreen images, rendering partial.
- **Cross-package integrations:** `integrations/GuiSvg/*.cs` and `integrations/RendererAdapter/*.cs` — concrete adapters and executable proof programs. These should be documented as integration surfaces, not mistaken for root contracts.
- **Samples and proofs:** `samples/**/*.cs` — runnable demonstrations and proof harnesses; document their purpose and evidence boundary in sample documentation.
- **Tests:** `tests/**/*.cs` — executable specifications; inventory them in test documentation rather than treating them as production API UML.

## Rules

- One page per in-scope production `.cs` file; preserve the source path in the page title.
- Include a class/interface diagram, responsibilities, public contract, dependencies, and observed constraints.
- Distinguish executable behavior from architectural intent and from future work.
- Link evidence to exact source paths and tests where known; do not infer GPU output from API presence or software-renderer correctness.
- Do not close repository-wide UML coverage until GPU, Vulkan, integration, sample, and test surfaces have explicit coverage or reasoned exclusions.
