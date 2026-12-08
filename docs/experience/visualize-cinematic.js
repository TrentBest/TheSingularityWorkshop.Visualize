(() => {
  const arrival = document.querySelector("[data-visualize-arrival]");
  if (!arrival) return;

  const progress = arrival.querySelector("[data-arrival-progress]");
  const heading = arrival.querySelector("[data-arrival-title]");
  const caption = arrival.querySelector("[data-arrival-caption]");
  const evidence = arrival.querySelector("[data-arrival-evidence]");
  const next = arrival.querySelector("[data-arrival-next]");
  const skip = arrival.querySelector("[data-arrival-skip]");
  const replay = document.querySelector("[data-arrival-replay]");
  const primitiveLab = document.querySelector("#primitive-lab");

  if (!progress || !heading || !caption || !evidence || !next || !skip || !replay) return;

  const beats = [
    {
      label: "01 / 05 · ARRIVAL",
      title: "Make the invisible work visible.",
      caption: "Welcome to Visualize, the Workshop's Visualization Laboratory. This is where selected presentation work becomes an inspectable frame—not where the world decides what it means."
    },
    {
      label: "02 / 05 · PURPOSE",
      title: "Turn structured work into a picture.",
      caption: "Visualize executes presentation data: geometry, materials, instance records, and draw commands become output a host can present. Domain meaning and the decision about what work matters remain upstream."
    },
    {
      label: "03 / 05 · COMPOSITION",
      title: "One frame. Distinct execution paths.",
      caption: "Renderer owns observer-relative selection and the resolved draw workload. Visualize adapts and executes it. CPU/SVG, browser WebGPU, and native Vulkan are separate paths with different hosts and evidence—not interchangeable claims."
    },
    {
      label: "04 / 05 · PROOF",
      title: "A pixel is an observation.",
      caption: "On Mesa llvmpipe software Vulkan, indexed instancing and order-independent depth occlusion are pixel-verified. A same-queue compute shader also writes an instance record that the following graphics draw consumes from that same buffer; readback verifies the resulting magenta pixel. Inspect the repository's Build and test workflow for the exact-head run and job evidence. This is software-Vulkan correctness evidence—not physical-GPU performance, AnyApp presentation, or a live Renderer-driven Vulkan scene.",
      evidence: true
    },
    {
      label: "05 / 05 · HANDOFF",
      title: "Take the first instrument.",
      caption: "Enter Primitive Lab and change the work yourself. This first interaction is a browser JavaScript/SVG experiment; it does not execute the C# Visualize backend and its local timing is not a GPU benchmark."
    }
  ];

  let index = 0;
  const reducedMotion = () => window.matchMedia("(prefers-reduced-motion: reduce)").matches;

  function showBeat() {
    const beat = beats[index];
    arrival.dataset.beat = String(index + 1);
    progress.textContent = beat.label;
    heading.textContent = beat.title;
    caption.textContent = beat.caption;
    evidence.hidden = !beat.evidence;
    next.textContent = index === beats.length - 1 ? "Enter Primitive Lab" : "Continue the story";
    arrival.classList.remove("is-transitioning");
    if (!reducedMotion()) {
      void arrival.offsetWidth;
      arrival.classList.add("is-transitioning");
    }
  }

  function enterLab() {
    arrival.hidden = true;
    document.body.classList.remove("visualize-arrival-active");
    replay.hidden = false;
    if (primitiveLab) {
      primitiveLab.scrollIntoView({ behavior: reducedMotion() ? "auto" : "smooth", block: "start" });
      primitiveLab.focus({ preventScroll: true });
    }
  }

  function replayArrival() {
    index = 0;
    arrival.hidden = false;
    document.body.classList.add("visualize-arrival-active");
    replay.hidden = true;
    showBeat();
    next.focus();
  }

  next.addEventListener("click", () => {
    if (index === beats.length - 1) enterLab();
    else {
      index += 1;
      showBeat();
    }
  });
  skip.addEventListener("click", enterLab);
  replay.addEventListener("click", replayArrival);
  arrival.addEventListener("keydown", event => {
    if (event.key === "Escape") {
      event.preventDefault();
      enterLab();
      return;
    }

    if (event.key !== "Tab") return;
    const focusable = [...arrival.querySelectorAll(
      'a[href]:not([hidden]), button:not([disabled]):not([hidden])'
    )].filter(element => element.getClientRects().length > 0);
    if (focusable.length === 0) {
      event.preventDefault();
      next.focus();
      return;
    }

    const first = focusable[0];
    const last = focusable[focusable.length - 1];
    if (event.shiftKey && document.activeElement === first) {
      event.preventDefault();
      last.focus();
    } else if (!event.shiftKey && document.activeElement === last) {
      event.preventDefault();
      first.focus();
    }
  });

  arrival.hidden = false;
  document.body.classList.add("visualize-arrival-active");
  showBeat();
  next.focus();
})();
