import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
export const PROJECT_ROOT = path.resolve(__dirname, '..');

export const DEFAULT_CONFIG = Object.freeze({
  ownerQQ: '',
  allow: { groups: [], speakGroups: null, private: [] },
  deny: { groups: [], private: [], users: [] },
  allowAllWhenEmpty: false,
  botNames: [],
  onebot: {
    // 'auto' => macOS/Linux defaults to reverse-ws (Lagrange.OneBot / NapCat),
    //           Windows defaults to forward-ws if snowlumaHomeDir is set, else reverse-ws.
    transport: 'auto',
    reverseWs: {
      enabled: true,
      host: '127.0.0.1',
      port: 3001,
      path: '/onebot/v11/ws',
      accessToken: '',
    },
    forward: {
      httpUrl: 'http://127.0.0.1:3000',
      wsUrl: 'ws://127.0.0.1:3001',
      httpToken: '',
      wsToken: '',
    },
    snowlumaHomeDir: '',
    autoDiscoverSnowLuma: true,
    nativeNtqq: {
      enabled: true,
      controlHost: '127.0.0.1',
      controlPort: 3191,
    },
  },
  // Legacy snowluma block preserved for backward compatibility
  snowluma: {
    homeDir: '',
    httpUrl: 'http://127.0.0.1:3000',
    wsUrl: 'ws://127.0.0.1:3001',
    httpToken: '',
    wsToken: '',
    autoDiscover: true,
  },
  control: {
    host: '127.0.0.1',
    port: 3190,
    token: '',
  },
  runtime: {
    mode: 'antigravity',
    model: 'gemini-helium-low',
    // Distribute owner-only. Opt in to all explicitly allowed chats locally.
    tasks: { access: 'owner', maxPerHour: 24, timeoutMs: 90_000 },
    modelPinned: false,
    consolidatorModel: 'gemini-helium-medium',
    allowWebSearch: true,
    allowBrowser: true,
    allowComputerUse: false,
    computerUseAllowOwnerGroupAt: true,
    // Preserve owner-only, read-only access to explicitly allowed DMs.
    // False keeps every DM separate, including the owner's.
    ownerReadOtherDms: true,
    keepDisplayAwake: false,
    responderProfile: 'qq-responder',
    consolidatorProfile: 'qq-consolidator',
    fallbackWithoutProfile: true,
    maxEpisodeTurns: 6,
    episodeIdleMs: 270_000,
    turnTimeoutMs: 210_000,
    archiveRetiredEpisodes: true,
    directLlm: {
      provider: 'openai-compatible',
      baseUrl: '',
      apiKeyEnv: 'QQ_BOT_LLM_API_KEY',
      model: '',
      consolidatorModel: '',
      maxTokens: 1024,
    },
  },
  social: {
    personaDrivenEngagement: true,
    debounceNormalMs: 1400,
    debouncePrivateMs: null,
    debounceShortMs: null,
    debounceUnfinishedMs: 5500,
    debounceMaxWaitMs: 18000,
    activeWindowMs: 300_000,
    activeReplyProbability: 0.85,
    ambientReplyProbability: 0.38,
    chatterCooldownMs: 45_000,
    proactiveEnabled: true,
    proactiveIdleMinutes: 45,
    proactiveCooldownMinutes: 90,
    proactiveMaxPerDay: 4,
    proactiveQuietHours: [1, 8],
    triggers: {
      atMention: true,
      replyToBot: true,
      nameMention: true,
      question: true,
      poke: true,
      keywords: [],
    },
    rateLimit: {
      maxWakesPerHour: 240,
      maxSendsPerMinute: 32,
      maxSendsPerHour: 480,
      minWakeIntervalMs: 2000,
    },
  },
  memory: {
    dbPath: 'data/memory.db',
    workingWindowMessages: 14,
    workingWindowMaxChars: 2200,
    coreBudgets: {
      groupCoreChars: 1200,
      workingNotesChars: 500,
      speakerCardChars: 240,
      speakerCardsTotalChars: 1000,
      autoRecallMaxItems: 4,
      autoRecallMaxChars: 600,
    },
    consolidation: {
      enabled: true,
      useLlm: true,
      minNewMessages: 16,
      activeQuietMs: 90_000,
      forceMaxPending: 80,
      idleTriggerMs: 8 * 60 * 1000,
      maxBatchMessages: 40,
      checkIntervalMs: 60_000,
    },
    embedding: {
      provider: 'local-ngram',
      endpoint: '',
      apiKeyEnv: '',
      model: '',
    },
  },
  tts: {
    enabled: true,
    // 'on-demand': only send QQ voice bar when a user explicitly asks for voice/speaking/singing;
    // 'auto': allow occasional spontaneous short voice replies in addition to explicit requests.
    triggerMode: 'on-demand',
    // 'edge-neural' (0-key Microsoft Neural Girl Voice) | 'gpt-sovits' (Chihaya Anon voice cloning) | 'openai-tts' | 'windows-sapi'
    provider: 'edge-neural',
    edgeVoice: 'zh-CN-XiaoyiNeural',
    rate: '+4%',
    pitch: '+5Hz',
    fallbackToEdge: true,
    gptSovits: {
      endpoint: 'http://127.0.0.1:9880',
      refAudioPath: '',
      promptText: '',
      promptLang: 'zh',
      textLang: 'zh',
    },
    openaiTts: {
      endpoint: '',
      apiKeyEnv: 'QQ_BOT_TTS_API_KEY',
      model: 'gpt-4o-mini-tts',
      voice: 'alloy',
    },
  },
  stickers: {
    enabled: true,
    // 是否允许发送 QQ 自带系统小黄豆表情（如 [表情:斜眼笑]、[表情:汪汪]；关闭后仅剥离出站小黄豆，不影响接收识别与动画表情包）
    allowSystemFaces: true,
    // AI 自动审图偷表情包（群聊/私聊出现好玩的动画表情时自动识图筛查打标签入库）
    autoCollect: true,
    minSeenToCollect: 1,
    // 平时聊天发表情包的积极度概率 (0 ~ 1)
    replyProbability: 0.28,
    // 同一会话发表情包的冷却秒数（防连环刷图）
    cooldownSec: 45,
    // 'mixed': 图文混发 + 偶尔单甩纯表情包 | 'pure_only': 仅单甩纯表情包 | 'with_text': 仅配在文字回复后发送
    sendMode: 'mixed',
    maxLibrarySize: 200,
  },
  personaPath: 'persona.md',
});

function isPlainObject(v) {
  return v !== null && typeof v === 'object' && !Array.isArray(v);
}

export function deepMerge(base, override) {
  if (!isPlainObject(base)) return override === undefined ? base : structuredClone(override);
  const out = structuredClone(base);
  if (!isPlainObject(override)) return out;
  for (const [k, v] of Object.entries(override)) {
    if (v === undefined) continue;
    if (isPlainObject(v) && isPlainObject(out[k])) {
      out[k] = deepMerge(out[k], v);
    } else {
      out[k] = structuredClone(v);
    }
  }
  return out;
}

export function stripBom(text) {
  return text.charCodeAt(0) === 0xfeff ? text.slice(1) : text;
}

export function readJsonSafe(filePath, fallback = null) {
  try {
    const raw = stripBom(fs.readFileSync(filePath, 'utf8'));
    return JSON.parse(raw);
  } catch {
    return fallback;
  }
}

export function atomicWriteFile(filePath, content, { mode } = {}) {
  fs.mkdirSync(path.dirname(filePath), { recursive: true });
  const tmp = `${filePath}.${process.pid}.${crypto.randomBytes(6).toString('hex')}.tmp`;
  try {
    fs.writeFileSync(tmp, content, mode ? { encoding: 'utf8', mode } : 'utf8');
    fs.renameSync(tmp, filePath);
  } catch (err) {
    try { fs.unlinkSync(tmp); } catch {}
    throw err;
  }
}

export function atomicWriteJson(filePath, obj) {
  atomicWriteFile(filePath, JSON.stringify(obj, null, 2) + '\n', { mode: 0o600 });
}

export function resolveConfigPath(explicitPath = null) {
  if (explicitPath) return path.resolve(explicitPath);
  if (process.env.QQ_BOT_CONFIG) return path.resolve(process.env.QQ_BOT_CONFIG);
  return path.join(PROJECT_ROOT, 'config.json');
}

export function resolveOneBotTransport(config, platform = process.platform) {
  const mode = String(config?.onebot?.transport || 'auto').toLowerCase();
  if (mode === 'reverse-ws' || mode === 'forward-ws' || mode === 'both') return mode;
  // Auto mode: macOS/Linux prefer native reverse-ws (Lagrange.OneBot / NapCat);
  // Windows prefers forward-ws when SnowLuma homeDir is configured.
  const hasSnowLuma = Boolean(config?.onebot?.snowlumaHomeDir || config?.snowluma?.homeDir);
  if (platform === 'win32' && hasSnowLuma) return 'forward-ws';
  return 'reverse-ws';
}

export function loadConfig(explicitPath = null) {
  const configPath = resolveConfigPath(explicitPath);
  const userCfg = readJsonSafe(configPath, {});
  const merged = deepMerge(DEFAULT_CONFIG, isPlainObject(userCfg) ? userCfg : {});

  // Keep legacy `snowluma` and unified `onebot` blocks synchronized
  if (merged.snowluma?.homeDir && !merged.onebot.snowlumaHomeDir) {
    merged.onebot.snowlumaHomeDir = merged.snowluma.homeDir;
  }
  if (merged.onebot.snowlumaHomeDir && !merged.snowluma.homeDir) {
    merged.snowluma.homeDir = merged.onebot.snowlumaHomeDir;
  }
  if (merged.snowluma?.httpUrl && merged.onebot.forward.httpUrl === DEFAULT_CONFIG.onebot.forward.httpUrl) {
    merged.onebot.forward.httpUrl = merged.snowluma.httpUrl;
  }
  if (merged.snowluma?.wsUrl && merged.onebot.forward.wsUrl === DEFAULT_CONFIG.onebot.forward.wsUrl) {
    merged.onebot.forward.wsUrl = merged.snowluma.wsUrl;
  }

  // Environment overrides (used by Antigravity sidecar arguments; skipped once user saves via Studio UI)
  const cleanEnvIds = (raw) => String(raw || '')
    .split(/[,;\s]+/)
    .map((s) => s.trim())
    .filter((s) => Boolean(s) && s !== '0' && s.toLowerCase() !== 'none');

  if (merged.allowPinned !== true) {
    const envOwner = String(process.env.QQ_BOT_OWNER_QQ || '').trim();
    if (envOwner && envOwner !== '0') merged.ownerQQ = envOwner;
    if (process.env.QQ_BOT_ALLOW_GROUPS) {
      const envGroups = cleanEnvIds(process.env.QQ_BOT_ALLOW_GROUPS);
      if (envGroups.length > 0) merged.allow.groups = envGroups;
    }
    if (process.env.QQ_BOT_ALLOW_PRIVATE) {
      const envPriv = cleanEnvIds(process.env.QQ_BOT_ALLOW_PRIVATE);
      if (envPriv.length > 0) merged.allow.private = envPriv;
    }
    if (process.env.QQ_BOT_DENY_USERS) {
      const envDeny = cleanEnvIds(process.env.QQ_BOT_DENY_USERS);
      if (envDeny.length > 0) merged.deny.users = envDeny;
    }
  }
  if (process.env.QQ_BOT_SNOWLUMA_HOME) {
    merged.snowluma.homeDir = process.env.QQ_BOT_SNOWLUMA_HOME;
    merged.onebot.snowlumaHomeDir = process.env.QQ_BOT_SNOWLUMA_HOME;
  }
  if (process.env.QQ_BOT_ONEBOT_TRANSPORT) {
    merged.onebot.transport = process.env.QQ_BOT_ONEBOT_TRANSPORT.trim();
  }
  if (process.env.QQ_BOT_ONEBOT_TOKEN) {
    merged.onebot.reverseWs.accessToken = process.env.QQ_BOT_ONEBOT_TOKEN.trim();
  }
  if (process.env.QQ_BOT_MODEL && merged.runtime.modelPinned !== true) {
    merged.runtime.model = process.env.QQ_BOT_MODEL.trim();
  }
  if (process.env.QQ_BOT_CONSOLIDATOR_MODEL) merged.runtime.consolidatorModel = process.env.QQ_BOT_CONSOLIDATOR_MODEL.trim();
  if (process.env.QQ_BOT_CONTROL_PORT) merged.control.port = Number(process.env.QQ_BOT_CONTROL_PORT) || merged.control.port;
  if (process.env.QQ_BOT_RUNTIME_MODE) merged.runtime.mode = process.env.QQ_BOT_RUNTIME_MODE.trim();

  // Auto-upgrade legacy early-alpha rateLimit defaults (12 wakes/hr, 4 sends/min, 30 sends/hr)
  if (
    merged.social?.rateLimit
    && Number(merged.social.rateLimit.maxWakesPerHour) === 12
    && Number(merged.social.rateLimit.maxSendsPerMinute) === 4
    && Number(merged.social.rateLimit.maxSendsPerHour) === 30
  ) {
    merged.social.rateLimit.maxWakesPerHour = 120;
    merged.social.rateLimit.maxSendsPerMinute = 12;
    merged.social.rateLimit.maxSendsPerHour = 240;
  }

  // Normalize string IDs (strip accidental placeholder "0")
  merged.ownerQQ = String(merged.ownerQQ ?? '').trim();
  if (merged.ownerQQ === '0') merged.ownerQQ = '';
  merged.allow.groups = (merged.allow?.groups ?? []).map((x) => String(x).trim()).filter((x) => Boolean(x) && x !== '0');
  if (Array.isArray(merged.allow?.speakGroups)) {
    const allowedSet = new Set(merged.allow.groups);
    merged.allow.speakGroups = [...new Set(
      merged.allow.speakGroups
        .map((x) => String(x).trim())
        .filter((x) => Boolean(x) && x !== '0' && allowedSet.has(x))
    )];
  } else {
    merged.allow.speakGroups = null;
  }
  merged.allow.private = (merged.allow?.private ?? []).map((x) => String(x).trim()).filter((x) => Boolean(x) && x !== '0');
  merged.deny.groups = (merged.deny?.groups ?? []).map((x) => String(x).trim()).filter((x) => Boolean(x) && x !== '0');
  merged.deny.private = (merged.deny?.private ?? []).map((x) => String(x).trim()).filter((x) => Boolean(x) && x !== '0');
  merged.deny.users = (merged.deny?.users ?? []).map((x) => String(x).trim()).filter((x) => Boolean(x) && x !== '0');
  merged.botNames = (merged.botNames ?? []).map((x) => String(x).trim()).filter(Boolean);

  const baseDir = path.dirname(configPath);
  const resolvedDbPath = process.env.QQ_BOT_DB_PATH
    ? path.resolve(process.env.QQ_BOT_DB_PATH)
    : (path.isAbsolute(merged.memory.dbPath)
      ? merged.memory.dbPath
      : path.resolve(baseDir, merged.memory.dbPath));
  const resolvedPersonaPath = process.env.QQ_BOT_PERSONA_PATH
    ? path.resolve(process.env.QQ_BOT_PERSONA_PATH)
    : (path.isAbsolute(merged.personaPath)
      ? merged.personaPath
      : path.resolve(baseDir, merged.personaPath));

  merged._meta = {
    configPath,
    projectRoot: PROJECT_ROOT,
    dbPath: resolvedDbPath,
    dataDir: path.dirname(resolvedDbPath),
    personaPath: resolvedPersonaPath,
    resolvedTransport: resolveOneBotTransport(merged),
  };
  return merged;
}

export function saveUserConfigPatch(config, patch) {
  const configPath = config._meta.configPath;
  const currentDisk = readJsonSafe(configPath, {});
  const cleanPatch = isPlainObject(patch) ? structuredClone(patch) : {};
  if (cleanPatch?.runtime?.model !== undefined && cleanPatch.runtime.modelPinned === undefined) {
    cleanPatch.runtime.modelPinned = true;
  }
  if (
    (cleanPatch.ownerQQ !== undefined || cleanPatch.allow !== undefined || cleanPatch.deny !== undefined)
    && cleanPatch.allowPinned === undefined
  ) {
    cleanPatch.allowPinned = true;
  }
  const nextDisk = deepMerge(isPlainObject(currentDisk) ? currentDisk : {}, cleanPatch);
  delete nextDisk._meta;
  atomicWriteJson(configPath, nextDisk);
  return loadConfig(configPath);
}

export function loadOrCreateControlToken(config) {
  const explicit = String(config?.control?.token ?? '').trim();
  if (/^[A-Za-z0-9_-]{16,128}$/.test(explicit)) return explicit;
  const tokenFile = path.join(config._meta.dataDir, 'control-token');
  try {
    const existing = fs.readFileSync(tokenFile, 'utf8').trim();
    if (/^[A-Za-z0-9_-]{16,128}$/.test(existing)) return existing;
  } catch {}
  const token = crypto.randomBytes(24).toString('hex');
  atomicWriteFile(tokenFile, token + '\n', { mode: 0o600 });
  return token;
}

export function loadPersonaText(personaPath) {
  try {
    const raw = stripBom(fs.readFileSync(personaPath, 'utf8'));
    const stripped = raw.replace(/<!--[\s\S]*?-->/g, '').trim();
    return stripped || '自然、简短、像普通群友一样聊天。';
  } catch {
    return '自然、简短、像普通群友一样聊天。';
  }
}

export function loadPersonaRaw(personaPath) {
  try {
    return stripBom(fs.readFileSync(personaPath, 'utf8'));
  } catch {
    return '';
  }
}

export function savePersonaWithBackup(personaPath, dataDir, content) {
  const historyDir = path.join(dataDir, 'persona-history');
  try {
    if (fs.existsSync(personaPath)) {
      const old = fs.readFileSync(personaPath, 'utf8');
      if (old !== content) {
        fs.mkdirSync(historyDir, { recursive: true });
        const stamp = new Date().toISOString().replace(/[:.]/g, '-');
        fs.writeFileSync(path.join(historyDir, `persona-${stamp}.md`), old, 'utf8');
        // Keep last 20 backups
        const files = fs.readdirSync(historyDir).filter((f) => f.endsWith('.md')).sort();
        while (files.length > 20) {
          try { fs.unlinkSync(path.join(historyDir, files.shift())); } catch {}
        }
      }
    }
  } catch {}
  atomicWriteFile(personaPath, String(content ?? ''));
}

export function listPersonaBackups(dataDir) {
  const historyDir = path.join(dataDir, 'persona-history');
  try {
    return fs.readdirSync(historyDir)
      .filter((f) => f.endsWith('.md'))
      .sort()
      .reverse()
      .slice(0, 20)
      .map((name) => {
        const full = path.join(historyDir, name);
        const stat = fs.statSync(full);
        return { name, size: stat.size, mtimeMs: stat.mtimeMs };
      });
  } catch {
    return [];
  }
}

export function readPersonaBackup(dataDir, name) {
  const safe = path.basename(String(name ?? ''));
  if (!safe || !safe.endsWith('.md')) return null;
  const full = path.join(dataDir, 'persona-history', safe);
  try { return fs.readFileSync(full, 'utf8'); } catch { return null; }
}
