(() => {
  const definitions = {
    primitive: {number:"01",name:"Primitive Lab",mode:"BROWSER SVG",path:"samples/PrimitiveGallery/index.html",title:"Interactive SVG primitive experiment",label:"LIVE EXPERIMENT / PRIMITIVE GALLERY",hint:"Adjust primitive type, count, spread, and colour inside the experiment.",profile:"Browser-side SVG",description:"A direct-manipulation JavaScript experiment. Data changes rebuild SVG elements in the visitor's browser.",executor:"Browser / JavaScript",output:"SVG DOM",hardware:"None"},
    array: {number:"02",name:"Array-first workload",mode:"BROWSER WEBGPU",path:"samples/ArrayFirstWorkload/WebGpuRunner/",title:"Array-first browser WebGPU workload",label:"LIVE EXPERIMENT / ARRAY-FIRST WORKLOAD",hint:"Inspect packed instance data and the browser WebGPU execution path.",profile:"Browser WebGPU",description:"The visitor's browser submits WebGPU work. Actual adapter availability and device behavior belong to the visitor's environment.",executor:"Browser / WebGPU",output:"GPU command stream",hardware:"Visitor device, if supported"},
    soldier: {number:"03",name:"Soldier Field",mode:"BROWSER WEBGPU",path:"samples/SoldierField/WebGpuRunner/",title:"Soldier Field browser WebGPU experiment",label:"LIVE EXPERIMENT / SOLDIER FIELD",hint:"Explore procedural geometry and the current browser-side horizon demonstration.",profile:"Browser WebGPU",description:"Procedural soldier geometry is submitted through the browser WebGPU runner. The sample's refresh cadence is not yet Renderer policy.",executor:"Browser / WebGPU",output:"Procedural geometry",hardware:"Visitor device, if supported"},
    starbase: {number:"04",name:"Starbase 01",mode:"BROWSER WEBGPU",path:"samples/Starbase01/WebGpuRunner/",title:"Starbase 01 orbital survey",label:"LIVE EXPERIMENT / STARBASE 01",hint:"Survey the procedural orbital station and its deterministic orbit-to-hangar camera approach.",profile:"Browser WebGPU",description:"A browser-side procedural geometry and camera demonstration. It is not a live player handoff or a simulated planetary system.",executor:"Browser / WebGPU",output:"Procedural station scene",hardware:"Visitor device, if supported"},
    fighter: {number:"05",name:"Fighter Space Trial",mode:"VISUALIZE / WEBGPU",path:"samples/ShipBuilderSpaceTrial/",title:"ShipBuilder fighter space trial",label:"LIVE EXPERIMENT / FIGHTER SPACE TRIAL",hint:"Load the bundled proof replay or a full Physics-backed ShipBuilder replay; switch between exterior chase and cockpit observer views.",profile:"Visualize browser runtime",description:"Authored fighter and orbital-station blockout geometry driven by recorded ShipBuilder Physics states. A bundled proof frame loads instantly; upload the full replay for playback. No browser-side flight solver is used.",executor:"Visualize / WebGPU",output:"Pinned flight replay",hardware:"Visitor device with WebGPU"},
    prospecting: {number:"06",name:"Asteroid Prospecting",mode:"VISUALIZE / WEBGPU",path:"samples/AsteroidProspecting/",title:"ShipBuilder asteroid prospecting",label:"LIVE EXPERIMENT / ASTEROID PROSPECTING",hint:"Acquire targets in a seeded field and inspect explicitly labeled Physics observation evidence.",profile:"Visualize browser runtime",description:"A bounded asteroid field with explicit target selection and a synthetic observation fixture. Geometry is authored blockout; no composition is inferred.",executor:"Visualize / WebGPU",output:"Targeted field + evidence",hardware:"Visitor device with WebGPU"},
    lighting: {number:"07",name:"Surface Normals & Light",mode:"BROWSER EXPERIMENT",path:"samples/NormalLightingLab/",title:"Surface normals and lighting experiment",label:"LIVE EXPERIMENT / NORMALS & LIGHT",hint:"Change surface orientation and illumination inputs to inspect the resulting response.",profile:"Browser lighting study",description:"A browser experiment exploring surface orientation and illumination. It is not a benchmark of the native rendering backend.",executor:"Browser / JavaScript",output:"Browser-rendered scene",hardware:"None asserted"}
  };
  const buttons = [...document.querySelectorAll("[data-lab-select]")];
  const frame = document.querySelector("#lab-frame");
  const title = document.querySelector("#experiment-title");
  const description = document.querySelector("#experiment-description");
  const index = document.querySelector("#experiment-index");
  const tag = document.querySelector("#execution-tag");
  const open = document.querySelector("#open-experiment");
  const label = document.querySelector("#viewport-label");
  const hint = document.querySelector("#experiment-hint");
  const profile = document.querySelector("#profile-title");
  const profileDescription = document.querySelector("#profile-description");
  const executor = document.querySelector("#profile-executor");
  const output = document.querySelector("#profile-output");
  const hardware = document.querySelector("#profile-hardware");
  if (!buttons.length || !frame || !title || !description || !index || !tag || !open || !label || !hint || !profile || !profileDescription || !executor || !output || !hardware) return;
  function select(key) {
    const item = definitions[key];
    if (!item) return;
    buttons.forEach(button => {
      const active = button.dataset.labSelect === key;
      button.classList.toggle("active", active);
      button.setAttribute("aria-pressed", String(active));
    });
    frame.src = item.path;
    frame.title = item.title;
    title.textContent = item.name;
    description.textContent = item.description;
    index.textContent = "EXPERIMENT " + item.number + " / 07";
    tag.textContent = item.mode;
    open.href = item.path;
    label.textContent = item.label;
    hint.textContent = item.hint;
    profile.textContent = item.profile;
    profileDescription.textContent = item.description;
    executor.textContent = item.executor;
    output.textContent = item.output;
    hardware.textContent = item.hardware;
  }
  buttons.forEach(button => button.addEventListener("click", () => select(button.dataset.labSelect)));
  select("primitive");
  document.documentElement.dataset.visualizeConsole = "ready";
})();