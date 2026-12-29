#!/usr/bin/env node
// Cross-platform Supervisor HTTP + SSE daemon for Headless QQ / OneBot login:
// - Windows (`win32`, Primary): Direct native Windows QQNT `wrapper.node` via pure-Node PE64 shim
//   (`win-ntqq` — 100% local signing, ZERO cloud sign server, ZERO Docker, full IPC QR/QuickLogin/Groups!).
// - Windows (`win32`, Fallback): Supervises headless `Lagrange.OneBot.exe` (`lagrange-win`) when QQNT is absent.
// - macOS (`darwin`): Spawns `worker.mjs` with `libqq_magic.dylib` + `QQ.app` `wrapper.node`.

import crypto from 'node:crypto';
import { execFileSync, spawn } from 'node:child_process';
import fs from 'node:fs';
import http from 'node:http';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { atomicWriteJson, loadConfig, loadOrCreateControlToken, PROJECT_ROOT, readJsonSafe } from '../../config.mjs';
import {
  detectInstalledMacQQ,
  detectInstalledWinQQ,
  detectWindowsLagrange,
  ensureMagicShimDylib,
  ensureWindowsWrapperShim,
} from './build-shim.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const WORKER_PATH = path.join(__dirname, 'worker.mjs');

function resolveNodeBinary() {
  if (process.platform === 'darwin' && fs.existsSync('/opt/homebrew/bin/node')) {
    return '/opt/homebrew/bin/node';
  }
  return process.execPath;
}

function readBody(req, maxBytes = 256 * 1024) {
  return new Promise((resolve, reject) => {
    const chunks = [];
    let size = 0;
    req.on('data', (chunk) => {
      size += chunk.length;
      if (size > maxBytes) {
        reject(new Error('Request body too large'));
        req.destroy();
        return;
      }
      chunks.push(chunk);
    });
    req.on('end', () => resolve(Buffer.concat(chunks).toString('utf8')));
    req.on('error', reject);
  });
}

function setCorsHeaders(req, res) {
  const origin = String(req.headers.origin || '');
  if (!origin || /^http:\/\/(127\.0\.0\.1|localhost)(:\d+)?$/.test(origin)) {
    res.setHeader('access-control-allow-origin', origin || 'http://127.0.0.1:3190');
    res.setHeader('access-control-allow-methods', 'GET, POST, OPTIONS');
    res.setHeader('access-control-allow-headers', 'content-type, x-qq-control-token');
    res.setHeader('vary', 'Origin');
  }
}

function sendJson(req, res, status, data) {
  setCorsHeaders(req, res);
  res.writeHead(status, {
    'content-type': 'application/json; charset=utf-8',
    'cache-control': 'no-store',
  });
  res.end(JSON.stringify(data, null, 2));
}

export class NativeNtqqDaemon {
  constructor({
    config = null,
    host = null,
    port = null,
    token = null,
    platform = process.platform,
    projectRoot = null,
    lagrangeBin = null,
  } = {}) {
    this.config = config || loadConfig();
    this.platform = platform;
    this.projectRoot = projectRoot || this.config._meta?.projectRoot || PROJECT_ROOT;
    this.lagrangeBinOverride = lagrangeBin;
    this.token = token || loadOrCreateControlToken(this.config);
    const nativeCfg = this.config.onebot?.nativeNtqq || {};
    this.host = host || nativeCfg.controlHost || '127.0.0.1';
    this.port = port !== null ? Number(port) : (Number(nativeCfg.controlPort) || 3191);
    this.dataDir = path.join(this.config._meta.dataDir, 'ntqq');
    this.qqInfo = this._detectBackend();
    this.worker = null;
    this.server = null;
    this.sseClients = new Set();
    this.qrWaiters = [];
    this.ipcWaiters = new Map();
    this.boundPort = null;
    this.winQrPollTimer = null;
    this.lastWinQrMtimeMs = 0;
    this.lastAutoRecoverAtMs = 0;
    this.recoveringMsf = false;
    this.watchdogTimer = null;
    this.manualStop = false;
    this.pendingPingSentAtMs = 0;
    this.lastPongAtMs = 0;
    this.lastWatchdogAtMs = 0;
    this.wsDisconnectedSinceMs = 0;
    this.workerWsToken = null;
    this.workerStartedMs = 0;
    this.workerDisconnectedMs = 0;
    this.lastLoginProgressMs = 0;
    this.stopping = null;

    this.snapshot = {
      platform: this.platform,
      engine: this.qqInfo.engine || (this.platform === 'win32' ? 'win-ntqq' : 'mac-ntqq'),
      available: this.qqInfo.available,
      qqVersion: this.qqInfo.version || '',
      appid: this.qqInfo.appid || '',
      running: false,
      pid: null,
      rssMb: 0,
      state: this.qqInfo.available ? 'stopped' : 'unavailable',
      stateText: this.qqInfo.available
        ? '未启动（点击获取二维码或启动内核）'
        : (this.qqInfo.error || '未检测到本地 QQ 内核'),
      selfUin: '',
      selfUid: '',
      selfNick: '',
      avatarUrl: '',
      msfOnline: false,
      kickedOffline: false,
      lastSelfCheckAtMs: 0,
      lastSelfCheckOk: true,
      lastWatchdogAtMs: 0,
      lastPongAtMs: 0,
      reverseWsUrl: this._buildReverseWsUrl(),
      reverseWsConnected: false,
      qr: null,
      quickLoginAccounts: [],
      groups: [],
      lastError: this.qqInfo.available ? '' : (this.qqInfo.error || ''),
      logs: [],
    };
  }

  _isLagrangeMode() {
    return this.qqInfo?.engine === 'lagrange-win';
  }

  _detectBackend() {
    if (this.platform === 'win32') {
      if (this.lagrangeBinOverride) {
        const exists = fs.existsSync(this.lagrangeBinOverride);
        const workDir = path.dirname(path.resolve(this.lagrangeBinOverride));
        return {
          available: exists,
          engine: 'lagrange-win',
          binPath: path.resolve(this.lagrangeBinOverride),
          workDir,
          appSettingsPath: path.join(workDir, 'appsettings.json'),
          qrPath: path.join(workDir, 'qr-0.png'),
          version: 'Lagrange.OneBot (Windows)',
          appid: 'Lagrange.Core',
          ...(exists ? {} : { error: `未找到 ${this.lagrangeBinOverride}` }),
        };
      }
      // Prefer official installed Windows QQNT wrapper.node (100% local signing, zero cloud sign server!)
      const winQq = detectInstalledWinQQ();
      if (winQq.available) {
        return winQq;
      }
      const lag = detectWindowsLagrange(this.projectRoot);
      if (lag.available) {
        return lag;
      }
      return winQq;
    }
    return { ...detectInstalledMacQQ(), engine: 'mac-ntqq' };
  }

  _buildReverseWsUrl() {
    const rev = this.config.onebot?.reverseWs || {};
    const h = rev.host || '127.0.0.1';
    const p = Number(rev.port) || 3021;
    const wsPath = rev.path || '/onebot/v11/ws';
    return `ws://${h}:${p}${wsPath}`;
  }

  _hasSavedAccount() {
    try {
      if (this._isLagrangeMode()) {
        const workDir = this.qqInfo?.workDir || path.join(this.projectRoot, 'lagrange');
        const ksPath = path.join(workDir, 'keystore.json');
        if (fs.existsSync(ksPath)) {
          const ks = readJsonSafe(ksPath, null);
          if (ks && Number(ks.Uin) > 10000) return true;
        }
        return false;
      }
      if (fs.existsSync(path.join(this.dataDir, 'last-login.json'))) return true;
      const accDir = path.join(this.dataDir, 'Accounts');
      if (fs.existsSync(accDir)) {
        return fs.readdirSync(accDir).some((name) => /^\d{5,}$/.test(name));
      }
    } catch {}
    return false;
  }

  _syncWindowsLagrangeAppSettings(workDir) {
    try {
      fs.mkdirSync(workDir, { recursive: true });
      const rev = this.config.onebot?.reverseWs || {};
      const wsHost = rev.host || '127.0.0.1';
      const wsPort = Number(rev.port) || 3001;
      const wsPath = rev.path || '/onebot/v11/ws';
      const token = String(rev.accessToken || '');
      const appSettingsPath = path.join(workDir, 'appsettings.json');
      const existing = readJsonSafe(appSettingsPath, null) || {};
      const next = {
        Logging: existing.Logging || { LogLevel: { Default: 'Information', Microsoft: 'Warning' } },
        SignServerUrl: existing.SignServerUrl || process.env.LAGRANGE_SIGN_URL || 'https://sign.lagrangecore.org/api/sign/30366',
        SignProxyUrl: existing.SignProxyUrl || '',
        MusicSignServerUrl: existing.MusicSignServerUrl || '',
        Account: {
          Uin: existing?.Account?.Uin || 0,
          Protocol: existing?.Account?.Protocol || 'Linux',
          AutoReconnect: true,
          GetOptimumServer: true,
        },
        Message: { IgnoreSelf: true, StringPost: false },
        QrCode: { ConsoleCompatibilityMode: false },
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
      atomicWriteJson(appSettingsPath, next);
    } catch (err) {
      this._pushLog('warn', `Failed to sync appsettings.json: ${err?.message || err}`);
    }
  }

  _pushLog(level, message, tsMs = Date.now()) {
    const entry = { level, message: String(message || ''), tsMs };
    this.snapshot.logs.push(entry);
    if (this.snapshot.logs.length > 150) {
      this.snapshot.logs.splice(0, this.snapshot.logs.length - 150);
    }
    this._broadcast('log', entry);
  }

  _broadcast(event, data) {
    const frame = `event: ${event}\ndata: ${JSON.stringify(data)}\n\n`;
    for (const res of this.sseClients) {
      try { res.write(frame); } catch { this.sseClients.delete(res); }
    }
  }

  _resolveQrWaiters(statusSnap) {
    while (this.qrWaiters.length > 0) {
      const w = this.qrWaiters.shift();
      clearTimeout(w.timer);
      w.resolve(statusSnap);
    }
  }

  getStatus() {
    try {
      const cfgPath = this.config._meta?.configPath;
      if (cfgPath && fs.existsSync(cfgPath)) {
        this.config = loadConfig(cfgPath);
      }
      // A status read must not overwrite the endpoint the worker actually
      // reported. The watchdog compares that value against disk configuration.
      if (!this.worker) this.snapshot.reverseWsUrl = this._buildReverseWsUrl();
      if (!this.snapshot.available && (!this.worker || this.worker.exitCode !== null)) {
        const fresh = this._detectBackend();
        if (fresh.available) {
          this.qqInfo = fresh;
          this.snapshot.available = true;
          this.snapshot.engine = fresh.engine;
          this.snapshot.qqVersion = fresh.version || '';
          this.snapshot.appid = fresh.appid || '';
          this.snapshot.state = 'stopped';
          this.snapshot.stateText = '未启动（点击获取二维码或启动内核）';
          this.snapshot.lastError = '';
        }
      }
    } catch {}
    return {
      ok: true,
      ...this.snapshot,
      manualStop: this.manualStop,
      workerStartedMs: this.workerStartedMs,
      lastLoginProgressMs: this.lastLoginProgressMs,
      running: Boolean(this.worker && this.worker.exitCode === null),
      pid: this.worker?.pid ?? null,
    };
  }

  _startWindowsLagrangeWorker({ autoRequestQr = false } = {}) {
    const workDir = this.qqInfo.workDir;
    const qrPath = this.qqInfo.qrPath || path.join(workDir, 'qr-0.png');
    this._syncWindowsLagrangeAppSettings(workDir);

    if (autoRequestQr) {
      try {
        if (fs.existsSync(qrPath)) fs.unlinkSync(qrPath);
      } catch {}
      this.lastWinQrMtimeMs = 0;
      this.snapshot.qr = null;
    }

    try {
      const ks = readJsonSafe(path.join(workDir, 'keystore.json'), null);
      if (ks && Number(ks.Uin) > 10000) {
        const uin = String(ks.Uin);
        this.snapshot.quickLoginAccounts = [{ uin, nickName: `QQ ${uin}`, isQuickLogin: true }];
      }
    } catch {}

    this.snapshot.state = 'starting';
    this.snapshot.stateText = '正在启动 Windows Lagrange.OneBot 无头内核...';
    this.snapshot.lastError = '';
    this._pushLog('info', `Spawning Windows Lagrange.OneBot: ${this.qqInfo.binPath}`);

    const isJsScript = /\.(mjs|cjs|js)$/i.test(this.qqInfo.binPath);
    const spawnCmd = isJsScript ? process.execPath : this.qqInfo.binPath;
    const spawnArgs = isJsScript ? [this.qqInfo.binPath] : [];

    const child = spawn(spawnCmd, spawnArgs, {
      cwd: workDir,
      stdio: ['pipe', 'pipe', 'pipe'],
      windowsHide: true,
    });
    this.worker = child;
    this.manualStop = false;
    this.pendingPingSentAtMs = 0;
    this.lastPongAtMs = Date.now();
    this.snapshot.running = true;
    this.snapshot.pid = child.pid;
    this._broadcast('status', this.getStatus());

    const handleOutputLine = (line, level = 'info') => {
      const trimmed = String(line || '').trim();
      if (!trimmed) return;
      this._pushLog(level, trimmed.slice(0, 400));

      const uinMatch = /(?:Bot Uin|Account Uin|Uin)[:\s]+([1-9]\d{4,11})/i.exec(trimmed);
      if (uinMatch) {
        this.snapshot.selfUin = uinMatch[1];
        this.snapshot.avatarUrl = `https://q1.qlogo.cn/g?b=qq&nk=${uinMatch[1]}&s=640`;
      }

      if (/QrCode Scanned|Waiting for Confirm/i.test(trimmed)) {
        this.snapshot.state = 'qr_scanned';
        this.snapshot.stateText = '已扫码，请在手机 QQ 上点击确认登录';
        this._broadcast('status', this.getStatus());
      } else if (/QrCode Expired/i.test(trimmed)) {
        this.snapshot.state = 'qr_expired';
        this.snapshot.stateText = '二维码已过期，请点击刷新';
        this.snapshot.qr = null;
        this._broadcast('status', this.getStatus());
      } else if (/Bot Online|Login Success|Keystore saved/i.test(trimmed)) {
        if (!this.snapshot.selfUin) {
          const ks = readJsonSafe(path.join(workDir, 'keystore.json'), null);
          if (ks && Number(ks.Uin) > 10000) {
            this.snapshot.selfUin = String(ks.Uin);
            this.snapshot.avatarUrl = `https://q1.qlogo.cn/g?b=qq&nk=${ks.Uin}&s=640`;
          }
        }
        this.snapshot.qr = null;
        this.snapshot.state = 'online';
        this.snapshot.stateText = 'Windows 无头 QQ 内核已在线';
        const snap = this.getStatus();
        this._broadcast('status', snap);
        this._resolveQrWaiters(snap);
      }
      if (/ReverseWebSocket.*Connected|Connected to ws:\/\//i.test(trimmed)) {
        this.snapshot.reverseWsConnected = true;
        if (this.snapshot.selfUin && this.snapshot.state !== 'online') {
          this.snapshot.state = 'online';
          this.snapshot.stateText = 'Windows 无头 QQ 内核已在线';
        }
        this._broadcast('status', this.getStatus());
      }
    };

    let outBuf = '';
    child.stdout.on('data', (chunk) => {
      outBuf += chunk.toString('utf8');
      let nl;
      while ((nl = outBuf.indexOf('\n')) >= 0) {
        const line = outBuf.slice(0, nl);
        outBuf = outBuf.slice(nl + 1);
        handleOutputLine(line, 'info');
      }
    });

    let errBuf = '';
    child.stderr.on('data', (chunk) => {
      errBuf += chunk.toString('utf8');
      let nl;
      while ((nl = errBuf.indexOf('\n')) >= 0) {
        const line = errBuf.slice(0, nl);
        errBuf = errBuf.slice(nl + 1);
        handleOutputLine(line, 'warn');
      }
    });

    if (this.winQrPollTimer) clearInterval(this.winQrPollTimer);
    this.winQrPollTimer = setInterval(() => {
      if (this.snapshot.state === 'online') return;
      try {
        if (!fs.existsSync(qrPath)) return;
        const st = fs.statSync(qrPath);
        if (st.size > 64 && st.mtimeMs > this.lastWinQrMtimeMs) {
          const buf = fs.readFileSync(qrPath);
          if (buf.length > 64 && buf[0] === 0x89 && buf[1] === 0x50 && buf[2] === 0x4e && buf[3] === 0x47) {
            this.lastWinQrMtimeMs = st.mtimeMs;
            this.snapshot.qr = {
              pngDataUrl: `data:image/png;base64,${buf.toString('base64')}`,
              qrcodeUrl: '',
              expireAtMs: Date.now() + 120_000,
              pollTimeInterval: 2,
            };
            this.snapshot.state = 'qr_ready';
            this.snapshot.stateText = '请使用手机 QQ 扫描二维码 (Lagrange.OneBot)';
            this.snapshot.lastError = '';
            const snap = this.getStatus();
            this._broadcast('status', snap);
            this._resolveQrWaiters(snap);
          }
        }
      } catch {}
    }, 300);
    this.winQrPollTimer.unref?.();

    child.on('exit', (code, signal) => {
      if (this.winQrPollTimer) {
        clearInterval(this.winQrPollTimer);
        this.winQrPollTimer = null;
      }
      if (this.worker === child) {
        this.worker = null;
        this.snapshot.running = false;
        this.snapshot.pid = null;
        this.snapshot.reverseWsConnected = false;
        if (this.snapshot.state !== 'logged_out') {
          this.snapshot.state = 'stopped';
          this.snapshot.stateText = code === 0 ? '内核已停止' : `内核已退出 (code=${code ?? 'null'} signal=${signal ?? 'none'})`;
        }
        this._pushLog('info', `Windows Lagrange worker exited (code=${code ?? 'null'}, signal=${signal ?? 'none'})`);
        this._broadcast('status', this.getStatus());
        this._resolveQrWaiters(this.getStatus());
      }
    });

    return { ok: true, alreadyRunning: false, pid: child.pid };
  }

  ensureWorkerStarted({ autoRequestQr = false } = {}) {
    if (this.stopping) return { ok: false, error: 'Worker is stopping' };
    try {
      const cfgPath = this.config._meta?.configPath;
      if (cfgPath && fs.existsSync(cfgPath)) {
        this.config = loadConfig(cfgPath);
      }
    } catch {}
    this.qqInfo = this._detectBackend();
    this.snapshot.engine = this.qqInfo.engine || this.snapshot.engine;
    this.snapshot.available = this.qqInfo.available;
    this.snapshot.qqVersion = this.qqInfo.version || '';
    this.snapshot.appid = this.qqInfo.appid || '';
    if (!this.qqInfo.available) {
      this.snapshot.state = 'unavailable';
      this.snapshot.stateText = this.qqInfo.error || '未检测到本地 QQ 内核';
      this.snapshot.lastError = this.snapshot.stateText;
      return { ok: false, error: this.snapshot.stateText };
    }

    if (this.worker && this.worker.exitCode === null) {
      return { ok: true, alreadyRunning: true, pid: this.worker.pid };
    }

    if (this._isLagrangeMode()) {
      return this._startWindowsLagrangeWorker({ autoRequestQr });
    }

    // Native Headless NTQQ `wrapper.node` worker (macOS `QQ.app` OR Windows `QQNT`!)
    if (this.platform === 'darwin') {
      try {
        const out = execFileSync('/usr/bin/pgrep', ['-f', WORKER_PATH], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] });
        for (const line of out.split(/\r?\n/)) {
          const orphanPid = Number(line.trim());
          if (Number.isInteger(orphanPid) && orphanPid > 0 && orphanPid !== process.pid && orphanPid !== this.worker?.pid) {
            this._pushLog('warn', `Cleaning up stale orphan NTQQ worker PID ${orphanPid}`);
            try { process.kill(orphanPid, 'SIGTERM'); } catch {}
          }
        }
      } catch {}
    }

    const nodeBin = resolveNodeBinary();
    const rev = this.config.onebot?.reverseWs || {};
    let effectiveQqInfo = { ...this.qqInfo };
    let childEnv;

    if (this.platform === 'win32') {
      const shimmedWrapper = ensureWindowsWrapperShim(this.qqInfo, path.join(this.dataDir, 'shim'));
      effectiveQqInfo = { ...this.qqInfo, wrapperPath: shimmedWrapper };
      const extraDllPath = Array.isArray(this.qqInfo.dllDirs) ? this.qqInfo.dllDirs.join(';') : this.qqInfo.appDir;
      childEnv = {
        ...process.env,
        PATH: `${extraDllPath};${process.env.PATH || ''}`,
        NATIVE_NTQQ_CONFIG: JSON.stringify({
          qqInfo: effectiveQqInfo,
          dataDir: this.dataDir,
          reverseWsUrl: this._buildReverseWsUrl(),
          reverseWsToken: String(rev.accessToken || ''),
          autoRequestQr,
        }),
      };
    } else {
      const dylibPath = ensureMagicShimDylib(__dirname);
      childEnv = {
        ...process.env,
        DYLD_INSERT_LIBRARIES: dylibPath,
        DYLD_FRAMEWORK_PATH: this.qqInfo.appDir,
        DYLD_LIBRARY_PATH: `${this.qqInfo.appDir}:${this.qqInfo.sharpLibDir}`,
        NATIVE_NTQQ_CONFIG: JSON.stringify({
          qqInfo: effectiveQqInfo,
          dataDir: this.dataDir,
          reverseWsUrl: this._buildReverseWsUrl(),
          reverseWsToken: String(rev.accessToken || ''),
          autoRequestQr,
        }),
      };
    }

    this.snapshot.state = 'starting';
    this.snapshot.stateText = '正在启动原生无头 NTQQ 内核进程...';
    this.snapshot.lastError = '';
    this._pushLog('info', `Spawning native NTQQ worker via ${nodeBin} (QQ ${this.qqInfo.version}, engine=${this.qqInfo.engine})`);

    const workerWsUrl = this._buildReverseWsUrl();
    const workerWsToken = String(rev.accessToken || '');
    const child = spawn(nodeBin, [WORKER_PATH], {
      env: childEnv,
      stdio: ['ignore', 'pipe', 'pipe', 'ipc'],
      windowsHide: true,
    });
    this.worker = child;
    this.workerStartedMs = Date.now();
    this.workerDisconnectedMs = 0;
    this.lastLoginProgressMs = this.workerStartedMs;
    this.workerWsToken = workerWsToken;
    this.snapshot.reverseWsUrl = workerWsUrl;
    this.snapshot.lastSelfCheckAtMs = 0;
    this.snapshot.lastPongAtMs = 0;
    this.snapshot.kickedOffline = false;
    this.snapshot.lastSelfCheckOk = true;
    this.snapshot.reverseWsConnected = false;
    this.snapshot.msfOnline = false;
    this.wsDisconnectedSinceMs = 0;
    this.manualStop = false;
    this.pendingPingSentAtMs = 0;
    this.lastPongAtMs = Date.now();
    this.snapshot.running = true;
    this.snapshot.pid = child.pid;
    this._broadcast('status', this.getStatus());

    child.stdout.on('data', (chunk) => {
      const text = chunk.toString('utf8').trim();
      if (text) this._pushLog('info', text.slice(0, 400));
    });
    child.stderr.on('data', (chunk) => {
      const text = chunk.toString('utf8').trim();
      if (text) this._pushLog('warn', text.slice(0, 400));
    });

    child.on('error', (err) => {
      if (this.worker !== child) return;
      this._pushLog('warn', 'NTQQ worker IPC error (' + (err.code || 'unknown') + ')');
      if (!child.pid) {
        this._releaseWorker();
        this.snapshot.state = 'stopped';
        this.snapshot.stateText = '内核启动失败';
      }
    });

    child.on('message', (msg) => {
      if (this.worker !== child) return;
      if (!msg || typeof msg !== 'object') return;
      if (msg.type === 'login_progress') {
        this.lastLoginProgressMs = Date.now();
        return;
      }
      if (msg.type === 'log') {
        this._pushLog(msg.level || 'info', msg.message, msg.tsMs);
        return;
      }
      if (msg.type === 'msf_reconnect_needed') {
        const now = Date.now();
        if (this.manualStop || this.recoveringMsf || now - this.lastAutoRecoverAtMs < 30_000) {
          return;
        }
        this.recoveringMsf = true;
        this.lastAutoRecoverAtMs = now;
        this._pushLog('warn', `Auto-restarting NTQQ worker to recover offline MSF session (uin=${msg.uin || this.snapshot.selfUin || 'saved'})...`);
        void (async () => {
          try {
            await this.stopWorker();
            if (this.manualStop) return;
            if (this._hasSavedAccount()) {
              this.ensureWorkerStarted({ autoRequestQr: false });
            } else {
              await this.requestQrCode({ waitMs: 6000 });
            }
          } catch (err) {
            this._pushLog('warn', `MSF auto-recovery failed: ${err?.message || err}`);
          } finally {
            this.recoveringMsf = false;
          }
        })();
        return;
      }
      if (msg.type === 'pong') {
        this.pendingPingSentAtMs = 0;
        this.lastPongAtMs = Date.now();
        this.snapshot.lastPongAtMs = this.lastPongAtMs;
        if (typeof msg.msfOnline === 'boolean') this.snapshot.msfOnline = msg.msfOnline;
        const w = msg.reqId ? this.ipcWaiters.get(msg.reqId) : null;
        if (w) {
          this.ipcWaiters.delete(msg.reqId);
          clearTimeout(w.timer);
          w.resolve(msg);
        }
        return;
      }
      if (msg.type === 'probe_result') {
        const w = msg.reqId ? this.ipcWaiters.get(msg.reqId) : null;
        if (w) {
          this.ipcWaiters.delete(msg.reqId);
          clearTimeout(w.timer);
          w.resolve(msg);
        }
        return;
      }
      if (msg.type === 'group_history_result') {
        const w = this.ipcWaiters.get(msg.reqId);
        if (w) {
          this.ipcWaiters.delete(msg.reqId);
          clearTimeout(w.timer);
          w.resolve(msg);
        }
        return;
      }
      if (msg.type === 'status') {
        const hadQr = Boolean(this.snapshot.qr?.pngDataUrl);
        if (msg.state && msg.state !== this.snapshot.state) this.lastLoginProgressMs = Date.now();
        this.snapshot.state = msg.state || this.snapshot.state;
        this.snapshot.stateText = msg.stateText || this.snapshot.stateText;
        this.snapshot.selfUin = msg.selfUin ?? this.snapshot.selfUin;
        this.snapshot.selfUid = msg.selfUid ?? this.snapshot.selfUid;
        this.snapshot.selfNick = msg.selfNick ?? this.snapshot.selfNick;
        this.snapshot.avatarUrl = msg.avatarUrl ?? this.snapshot.avatarUrl;
        if (typeof msg.msfOnline === 'boolean') this.snapshot.msfOnline = msg.msfOnline;
        if (typeof msg.kickedOffline === 'boolean') this.snapshot.kickedOffline = msg.kickedOffline;
        if (msg.lastSelfCheckAtMs) this.snapshot.lastSelfCheckAtMs = msg.lastSelfCheckAtMs;
        if (typeof msg.lastSelfCheckOk === 'boolean') this.snapshot.lastSelfCheckOk = msg.lastSelfCheckOk;
        this.snapshot.reverseWsUrl = msg.reverseWsUrl ?? this.snapshot.reverseWsUrl;
        this.snapshot.reverseWsConnected = Boolean(msg.reverseWsConnected);
        if (this.snapshot.reverseWsConnected) {
          this.wsDisconnectedSinceMs = 0;
        } else if (this.snapshot.state === 'online' && !this.wsDisconnectedSinceMs) {
          this.wsDisconnectedSinceMs = Date.now();
        }
        this.snapshot.rssMb = msg.rssMb ?? this.snapshot.rssMb;
        this.snapshot.qr = msg.qr === undefined ? this.snapshot.qr : msg.qr;
        if (Array.isArray(msg.quickLoginAccounts)) {
          this.snapshot.quickLoginAccounts = msg.quickLoginAccounts;
        }
        if (Array.isArray(msg.groups)) {
          this.snapshot.groups = msg.groups;
        }
        this.snapshot.lastError = msg.lastError ?? this.snapshot.lastError;
        const snap = this.getStatus();
        this._broadcast('status', snap);
        if (msg.qr?.pngDataUrl && (!hadQr || msg.state === 'qr_ready')) {
          this._resolveQrWaiters(snap);
        } else if (msg.state === 'online' || msg.state === 'error') {
          this._resolveQrWaiters(snap);
        }
      }
    });

    child.on('exit', (code, signal) => {
      if (this.worker === child) {
        this._releaseWorker();
        if (this.snapshot.state !== 'logged_out') {
          this.snapshot.state = 'stopped';
          this.snapshot.stateText = code === 0 ? '内核已停止' : `内核已退出 (code=${code ?? 'null'} signal=${signal ?? 'none'})`;
        }
        this._pushLog('info', `Worker exited (code=${code ?? 'null'}, signal=${signal ?? 'none'})`);
        this._broadcast('status', this.getStatus());
        this._resolveQrWaiters(this.getStatus());
      }
    });

    return { ok: true, alreadyRunning: false, pid: child.pid };
  }

  async stopWorker({ clearWinKeystore = false } = {}) {
    if (this.stopping) return this.stopping;
    if (this.winQrPollTimer) {
      clearInterval(this.winQrPollTimer);
      this.winQrPollTimer = null;
    }
    if (!this.worker) {
      if (clearWinKeystore && this._isLagrangeMode() && this.qqInfo?.workDir) {
        try { fs.unlinkSync(path.join(this.qqInfo.workDir, 'keystore.json')); } catch {}
        try { fs.unlinkSync(path.join(this.qqInfo.workDir, 'qr-0.png')); } catch {}
      }
      return { ok: true, stopped: true };
    }
    this.stopping = this._stopCurrentWorker({ clearWinKeystore }).finally(() => { this.stopping = null; });
    return this.stopping;
  }

  _releaseWorker() {
    this.worker = null;
    this.snapshot.running = false;
    this.snapshot.pid = null;
    this.snapshot.reverseWsConnected = false;
    this.snapshot.qr = null;
    this.lastLoginProgressMs = 0;
    this.wsDisconnectedSinceMs = 0;
    this.pendingPingSentAtMs = 0;
    this.workerStartedMs = 0;
    this.workerDisconnectedMs = 0;
    this.workerWsToken = null;
    this.snapshot.msfOnline = false;
    for (const waiter of this.ipcWaiters.values()) {
      clearTimeout(waiter.timer);
      waiter.resolve(null);
    }
    this.ipcWaiters.clear();
  }

  async _stopCurrentWorker({ clearWinKeystore = false } = {}) {
    const child = this.worker;
    this._releaseWorker();
    if (!this._isLagrangeMode() && child.connected) {
      try { child.send?.({ cmd: 'logout' }, () => {}); } catch {}
    }
    await new Promise((resolve) => {
      const timer = setTimeout(() => {
        try { child.kill('SIGKILL'); } catch {}
        resolve();
      }, 2500);
      child.once('exit', () => {
        clearTimeout(timer);
        resolve();
      });
      try { child.kill(); } catch {}
    });
    if (clearWinKeystore && this._isLagrangeMode() && this.qqInfo?.workDir) {
      try { fs.unlinkSync(path.join(this.qqInfo.workDir, 'keystore.json')); } catch {}
      try { fs.unlinkSync(path.join(this.qqInfo.workDir, 'qr-0.png')); } catch {}
    }
    this.snapshot.state = 'stopped';
    this.snapshot.stateText = '内核已停止';
    this._broadcast('status', this.getStatus());
    this._resolveQrWaiters(this.getStatus());
    return { ok: true, stopped: true };
  }

  async requestQrCode({ waitMs = 7000 } = {}) {
    if (this._isLagrangeMode() && this.worker && this.worker.exitCode === null) {
      if (!this.snapshot.qr?.pngDataUrl) {
        await this.stopWorker({ clearWinKeystore: false });
      }
    }
    const startRes = this.ensureWorkerStarted({ autoRequestQr: true });
    if (!startRes.ok) return { ...this.getStatus(), ok: false, error: startRes.error };

    if (!this._isLagrangeMode() && this.worker && this.worker.connected) {
      this.snapshot.qr = null;
      this.worker.send({ cmd: 'get_qr' });
    }

    if (waitMs > 0 && !this.snapshot.qr?.pngDataUrl) {
      await new Promise((resolve) => {
        const timer = setTimeout(() => {
          this.qrWaiters = this.qrWaiters.filter((w) => w.resolve !== resolve);
          resolve();
        }, waitMs);
        timer.unref?.();
        this.qrWaiters.push({ resolve, timer });
      });
    }
    return this.getStatus();
  }

  async runWatchdogTick({ manual = false, autoHeal = true, reconnectWs = false } = {}) {
    const now = Date.now();
    this.lastWatchdogAtMs = now;
    this.snapshot.lastWatchdogAtMs = now;
    const actions = [];

    try {
      const cfgPath = this.config._meta?.configPath;
      if (cfgPath && fs.existsSync(cfgPath)) {
        this.config = loadConfig(cfgPath);
      }
    } catch {}

    const expectedWsUrl = this._buildReverseWsUrl();
    const expectedWsToken = String(this.config.onebot?.reverseWs?.accessToken || '');
    const workerRunning = Boolean(this.worker && this.worker.exitCode === null);

    if (this.stopping || this.recoveringMsf || this.manualStop) return { ok: true, actions, status: this.getStatus() };
    if (autoHeal && !workerRunning && this.qqInfo?.available && this._hasSavedAccount() && this.snapshot.state === 'stopped') {
      actions.push('auto_started_stopped_worker');
      this._pushLog('info', '[SelfCheck] Detected stopped worker with saved login; auto-starting NTQQ worker.');
      this.ensureWorkerStarted({ autoRequestQr: false });
      return { ok: true, actions, status: this.getStatus() };
    }

    if (workerRunning && !this._isLagrangeMode()) {
      if (this.worker.connected) this.workerDisconnectedMs = 0;
      else this.workerDisconnectedMs ||= now;
      const ipcSince = this.pendingPingSentAtMs || this.workerDisconnectedMs;
      const hungIpc = ipcSince > 0 && now - ipcSince > 25_000;
      // A network outage can cause minutes of regular login retry callbacks.
      // Restart only a *silent* startup, never an active login or QR wait.
      const stalledLogin = ['starting', 'connecting', 'logging_in'].includes(this.snapshot.state)
        && this.lastLoginProgressMs > 0 && now - this.lastLoginProgressMs >= 180_000
        && !this.snapshot.qr && !this.snapshot.kickedOffline;
      if (autoHeal && !manual && (hungIpc || stalledLogin)) {
        actions.push(hungIpc ? 'restarted_hung_worker_ipc' : 'restarted_stalled_login');
        this._pushLog('warn', '[SelfCheck] ' + actions[0]);
        await this.stopWorker();
        if (!this.manualStop) this.ensureWorkerStarted({ autoRequestQr: !this._hasSavedAccount() });
        return { ok: true, actions, status: this.getStatus() };
      }
      if (!this.worker.connected) return { ok: false, actions: ['worker_ipc_disconnected'], status: this.getStatus() };

      const worker = this.worker;
      const wsUrlChanged = this.snapshot.reverseWsUrl !== expectedWsUrl || this.workerWsToken !== expectedWsToken;
      const wsStuckOffline = this.snapshot.state === 'online'
        && !this.snapshot.reverseWsConnected
        && (manual || (this.wsDisconnectedSinceMs > 0 && now - this.wsDisconnectedSinceMs >= 12_000));
      if (autoHeal && (wsUrlChanged || wsStuckOffline || reconnectWs)) {
        actions.push(wsUrlChanged ? 'synced_reverse_ws_endpoint' : 'triggered_reverse_ws_reconnect');
        try {
          this.worker.send({
            cmd: reconnectWs && !wsUrlChanged ? 'reconnect_ws' : 'update_ws',
            reverseWsUrl: expectedWsUrl,
            reverseWsToken: expectedWsToken,
          }, (err) => {
            if (!err && this.worker === worker) this.workerWsToken = expectedWsToken;
          });
        } catch {}
      }

      // 3. Ping IPC liveness (and probe live Tencent session on manual self-check or when online)
      const pingId = `ping_${crypto.randomBytes(4).toString('hex')}`;
      if (!this.pendingPingSentAtMs) this.pendingPingSentAtMs = now;
      const pingWaiter = manual
        ? new Promise((resolve) => {
            const timer = setTimeout(() => {
              this.ipcWaiters.delete(pingId);
              resolve(null);
            }, 3500);
            timer.unref?.();
            this.ipcWaiters.set(pingId, { resolve, timer });
          })
        : null;
      try { this.worker.send({ cmd: 'ping', reqId: pingId }); } catch {}
      if (pingWaiter) {
        const pong = await pingWaiter;
        if (!pong) {
          return { ok: false, actions: [...actions, 'worker_ipc_ping_timeout'], status: this.getStatus() };
        }
      }

      if (worker !== this.worker) return { ok: false, actions: [...actions, 'worker_changed'], status: this.getStatus() };
      if (manual && this.snapshot.state === 'online') {
        const probeId = `probe_${crypto.randomBytes(4).toString('hex')}`;
        const probeWaiter = new Promise((resolve) => {
          const timer = setTimeout(() => {
            this.ipcWaiters.delete(probeId);
            resolve(null);
          }, 4000);
          timer.unref?.();
          this.ipcWaiters.set(probeId, { resolve, timer });
        });
        try { this.worker.send({ cmd: 'probe_session', reqId: probeId, autoHeal }); } catch {}
        const probe = await probeWaiter;
        if (!probe?.ok) {
          return { ok: false, actions: [...actions, probe ? 'worker_session_unhealthy' : 'worker_probe_timeout'], status: this.getStatus() };
        }
      }
    }

    return { ok: true, actions, status: this.getStatus() };
  }

  _isAuthorized(req, url) {
    const headerTok = String(req.headers['x-qq-control-token'] ?? '').trim();
    const queryTok = String(url.searchParams.get('token') ?? '').trim();
    return Boolean(this.token) && (headerTok === this.token || queryTok === this.token);
  }

  async start() {
    this.server = http.createServer(async (req, res) => {
      setCorsHeaders(req, res);
      if (req.method === 'OPTIONS') {
        res.writeHead(204);
        res.end();
        return;
      }

      const url = new URL(req.url || '/', `http://${this.host}:${this.port || 3191}`);
      if (req.method === 'GET' && url.pathname === '/healthz') {
        return sendJson(req, res, 200, { ok: true, service: 'native-ntqq-daemon', platform: this.platform, engine: this.qqInfo?.engine });
      }

      if (!this._isAuthorized(req, url)) {
        return sendJson(req, res, 401, { ok: false, error: 'Unauthorized' });
      }

      try {
        if (req.method === 'GET' && url.pathname === '/api/ntqq/status') {
          return sendJson(req, res, 200, this.getStatus());
        }

        if (req.method === 'GET' && url.pathname === '/api/ntqq/events') {
          setCorsHeaders(req, res);
          res.writeHead(200, {
            'content-type': 'text/event-stream; charset=utf-8',
            'cache-control': 'no-cache',
            connection: 'keep-alive',
          });
          this.sseClients.add(res);
          res.write(`event: status\ndata: ${JSON.stringify(this.getStatus())}\n\n`);
          req.on('close', () => this.sseClients.delete(res));
          return;
        }

        if (req.method === 'POST' && url.pathname === '/api/ntqq/start') {
          const r = this.ensureWorkerStarted({ autoRequestQr: false });
          return sendJson(req, res, r.ok ? 200 : 400, { ...this.getStatus(), ...r });
        }

        if (req.method === 'POST' && url.pathname === '/api/ntqq/qrcode') {
          const snap = await this.requestQrCode({ waitMs: 8000 });
          return sendJson(req, res, snap.ok ? 200 : 400, snap);
        }

        if (req.method === 'POST' && url.pathname === '/api/ntqq/quick-login') {
          const body = JSON.parse((await readBody(req)) || '{}');
          const uin = String(body.uin || '').trim();
          if (!/^\d+$/.test(uin)) {
            return sendJson(req, res, 400, { ok: false, error: 'Invalid uin' });
          }
          const r = this.ensureWorkerStarted({ autoRequestQr: false });
          if (!r.ok) return sendJson(req, res, 400, { ...this.getStatus(), ...r });
          if (!this._isLagrangeMode()) {
            this.worker?.send?.({ cmd: 'quick_login', uin });
          }
          return sendJson(req, res, 200, this.getStatus());
        }

        if (req.method === 'POST' && url.pathname === '/api/ntqq/refresh-groups') {
          if (!this._isLagrangeMode()) {
            this.worker?.send?.({ cmd: 'refresh_groups' });
          }
          return sendJson(req, res, 200, this.getStatus());
        }

        if (req.method === 'POST' && url.pathname === '/api/ntqq/group-history') {
          const body = JSON.parse((await readBody(req)) || '{}');
          const groupId = String(body.groupId || body.group_id || '').trim();
          if (!/^\d+$/.test(groupId)) {
            return sendJson(req, res, 400, { ok: false, error: 'Invalid groupId' });
          }
          if (this._isLagrangeMode() || !this.worker || !this.worker.connected) {
            return sendJson(req, res, 503, { ok: false, error: 'NTQQ worker IPC is not running' });
          }
          const reqId = `hist_${crypto.randomBytes(6).toString('hex')}`;
          const result = await new Promise((resolve) => {
            const timer = setTimeout(() => {
              this.ipcWaiters.delete(reqId);
              resolve({ ok: false, error: 'Timed out waiting for group history from NTQQ worker', messages: [] });
            }, 25_000);
            timer.unref?.();
            this.ipcWaiters.set(reqId, { resolve, timer });
            this.worker.send({
              cmd: 'group_history',
              reqId,
              groupId,
              maxMessages: Number(body.maxMessages) || 400,
              maxPages: Number(body.maxPages) || 20,
            });
          });
          if (!result) return sendJson(req, res, 503, { ok: false, error: 'NTQQ worker stopped', messages: [] });
          return sendJson(req, res, result.ok ? 200 : 500, result);
        }

        if (req.method === 'POST' && url.pathname === '/api/ntqq/restart') {
          await this.stopWorker();
          if (this._hasSavedAccount()) {
            const r = this.ensureWorkerStarted({ autoRequestQr: false });
            if (!r.ok) return sendJson(req, res, 400, { ...this.getStatus(), ...r });
            await new Promise((resolve) => {
              const timer = setTimeout(() => {
                this.qrWaiters = this.qrWaiters.filter((w) => w.resolve !== resolve);
                resolve();
              }, 7500);
              timer.unref?.();
              this.qrWaiters.push({ resolve, timer });
            });
            return sendJson(req, res, 200, this.getStatus());
          }
          const snap = await this.requestQrCode({ waitMs: 7000 });
          return sendJson(req, res, snap.ok ? 200 : 400, snap);
        }

        if (req.method === 'POST' && url.pathname === '/api/ntqq/selfcheck') {
          const body = JSON.parse((await readBody(req)) || '{}');
          const report = await this.runWatchdogTick({ manual: true, autoHeal: body.autoHeal !== false, reconnectWs: body.reconnectWs === true });
          return sendJson(req, res, 200, report);
        }

        if (req.method === 'POST' && (url.pathname === '/api/ntqq/stop' || url.pathname === '/api/ntqq/logout')) {
          const isLogout = url.pathname.endsWith('/logout');
          this.manualStop = true;
          await this.stopWorker({ clearWinKeystore: isLogout });
          if (isLogout) {
            this.snapshot.selfUin = '';
            this.snapshot.selfUid = '';
            this.snapshot.selfNick = '';
            this.snapshot.avatarUrl = '';
            this.snapshot.groups = [];
            this.snapshot.state = 'logged_out';
            this.snapshot.stateText = '已退出登录';
            this._broadcast('status', this.getStatus());
          }
          return sendJson(req, res, 200, this.getStatus());
        }

        if (req.method === 'POST' && url.pathname === '/api/ntqq/shutdown') {
          sendJson(req, res, 200, { ok: true, shuttingDown: true });
          setTimeout(() => {
            this.stop().finally(() => process.exit(0));
          }, 120);
          return;
        }

        return sendJson(req, res, 404, { ok: false, error: 'Not found' });
      } catch (err) {
        return sendJson(req, res, 500, { ok: false, error: String(err?.message || err) });
      }
    });

    await new Promise((resolve, reject) => {
      this.server.once('error', reject);
      this.server.listen(this.port, this.host, () => {
        this.server.off('error', reject);
        resolve();
      });
    });

    const addr = this.server.address();
    this.boundPort = typeof addr === 'object' && addr ? addr.port : this.port;
    if (this.qqInfo.available && this._hasSavedAccount() && !this.worker) {
      this.ensureWorkerStarted({ autoRequestQr: false });
    }
    if (this.watchdogTimer) clearInterval(this.watchdogTimer);
    this.watchdogTimer = setInterval(() => {
      void this.runWatchdogTick({ manual: false }).catch(() => {});
    }, 45_000);
    this.watchdogTimer.unref?.();
    return { host: this.host, port: this.boundPort };
  }

  async stop() {
    this.manualStop = true;
    if (this.watchdogTimer) {
      clearInterval(this.watchdogTimer);
      this.watchdogTimer = null;
    }
    await this.stopWorker();
    for (const res of this.sseClients) {
      try { res.end(); } catch {}
    }
    this.sseClients.clear();
    if (this.server) {
      this.server.closeAllConnections?.();
      await new Promise((resolve) => this.server.close(() => resolve()));
      this.server = null;
    }
  }
}

const isMain = process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url);
if (isMain) {
  const daemon = new NativeNtqqDaemon();
  const shutdown = async () => {
    await daemon.stop();
    process.exit(0);
  };
  process.on('SIGINT', () => { void shutdown(); });
  process.on('SIGTERM', () => { void shutdown(); });
  daemon.start().then((ep) => {
    console.error(`[native-ntqq ${new Date().toISOString()}] Daemon (${process.platform}/${daemon.qqInfo?.engine}) listening on http://${ep.host}:${ep.port}`);
  }).catch((err) => {
    console.error(err?.stack || err);
    process.exit(1);
  });
}
