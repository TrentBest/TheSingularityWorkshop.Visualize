// Enforces path-preserving UML companions for core, GPU/Vulkan, and integration adapter sources.
// Proof programs, samples, and tests remain separately inventoried in docs/UML/README.md.
const fs = require("node:fs");
const path = require("node:path");

const root = process.cwd();
function walk(directory) {
  if (!fs.existsSync(directory)) return [];
  return fs.readdirSync(directory, { withFileTypes: true }).flatMap(entry => {
    const full = path.join(directory, entry.name);
    return entry.isDirectory() ? walk(full) : (entry.isFile() && entry.name.endsWith(".cs") ? [full] : []);
  });
}

const rootSources = fs.readdirSync(root, { withFileTypes: true })
  .filter(entry => entry.isFile() && entry.name.endsWith(".cs"))
  .map(entry => ({ source: entry.name, page: path.join("docs", "UML", entry.name + ".md") }));
const gpuSources = walk(path.join(root, "src", "GPU")).map(full => {
  const relative = path.relative(path.join(root, "src", "GPU"), full);
  return {
    source: path.join("src", "GPU", relative).split(path.sep).join("/"),
    page: path.join("docs", "UML", "GPU", relative + ".md")
  };
});
const integrationSources = ["GuiSvg", "RendererAdapter"].flatMap(folder => {
  const directory = path.join(root, "integrations", folder);
  if (!fs.existsSync(directory)) return [];
  return fs.readdirSync(directory, { withFileTypes: true })
    .filter(entry => entry.isFile() && entry.name.endsWith(".cs"))
    .map(entry => {
      const source = path.join("integrations", folder, entry.name).split(path.sep).join("/");
      return {
        source,
        page: path.join("docs", "UML", "integrations", folder, entry.name + ".md")
      };
    });
});
const sources = [...rootSources, ...gpuSources, ...integrationSources].sort((a, b) => a.source.localeCompare(b.source));
const missing = sources.filter(item => !fs.existsSync(path.join(root, item.page)));
if (missing.length) {
  console.error("Missing production UML pages:", missing.map(item => item.source + " -> " + item.page).join("\n"));
  process.exit(1);
}
const index = fs.readFileSync(path.join(root, "docs", "UML", "README.md"), "utf8");
const unindexed = sources.filter(item => !index.includes("`" + item.source + "`"));
if (unindexed.length) {
  console.error("Production sources absent from UML index:", unindexed.map(item => item.source).join(", "));
  process.exit(1);
}
console.log(`UML coverage passed: ${rootSources.length} root contracts, ${gpuSources.length} GPU/Vulkan production files, and ${integrationSources.length} integration adapter files have indexed, path-preserving companion pages.`);
