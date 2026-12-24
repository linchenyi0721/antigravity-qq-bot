#!/usr/bin/env node
import { loadConfig, loadOrCreateControlToken } from '../config.mjs';
import { CognitiveMemoryEngine } from '../memory/engine.mjs';
import { runHeuristicConsolidation } from '../memory/consolidator.mjs';
import { discoverSnowLumaConnection } from '../qq/snowluma-discovery.mjs';
import { QqBotGateway } from './index.mjs';

const [, , cmd = 'start', ...rest] = process.argv;

async function probeExistingGateway(host, port) {
  try {
    const res = await fetch(`http://${host}:${port}/healthz`, { signal: AbortSignal.timeout(1500) });
    if (!res.ok) return null;
    const data = await res.json();
    return data?.service === 'antigravity-qq-gateway' ? data : null;
  } catch {
    return null;
  }
}

async function main() {
  if (cmd === 'start') {
    const preCfg = loadConfig();
    const ctrlHost = preCfg.control?.host || '127.0.0.1';
    const ctrlPort = Number(preCfg.control?.port ?? 3190);
    const isSidecar = Boolean(process.env.ANTIGRAVITY_LS_ADDRESS);

    if (ctrlPort > 0) {
      const existing = await probeExistingGateway(ctrlHost, ctrlPort);
      if (existing) {
        if (isSidecar && !existing.sidecar) {
          // Official Antigravity sidecar takes over cleanly from standalone Studio bootstrap
          const tok = loadOrCreateControlToken(preCfg);
          try {
            await fetch(`http://${ctrlHost}:${ctrlPort}/api/shutdown`, {
              method: 'POST',
              headers: { 'x-qq-control-token': tok },
              signal: AbortSignal.timeout(2000),
            });
          } catch {}
          for (let i = 0; i < 15; i += 1) {
            await new Promise((r) => setTimeout(r, 200));
            if (!(await probeExistingGateway(ctrlHost, ctrlPort))) break;
          }
        }
        const stillAlive = await probeExistingGateway(ctrlHost, ctrlPort);
        if (stillAlive) {
          if (isSidecar) {
            // Stay alive passively while the primary gateway holds :3190 so restart_policy=always never loops
            while (await probeExistingGateway(ctrlHost, ctrlPort)) {
              await new Promise((r) => setTimeout(r, 5000));
            }
          } else {
            console.error(`[qq-gateway] Already running on http://${ctrlHost}:${ctrlPort} (pid=${stillAlive.pid || 'unknown'}).`);
            process.exit(0);
          }
        }
      }
    }

    const gw = new QqBotGateway();
    const shutdown = async () => {
      await gw.stop();
      process.exit(0);
    };
    process.on('SIGINT', shutdown);
    process.on('SIGTERM', shutdown);
    await gw.start();
    return;
  }

  const cfg = loadConfig();

  if (cmd === 'status') {
    const mem = new CognitiveMemoryEngine(cfg._meta.dbPath, { budgets: cfg.memory.coreBudgets });
    const sl = await discoverSnowLumaConnection(cfg.snowluma, { timeoutMs: 3000 });
    const chatKey = rest[0] || (cfg.allow.groups[0] ? `group:${cfg.allow.groups[0]}` : null);
    console.log(JSON.stringify({
      configPath: cfg._meta.configPath,
      dbPath: cfg._meta.dbPath,
      personaPath: cfg._meta.personaPath,
      runtimeMode: cfg.runtime.mode,
      snowluma: { ok: sl.ok, httpUrl: sl.httpUrl, wsUrl: sl.wsUrl, self: sl.self || null, error: sl.error || null },
      memory: mem.getStats(chatKey),
    }, null, 2));
    mem.close();
    return;
  }

  if (cmd === 'recall') {
    const chatKey = rest[0] || (cfg.allow.groups[0] ? `group:${cfg.allow.groups[0]}` : 'group:123456789');
    const query = rest.slice(1).join(' ');
    const mem = new CognitiveMemoryEngine(cfg._meta.dbPath, { budgets: cfg.memory.coreBudgets });
    console.log(JSON.stringify(mem.recall({ chatKey, query, includeRawMessages: true, limit: 8 }), null, 2));
    mem.close();
    return;
  }

  if (cmd === 'consolidate') {
    const chatKey = rest[0] || (cfg.allow.groups[0] ? `group:${cfg.allow.groups[0]}` : 'group:123456789');
    const mem = new CognitiveMemoryEngine(cfg._meta.dbPath, { budgets: cfg.memory.coreBudgets });
    const res = runHeuristicConsolidation(mem, chatKey);
    console.log(JSON.stringify(res, null, 2));
    mem.close();
    return;
  }

  console.error('Usage: node src/gateway/cli.mjs <start|status|recall|consolidate>');
  process.exit(1);
}

main().catch((err) => {
  console.error(err?.stack || err);
  process.exit(1);
});
