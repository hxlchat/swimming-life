const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '..');
const assets = path.join(root, 'conbini-rush', 'assets');
if (fs.existsSync(assets)) {
  fs.cpSync(assets, path.join(root, 'dist', 'conbini-rush', 'assets'), { recursive: true });
}
