#!/usr/bin/env node
// Cross-platform Lagrange.OneBot Reverse WebSocket credential initializer
// for both Windows (`Lagrange.OneBot.exe`) and macOS (`Lagrange.OneBot`) — ZERO Docker!

import crypto from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { atomicWriteJson, readJsonSafe } from '../src/config.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
export const PROJECT_ROOT = path.resolve(__dirname, '..');

export function syncLagrangeConfig({
  projectRoot = PROJECT_ROOT,
  configPath = path.join(projectRoot, 'config.json'),
  examplePath = path.join(projectRoot, 'config.example.json'),
  lagrangeDir = path.join(projectRoot, 'lagrange'),
  signServerUrl = process.env.LAGRANGE_SIGN_URL || 'https://sign.lagrangecore.org/api/sign/30366',
  protocol = process.env.LAGRANGE_PROTOCOL || 'Linux',
  wsPortOverride = Number(process.env.QQ_BOT_REVERSE_WS_PORT) || 0,
  forceReverseWs = true,
} = {}) {
  const cfg = readJsonSafe(configPath, null) || readJsonSafe(examplePath, {});
  cfg.onebot = cfg.onebot || {};
  if (forceReverseWs || !cfg.onebot.transport) {
    cfg.onebot.transport = 'reverse-ws';
  }
  const existingRev = cfg.onebot?.reverseWs || {};
  const wsPort = wsPortOverride || Number(existingRev.port) || 3001;
  const wsHost = existingRev.host || '127.0.0.1';
  const wsPath = existingRev.path || '/onebot/v11/ws';
  const token = existingRev.accessToken || crypto.randomBytes(24).toString('hex');

  cfg.onebot.reverseWs = {
    enabled: true,
    host: wsHost,
    port: wsPort,
    path: wsPath,
    accessToken: token,
  };

  atomicWriteJson(configPath, cfg);

  const appSettingsPath = path.join(lagrangeDir, 'appsettings.json');
  const existingLagrange = readJsonSafe(appSettingsPath, null) || {};
  const lagrangeAppSettings = {
    Logging: existingLagrange.Logging || {
      LogLevel: {
        Default: 'Information',
        Microsoft: 'Warning',
      },
    },
    SignServerUrl: existingLagrange.SignServerUrl || signServerUrl,
    SignProxyUrl: existingLagrange.SignProxyUrl || '',
    MusicSignServerUrl: existingLagrange.MusicSignServerUrl || '',
    Account: {
      Uin: existingLagrange?.Account?.Uin || 0,
      Protocol: existingLagrange?.Account?.Protocol || protocol,
      AutoReconnect: true,
      GetOptimumServer: true,
    },
    Message: {
      IgnoreSelf: true,
      StringPost: false,
    },
    QrCode: {
      ConsoleCompatibilityMode: false,
    },
    Implementations: [
      {
        Type: 'ReverseWebSocket',
        Host: wsHost,
        Port: wsPort,
        Suffix: wsPath,
        ReconnectInterval: 5000,
        HeartBeatInterval: 5000,
        HeartBeatEnable: true,
        AccessToken: token,
      },
    ],
  };

  fs.mkdirSync(lagrangeDir, { recursive: true });
  atomicWriteJson(appSettingsPath, lagrangeAppSettings);

  return {
    ok: true,
    configPath,
    lagrangeDir,
    lagrangeConfigPath: appSettingsPath,
    reverseWsEndpoint: `ws://${wsHost}:${wsPort}${wsPath}`,
    signServerUrl: lagrangeAppSettings.SignServerUrl,
    protocol: lagrangeAppSettings.Account.Protocol,
  };
}

const isMain = process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url);
if (isMain) {
  const res = syncLagrangeConfig();
  console.log(JSON.stringify({
    ...res,
    note: 'AccessToken synced automatically between config.json and lagrange/appsettings.json (redacted from stdout).',
  }, null, 2));
}
