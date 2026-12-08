// Enforces one source-backed UML companion for every root-level production C# file.
// GPU implementation and integration/sample/test surfaces are inventoried separately in docs/UML/README.md.
const fs = require("node:fs");
const path = require("node:path");

const root = process.cwd();
const sourceFiles = fs.readdirSync(root, { withFileTypes: true })
  .filter(entry => entry.isFile() && entry.name.endsWith(".cs"))
  .map(entry => entry.name)
  .sort();
const missing = sourceFiles.filter(file =>
  !fs.existsSync(path.join(root, "docs", "UML", file + ".md")));
if (missing.length) {
  console.error("Missing root production UML pages:", missing.join(", "));
  process.exit(1);
}
const index = fs.readFileSync(path.join(root, "docs", "UML", "README.md"), "utf8");
const unindexed = sourceFiles.filter(file => !index.includes("`" + file + "`"));
if (unindexed.length) {
  console.error("Root production sources absent from UML index:", unindexed.join(", "));
  process.exit(1);
}
console.log(`UML coverage passed: ${sourceFiles.length} root-level production C# files have indexed companion pages.`);
