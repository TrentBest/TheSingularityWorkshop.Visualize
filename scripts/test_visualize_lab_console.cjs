const assert = require("node:assert/strict");
const fs = require("node:fs");
const vm = require("node:vm");

function node(dataset = {}) {
  return {
    dataset, attributes:{}, listeners:{}, classList:{values:new Set(),toggle(name,on){on?this.values.add(name):this.values.delete(name);}},
    addEventListener(name,callback){this.listeners[name]=callback;},
    setAttribute(name,value){this.attributes[name]=value;},
    getAttribute(name){return this.attributes[name];}
  };
}
const keys=["primitive","array","soldier","starbase","fighter","lighting"];
const buttons=keys.map(key=>node({labSelect:key}));
const frame=node(), title=node(), description=node(), index=node(), tag=node(), open=node(), label=node(), hint=node(), profile=node(), profileDescription=node(), executor=node(), output=node(), hardware=node();
const map={"#lab-frame":frame,"#experiment-title":title,"#experiment-description":description,"#experiment-index":index,"#execution-tag":tag,"#open-experiment":open,"#viewport-label":label,"#experiment-hint":hint,"#profile-title":profile,"#profile-description":profileDescription,"#profile-executor":executor,"#profile-output":output,"#profile-hardware":hardware};
const document={documentElement:{dataset:{}},querySelectorAll(selector){assert.equal(selector,"[data-lab-select]");return buttons;},querySelector(selector){assert.ok(map[selector],selector);return map[selector];}};
const source=fs.readFileSync("docs/experience/visualize-lab-console.js","utf8");
const html=fs.readFileSync("index.html","utf8");
const consoleSource=source;
assert.match(html,/id="lab-frame"/);
assert.match(html,/data-lab-select="primitive"/);
assert.match(html,/data-lab-select="fighter"/);
assert.match(consoleSource,/samples\/ShipBuilderSpaceTrial\//, "the fighter destination belongs to the instrument registry, not the static landing markup");
assert.match(html,/data-arrival-evidence href="https:\/\/github\.com\/TrentBest\/TheSingularityWorkshop\.Visualize\/actions\/workflows\/build\.yml"/, "the proof instrument must link to the maintained Build and test workflow, not a transient run ID");
vm.runInNewContext(source,{document});
assert.equal(document.documentElement.dataset.visualizeConsole,"ready");
assert.equal(frame.src,"samples/PrimitiveGallery/index.html");
assert.equal(tag.textContent,"BROWSER SVG");
assert.equal(hardware.textContent,"None");
const expected={
 array:["samples/ArrayFirstWorkload/WebGpuRunner/","BROWSER WEBGPU","Visitor device, if supported"],
 fighter:["samples/ShipBuilderSpaceTrial/","VISUALIZE / WEBGPU","Visitor device with WebGPU"],
 soldier:["samples/SoldierField/WebGpuRunner/","BROWSER WEBGPU","Visitor device, if supported"],
 starbase:["samples/Starbase01/WebGpuRunner/","BROWSER WEBGPU","Visitor device, if supported"],
 lighting:["samples/NormalLightingLab/","BROWSER EXPERIMENT","None asserted"]
};
for(const [key,values] of Object.entries(expected)){
 buttons[keys.indexOf(key)].listeners.click();
 assert.equal(frame.src,values[0],key+" iframe source");
 assert.equal(open.href,values[0],key+" standalone destination");
 assert.equal(tag.textContent,values[1],key+" execution label");
 assert.equal(hardware.textContent,values[2],key+" hardware boundary");
 assert.equal(buttons[keys.indexOf(key)].attributes["aria-pressed"],"true",key+" selected state");
 assert.ok(title.textContent.length>2);
 assert.ok(profileDescription.textContent.length>20);
}
assert.equal(buttons[0].attributes["aria-pressed"],"false");
console.log("PASS: Visualize console experiment routing, active state, standalone links, execution labels, and evidence boundaries.");
