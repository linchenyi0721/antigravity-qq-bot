#!/usr/bin/env node
// Backward-compatible wrapper delegating to cross-platform scripts/init-lagrange.mjs.
import { syncLagrangeConfig } from './init-lagrange.mjs';

const res = syncLagrangeConfig();
console.log(JSON.stringify({
  ...res,
  note: 'AccessToken synced automatically between config.json and lagrange/appsettings.json (redacted from stdout).',
}, null, 2));
