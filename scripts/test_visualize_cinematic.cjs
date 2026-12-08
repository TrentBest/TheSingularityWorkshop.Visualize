const assert = require("node:assert/strict");
const fs = require("node:fs");
const vm = require("node:vm");

let prefersReducedMotion = false;
let activeElement = null;
const classNames = new Set();
const nodes = {
  progress: { textContent: "" },
  heading: { textContent: "" },
  caption: { textContent: "" },
  evidence: { hidden: true, focused: false, focus() { this.focused = true; activeElement = this; }, getClientRects() { return this.hidden ? [] : [{}]; } },
  next: { textContent: "", hidden: false, focused: false, listeners: {}, addEventListener(name, callback) { this.listeners[name] = callback; }, focus() { this.focused = true; activeElement = this; }, getClientRects() { return this.hidden ? [] : [{}]; } },
  skip: { hidden: false, focused: false, listeners: {}, addEventListener(name, callback) { this.listeners[name] = callback; }, focus() { this.focused = true; activeElement = this; }, getClientRects() { return this.hidden ? [] : [{}]; } }
};
const arrival = {
  hidden: true,
  dataset: {},
  listeners: {},
  classList: {
    add(name) { classNames.add(name); },
    remove(name) { classNames.delete(name); }
  },
  querySelector(selector) {
    const map = {
      "[data-arrival-progress]": nodes.progress,
      "[data-arrival-title]": nodes.heading,
      "[data-arrival-caption]": nodes.caption,
      "[data-arrival-evidence]": nodes.evidence,
      "[data-arrival-next]": nodes.next,
      "[data-arrival-skip]": nodes.skip
    };
    assert.ok(map[selector], "unexpected arrival selector: " + selector);
    return map[selector];
  },
  querySelectorAll(selector) {
    assert.equal(selector, 'a[href]:not([hidden]), button:not([disabled]):not([hidden])');
    return [nodes.evidence, nodes.next, nodes.skip];
  },
  addEventListener(name, callback) { this.listeners[name] = callback; }
};
const replay = { hidden: true, listeners: {}, addEventListener(name, callback) { this.listeners[name] = callback; } };
const primitiveLab = {
  scrolled: false,
  focused: false,
  scrollIntoView() { this.scrolled = true; },
  focus() { this.focused = true; }
};
const document = {
  body: { classList: { add(name) { classNames.add(name); }, remove(name) { classNames.delete(name); } } },
  get activeElement() { return activeElement; },
  querySelector(selector) {
    if (selector === "[data-visualize-arrival]") return arrival;
    if (selector === "[data-arrival-replay]") return replay;
    if (selector === "#primitive-lab") return primitiveLab;
    assert.fail("unexpected document selector: " + selector);
  }
};
const window = { matchMedia() { return { matches: prefersReducedMotion }; } };
const source = fs.readFileSync("docs/experience/visualize-cinematic.js", "utf8");
const landingPage = fs.readFileSync("index.html", "utf8");
assert.match(landingPage, /data-arrival-evidence href="https:\/\/github\.com\/TrentBest\/TheSingularityWorkshop\.Visualize\/actions\/workflows\/build\.yml"/, "proof beat must link to the maintained Build and test workflow rather than a stale run ID");
vm.runInNewContext(source, { document, window }, { filename: "visualize-cinematic.js" });

assert.equal(arrival.hidden, false, "cinematic should be the first arrival surface");
assert.equal(arrival.dataset.beat, "1");
assert.match(nodes.progress.textContent, /01 \/ 05/);
assert.match(nodes.heading.textContent, /invisible work visible/);
assert.ok(classNames.has("visualize-arrival-active"), "arrival should suppress background scrolling");


arrival.listeners.keydown({ key: "Tab", shiftKey: true, preventDefault() { this.prevented = true; } });
assert.equal(activeElement, nodes.skip, "Shift+Tab from the first control should wrap to the last control");
arrival.listeners.keydown({ key: "Tab", shiftKey: false, preventDefault() { this.prevented = true; } });
assert.equal(activeElement, nodes.next, "Tab from the last control should wrap to the first control");

for (let beat = 2; beat <= 5; beat += 1) {
  nodes.next.listeners.click();
  assert.equal(arrival.dataset.beat, String(beat));
  assert.ok(nodes.caption.textContent.length > 70, "each beat must carry a complete caption");
  assert.equal(nodes.evidence.hidden, beat !== 4, "source evidence link should appear only on the proof beat");
  if (beat === 4) {
    assert.match(nodes.caption.textContent, /same-queue compute shader.*same buffer.*magenta pixel/i, "proof beat must describe the current compute-to-render result");
    nodes.skip.focus();
    arrival.listeners.keydown({ key: "Tab", shiftKey: false, preventDefault() { this.prevented = true; } });
    assert.equal(activeElement, nodes.evidence, "the proof link should join the focus order on the proof beat");
    arrival.listeners.keydown({ key: "Tab", shiftKey: true, preventDefault() { this.prevented = true; } });
    assert.equal(activeElement, nodes.skip, "reverse tabbing from the proof link should wrap to the last control");
    nodes.next.focus();
  }
}
assert.match(nodes.next.textContent, /Enter Primitive Lab/);
nodes.next.listeners.click();
assert.equal(arrival.hidden, true, "final beat should enter the lab");
assert.ok(!classNames.has("visualize-arrival-active"), "entry should restore page scrolling");
assert.equal(replay.hidden, false, "replay should be available after entry");
assert.equal(primitiveLab.scrolled, true, "handoff should scroll to the actual Primitive Lab");
assert.equal(primitiveLab.focused, true, "handoff should focus the Primitive Lab");

replay.listeners.click();
assert.equal(arrival.hidden, false, "replay should restore the cinematic");
assert.equal(replay.hidden, true, "replay button should hide during the cinematic");
assert.equal(arrival.dataset.beat, "1");
assert.ok(nodes.next.focused, "replay should focus the next control");
assert.equal(activeElement, nodes.next, "the next control should own focus after replay");

prefersReducedMotion = true;
nodes.next.listeners.click();
assert.ok(!classNames.has("is-transitioning"), "reduced-motion preference must suppress scene transitions");

arrival.listeners.keydown({ key: "Escape", target: arrival, preventDefault() { this.prevented = true; } });
assert.equal(arrival.hidden, true, "Escape should skip to the lab");
assert.equal(replay.hidden, false);

replay.listeners.click();
nodes.skip.listeners.click();
assert.equal(arrival.hidden, true, "Skip / Explore now should enter immediately");
assert.equal(replay.hidden, false, "skip should preserve replay access");

console.log("PASS: Visualize cinematic beats, evidence link, skip, replay, reduced motion, keyboard escape, and Primitive Lab handoff.");


// Exercise the experiment selector and its explicit execution/evidence boundaries.
require("./test_visualize_lab_console.cjs");
