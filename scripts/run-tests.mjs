#!/usr/bin/env node
// Cross-platform test runner (eliminates cmd.exe unexpanded wildcard issues on Windows).

import { spawnSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const PROJECT_ROOT = path.resolve(__dirname, '..');

const dirs = [
  path.join(PROJECT_ROOT, 'tests'),
  path.join(PROJECT_ROOT, 'plugins', 'computer-use', 'server'),
];

const testFiles = [];
for (const d of dirs) {
  if (!fs.existsSync(d)) continue;
  for (const name of fs.readdirSync(d).sort()) {
    if (name.endsWith('.test.mjs')) {
      testFiles.push(path.join(d, name));
    }
  }
}

const res = spawnSync(process.execPath, ['--test', ...testFiles], {
  cwd: PROJECT_ROOT,
  stdio: 'inherit',
});
process.exit(res.status ?? 1);
