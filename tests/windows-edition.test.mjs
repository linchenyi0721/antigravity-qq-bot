import test from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync, spawn } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {
  createZipBuffer,
  extractFileContent,
  isAudioFileName,
  stageAudioForInspection,
} from '../src/qq/file-parser.mjs';
import { isChatAllowed, isUserDenied } from '../src/qq/onebot-http.mjs';
import { parseOneBotMessage } from '../src/qq/text-utils.mjs';
import { evaluatePreToolUse } from '../src/hooks/pre-tool-guard.mjs';
import { SocialRouter } from '../src/qq/social-router.mjs';
import { QqBotGateway } from '../src/gateway/index.mjs';
import { ntRecordToOneBotEvent, resolveLocalFileUri } from '../src/qq/native-ntqq/onebot-converter.mjs';
import { detectInstalledWinQQ, ensureWindowsWrapperShim } from '../src/qq/native-ntqq/build-shim.mjs';
import { NativeNtqqDaemon } from '../src/qq/native-ntqq/daemon.mjs';
import { AntigravityRuntimeAdapter, resolveWindowsAgentApiTarget } from '../src/runtime/antigravity-adapter.mjs';
import { CognitiveMemoryEngine } from '../src/memory/engine.mjs';
import { DEFAULT_CONFIG, deepMerge } from '../src/config.mjs';
import { syncLagrangeConfig } from '../scripts/init-lagrange.mjs';
import { installComputerUsePlugin, PROJECT_ROOT, SRC_CUA_DIR } from '../scripts/install-plugin.mjs';

const TINY_PNG = Buffer.from(
  '89504e470d0a1a0a0000000d494844520000000200000003080600000072b60d240000000a49444154789c63000100000500010d0a2db40000000049454e44ae426082',
  'hex'
);

test('Pure-Node zero-Python DOCX and ODT extraction works cross-platform', () => {
  const tmpDir = fs.mkdtempSync(path.join(os.tmpdir(), 'qq-win-doc-'));
  try {
    const docxPath = path.join(tmpDir, '测试通知.docx');
    fs.writeFileSync(
      docxPath,
      createZipBuffer({
        'word/document.xml':
          '<?xml version="1.0" encoding="UTF-8"?><w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body><w:p><w:r><w:t>下周三下午三点答辩</w:t></w:r></w:p><w:p><w:r><w:t>地点：创新楼302</w:t></w:r></w:p></w:body></w:document>',
      })
    );
    const docxRes = extractFileContent(docxPath);
    assert.equal(docxRes.ok, true);
    assert.equal(docxRes.meta.engine, 'node-zipxml');
    assert.match(docxRes.content, /下周三下午三点答辩/);
    assert.match(docxRes.content, /创新楼302/);

    const odtPath = path.join(tmpDir, '备忘.odt');
    fs.writeFileSync(
      odtPath,
      createZipBuffer({
        'content.xml':
          '<?xml version="1.0" encoding="UTF-8"?><office:document-content><office:body><text:p>Windows端原生移植完成</text:p></office:body></office:document-content>',
      })
    );
    const odtRes = extractFileContent(odtPath);
    assert.equal(odtRes.ok, true);
    assert.match(odtRes.content, /Windows端原生移植完成/);
  } finally {
    fs.rmSync(tmpDir, { recursive: true, force: true });
  }
});

test('resolveLocalFileUri handles Windows 2-slash, RFC 3-slash, and percent-encoded CJK file URIs', () => {
  assert.equal(resolveLocalFileUri('file://C:\\Users\\test\\shot-1.png'), 'C:\\Users\\test\\shot-1.png');
  assert.equal(resolveLocalFileUri('file://D:/temp/%E6%88%AA%E5%9B%BE.jpg'), 'D:/temp/截图.jpg');
  if (process.platform === 'win32') {
    assert.equal(resolveLocalFileUri('file:///C:/Users/test/shot-2.png'), 'C:\\Users\\test\\shot-2.png');
  }
});

test('resolveWindowsAgentApiTarget unwraps agentapi.bat into direct language_server.exe without cmd.exe shell', () => {
  const tmpDir = fs.mkdtempSync(path.join(os.tmpdir(), 'qq-agentapi-bat-'));
  try {
    const fakeLs = path.join(tmpDir, 'language_server.exe');
    const fakeBat = path.join(tmpDir, 'agentapi.bat');
    fs.writeFileSync(fakeLs, 'MZ-fake', 'utf8');
    fs.writeFileSync(fakeBat, `@echo off\r\n"${fakeLs}" agentapi %*\r\n`, 'utf8');

    const resolved = resolveWindowsAgentApiTarget(fakeBat);
    assert.equal(resolved.bin, fakeLs);
    assert.deepEqual(resolved.prefixArgs, ['agentapi']);
    assert.equal(resolved.shell, false);
  } finally {
    fs.rmSync(tmpDir, { recursive: true, force: true });
  }
});

test('syncLagrangeConfig and Windows NativeNtqqDaemon supervise Lagrange QR code -> online -> logout lifecycle', async () => {
  const tmpDir = fs.mkdtempSync(path.join(os.tmpdir(), 'qq-win-lagrange-'));
  const lagDir = path.join(tmpDir, 'lagrange');
  const cfgPath = path.join(tmpDir, 'config.json');
  const dataDir = path.join(tmpDir, 'data');
  fs.mkdirSync(lagDir, { recursive: true });
  fs.mkdirSync(dataDir, { recursive: true });

  const syncRes = syncLagrangeConfig({
    projectRoot: tmpDir,
    configPath: cfgPath,
    examplePath: path.join(PROJECT_ROOT, 'config.example.json'),
    lagrangeDir: lagDir,
    wsPortOverride: 3301,
  });
  assert.equal(syncRes.ok, true);
  assert.equal(syncRes.reverseWsEndpoint, 'ws://127.0.0.1:3301/onebot/v11/ws');

  // Mock headless Lagrange.OneBot worker script that writes qr-0.png, then logs Bot Uin & Login Success
  const mockLagScript = path.join(lagDir, 'mock-lagrange.mjs');
  fs.writeFileSync(
    mockLagScript,
    [
      `import fs from 'node:fs';`,
      `import path from 'node:path';`,
      `const png = Buffer.from('${TINY_PNG.toString('hex')}', 'hex');`,
      `fs.writeFileSync(path.join(process.cwd(), 'qr-0.png'), png);`,
      `console.log('[INFO] QrCode generated at qr-0.png');`,
      `setTimeout(() => {`,
      `  fs.writeFileSync(path.join(process.cwd(), 'keystore.json'), JSON.stringify({ Uin: 100000888 }));`,
      `  console.log('[INFO] Bot Uin: 100000888');`,
      `  console.log('[INFO] ReverseWebSocket Connected to ws://127.0.0.1:3301/onebot/v11/ws');`,
      `  console.log('[INFO] Bot Online - Login Success');`,
      `}, 450);`,
      `setInterval(() => {}, 1000);`,
    ].join('\n'),
    'utf8'
  );

  const cfg = JSON.parse(fs.readFileSync(cfgPath, 'utf8'));
  cfg._meta = { projectRoot: tmpDir, configPath: cfgPath, dataDir };

  const daemon = new NativeNtqqDaemon({
    config: cfg,
    host: '127.0.0.1',
    port: 0,
    token: 'win_daemon_test_tok_123456',
    platform: 'win32',
    projectRoot: tmpDir,
    lagrangeBin: mockLagScript,
  });

  const ep = await daemon.start();
  try {
    const base = `http://127.0.0.1:${ep.port}`;
    const headers = { 'x-qq-control-token': 'win_daemon_test_tok_123456' };

    const qrRes = await (await fetch(`${base}/api/ntqq/qrcode`, { method: 'POST', headers })).json();
    assert.equal(qrRes.ok, true);
    assert.equal(qrRes.engine, 'lagrange-win');
    assert.ok(qrRes.qr?.pngDataUrl?.startsWith('data:image/png;base64,') || qrRes.state === 'online');

    // Wait for mock worker login transition
    const deadline = Date.now() + 3000;
    let st = qrRes;
    while (st.state !== 'online' && Date.now() < deadline) {
      await new Promise((r) => setTimeout(r, 120));
      st = await (await fetch(`${base}/api/ntqq/status`, { headers })).json();
    }
    assert.equal(st.state, 'online');
    assert.equal(st.selfUin, '100000888');
    assert.equal(st.reverseWsConnected, true);

    const outRes = await (await fetch(`${base}/api/ntqq/logout`, { method: 'POST', headers })).json();
    assert.equal(outRes.state, 'logged_out');
    assert.equal(fs.existsSync(path.join(lagDir, 'keystore.json')), false);
  } finally {
    await daemon.stop();
    fs.rmSync(tmpDir, { recursive: true, force: true });
  }
});

test(
  'Native Windows WinCuaHelper.exe & AntigravityQQAgent.exe compile with built-in csc.exe and pass live self-tests',
  { skip: process.platform !== 'win32' },
  async () => {
    // 1. Test WinCuaHelper.exe installation & compilation into temp plugin dir
    const tmpCua = fs.mkdtempSync(path.join(os.tmpdir(), 'qq-win-cua-build-'));
    try {
      const targetCua = path.join(tmpCua, 'computer-use');
      const res = installComputerUsePlugin({
        srcCuaDir: SRC_CUA_DIR,
        targetCuaDir: targetCua,
        platform: 'win32',
      });
      assert.equal(res.installed, true);
      assert.equal(res.helperRebuilt, true);
      assert.equal(fs.existsSync(res.helperBinary), true);

      // Verify --status-once
      const statusRaw = execFileSync(res.helperBinary, ['--status-once'], {
        encoding: 'utf8',
        timeout: 5000,
        windowsHide: true,
      }).trim();
      const statusObj = JSON.parse(statusRaw);
      assert.equal(statusObj.ok, true);
      assert.equal(statusObj.platform, 'win32');
      assert.equal(statusObj.permissions.accessibility, true);

      // Verify NDJSON ping + list_windows
      const child = spawn(res.helperBinary, [], { stdio: ['pipe', 'pipe', 'pipe'], windowsHide: true });
      const lines = [];
      let buf = '';
      child.stdout.setEncoding('utf8');
      child.stdout.on('data', (chunk) => {
        buf += chunk;
        let idx;
        while ((idx = buf.indexOf('\n')) >= 0) {
          const line = buf.slice(0, idx).trim();
          buf = buf.slice(idx + 1);
          if (line) lines.push(JSON.parse(line));
        }
      });
      child.stdin.write(JSON.stringify({ id: 1, method: 'ping', params: {} }) + '\n');
      child.stdin.write(JSON.stringify({ id: 2, method: 'list_windows', params: { on_screen_only: false } }) + '\n');
      const deadline = Date.now() + 5000;
      while (lines.length < 2 && Date.now() < deadline) {
        await new Promise((r) => setTimeout(r, 40));
      }
      const exited = new Promise((resolve) => child.once('close', resolve));
      try { child.stdin.end(); } catch {}
      child.kill();
      await exited;
      assert.equal(lines.length, 2);
      assert.equal(lines[0].result.pong, true);
      assert.equal(lines[1].result.ok, true);
      assert.equal(Array.isArray(lines[1].result.windows), true);
    } finally {
      fs.rmSync(tmpCua, { recursive: true, force: true });
    }

    // 2. Compile and self-test AntigravityQQAgent.exe into temp output (safe even when user has Studio open!)
    const tmpExeDir = fs.mkdtempSync(path.join(os.tmpdir(), 'qq-win-studio-exe-'));
    try {
      const studioExe = path.join(tmpExeDir, 'AntigravityQQAgent.exe');
      const buildScript = path.join(PROJECT_ROOT, 'scripts', 'build-windows-app.ps1');
      execFileSync(
        'powershell.exe',
        ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', buildScript, '-OutExe', studioExe],
        {
          cwd: PROJECT_ROOT,
          timeout: 20_000,
          windowsHide: true,
          stdio: 'pipe',
        }
      );
      assert.equal(fs.existsSync(studioExe), true);

      const selfOut = execFileSync(studioExe, ['--self-test'], {
        cwd: PROJECT_ROOT,
        encoding: 'utf8',
        timeout: 5000,
        windowsHide: true,
      }).trim();
      const selfJson = JSON.parse(selfOut);
      assert.equal(selfJson.ok, true);
      assert.equal(selfJson.app, 'AntigravityQQAgent');
      assert.equal(selfJson.platform, 'win32');
    } finally {
      fs.rmSync(tmpExeDir, { recursive: true, force: true });
    }

    // 3. If official Windows QQNT is installed on this host, verify pure-Node PE64 wrapper.node shim detection
    const winQq = detectInstalledWinQQ();
    if (winQq.available) {
      assert.equal(winQq.engine, 'win-ntqq');
      assert.match(winQq.qua, /^V1_WIN_NQ_/);
      assert.match(winQq.appid, /^537\d{6}$/);
      const tmpShimDir = fs.mkdtempSync(path.join(os.tmpdir(), 'qq-win-ntqq-shim-'));
      try {
        const shimmed = ensureWindowsWrapperShim(winQq, tmpShimDir);
        assert.equal(fs.existsSync(shimmed), true);
      } finally {
        fs.rmSync(tmpShimDir, { recursive: true, force: true });
      }
    }
  }
);

test('isChatAllowed automatically authorizes Owner DM (private:<ownerQQ>) while keeping groups and non-owners fail-closed', () => {
  const cfg = deepMerge(DEFAULT_CONFIG, {
    ownerQQ: '100000001',
    allow: { groups: [], private: [] },
    deny: { groups: [], private: [] },
    allowAllWhenEmpty: false,
  });
  assert.equal(isChatAllowed(cfg, 'private:100000001'), true);
  assert.equal(isChatAllowed(cfg, 'private:100000002'), false);
  assert.equal(isChatAllowed(cfg, 'group:200000001'), false);

  const explicitlyDenied = deepMerge(cfg, {
    deny: { groups: [], private: ['100000001'] },
  });
  assert.equal(isChatAllowed(explicitlyDenied, 'private:100000001'), false);
});

test('Standalone waitForIdle detects turn completion from transcript.jsonl when agentapi metadata omits runState', async () => {
  const tmpAppData = fs.mkdtempSync(path.join(os.tmpdir(), 'qq-tx-idle-'));
  const convId = '11111111-2222-4333-8444-555555555555';
  const logsDir = path.join(tmpAppData, 'brain', convId, '.system_generated', 'logs');
  fs.mkdirSync(logsDir, { recursive: true });
  const compactPath = path.join(logsDir, 'transcript.jsonl');

  const cfg = deepMerge(DEFAULT_CONFIG, {
    ownerQQ: '100000001',
    allow: { groups: [], private: [] },
    _meta: { dbPath: ':memory:', dataDir: tmpAppData, personaPath: '' },
  });
  const mem = new CognitiveMemoryEngine(':memory:');

  // Simulate Windows language_server.exe agentapi get-conversation-metadata returning metadata WITHOUT runState
  const adapter = new AntigravityRuntimeAdapter({
    config: cfg,
    memoryEngine: mem,
    lsAddress: '',
    csrfToken: '',
    pollMs: 25,
    initialGraceMs: 5,
    execImpl: async (_bin, args) => {
      if (args[0] === 'get-conversation-metadata') {
        return {
          stdout: JSON.stringify({ response: { conversationMetadata: { metadata: { rootConversationId: convId } } } }),
          stderr: '',
        };
      }
      return { stdout: `${convId}\n`, stderr: '' };
    },
  });

  try {
    // Initially write in-progress turn (USER_INPUT + PLANNER_RESPONSE calling qq_send)
    fs.writeFileSync(
      compactPath,
      [
        JSON.stringify({ step_index: 0, type: 'USER_INPUT', status: 'DONE', content: 'hello' }),
        JSON.stringify({
          step_index: 1,
          type: 'PLANNER_RESPONSE',
          status: 'DONE',
          tool_calls: [{ name: 'mcp_qq-agent_qq-hub_qq_send', args: { chat_key: 'private:100000001', messages: '在呢' } }],
        }),
      ].join('\n') + '\n',
      'utf8'
    );

    setTimeout(() => {
      fs.appendFileSync(
        compactPath,
        [
          JSON.stringify({ step_index: 2, type: 'GENERIC', status: 'DONE', content: '{"ok":true}' }),
          JSON.stringify({ step_index: 3, type: 'PLANNER_RESPONSE', status: 'DONE', content: '' }),
        ].join('\n') + '\n',
        'utf8'
      );
    }, 60);

    const res = await adapter.waitForIdle(convId, {
      timeoutMs: 1500,
      pollMs: 25,
      turnIndex: 1,
      appDataDir: tmpAppData,
    });
    assert.equal(res.completed, true);
    assert.equal(res.state, 'RUN_STATE_IDLE_TRANSCRIPT');
  } finally {
    mem.close();
    fs.rmSync(tmpAppData, { recursive: true, force: true });
  }
});

test('AntigravityRuntimeAdapter falls back to non-as-user send-message to reuse the same conversation, and archives on hard failure', async () => {
  const cfg = deepMerge(DEFAULT_CONFIG, {
    ownerQQ: '100000001',
    allow: { groups: [], private: ['100000001'] },
    runtime: { archiveRetiredEpisodes: true },
    _meta: { dbPath: ':memory:', dataDir: os.tmpdir(), personaPath: '' },
  });
  const mem = new CognitiveMemoryEngine(':memory:');
  let newConvCount = 0;
  let plainSendCount = 0;
  let hardFailPlainSend = false;
  const archivedIds = [];

  const adapter = new AntigravityRuntimeAdapter({
    config: cfg,
    memoryEngine: mem,
    lsAddress: '127.0.0.1:9',
    csrfToken: 'mock-tok',
    fetchImpl: async (url, init) => {
      if (String(url).endsWith('/UpdateConversation')) {
        const body = JSON.parse(init.body);
        if (body?.annotations?.archived) archivedIds.push(body.conversationId);
        return { ok: true, status: 200, json: async () => ({}) };
      }
      return { ok: true, status: 200, json: async () => ({ state: { runState: 'RUN_STATE_IDLE' } }) };
    },
    pollMs: 10,
    initialGraceMs: 2,
    execImpl: async (_bin, args) => {
      if (args[0] === 'new-conversation') {
        newConvCount += 1;
        return { stdout: `00000000-0000-4000-8000-00000000000${newConvCount}\n`, stderr: '' };
      }
      if (args[0] === 'send-message') {
        if (args.includes('--as-user')) {
          throw new Error('--as-user can only be used by a sidecar');
        }
        if (hardFailPlainSend) {
          throw new Error('conversation not found');
        }
        plainSendCount += 1;
        return { stdout: '{"response":{"sendMessage":{}}}\n', stderr: '' };
      }
      return { stdout: '{"state":{"runState":"RUN_STATE_IDLE"}}', stderr: '' };
    },
  });

  try {
    mem.ingestMessage({ chatKey: 'private:100000001', msgId: '1', userId: '100000001', senderName: 'U', content: 'hi' });
    const t1 = await adapter.runChatTurn({
      chatKey: 'private:100000001',
      recentMessages: mem.getRecentMessages('private:100000001', { limit: 10 }),
      triggerSummary: 't1',
    });
    assert.equal(t1.reusedEpisode, false);
    assert.equal(newConvCount, 1);

    // Turn 2: --as-user fails, seamlessly falls back to plain send-message & REUSES same conversation!
    mem.ingestMessage({ chatKey: 'private:100000001', msgId: '2', userId: '100000001', senderName: 'U', content: '继续聊' });
    const t2 = await adapter.runChatTurn({
      chatKey: 'private:100000001',
      recentMessages: mem.getRecentMessages('private:100000001', { limit: 10 }),
      triggerSummary: 't2',
    });
    assert.equal(t2.ok, true);
    assert.equal(t2.reusedEpisode, true);
    assert.equal(t2.conversationId, t1.conversationId);
    assert.equal(newConvCount, 1);
    assert.equal(plainSendCount, 1);

    // Turn 3: If conversation itself was deleted, archives old conversation & rotates cleanly
    hardFailPlainSend = true;
    mem.ingestMessage({ chatKey: 'private:100000001', msgId: '3', userId: '100000001', senderName: 'U', content: '第三句' });
    const t3 = await adapter.runChatTurn({
      chatKey: 'private:100000001',
      recentMessages: mem.getRecentMessages('private:100000001', { limit: 10 }),
      triggerSummary: 't3',
    });
    assert.equal(t3.ok, true);
    assert.equal(t3.reusedEpisode, false);
    assert.equal(newConvCount, 2);
    assert.equal(archivedIds.includes(t1.conversationId), true);
  } finally {
    mem.close();
  }
});

test('Group member blacklist (deny.users) blocks @mentions, pokes, and DB ingestion from denied QQ IDs while allowing peers', async () => {
  const cfg = deepMerge(DEFAULT_CONFIG, {
    ownerQQ: '100000001',
    allow: { groups: ['200000001'], private: ['100000001', '999999999'] },
    deny: { groups: [], private: [], users: ['999999999'] },
    _meta: { dbPath: ':memory:', dataDir: os.tmpdir(), personaPath: '' },
  });

  assert.equal(isUserDenied(cfg, '999999999'), true);
  assert.equal(isUserDenied(cfg, '100000002'), false);
  assert.equal(isChatAllowed(cfg, 'private:999999999'), false);
  assert.equal(isChatAllowed(cfg, 'group:200000001'), true);

  const mem = new CognitiveMemoryEngine(':memory:');
  const wakes = [];
  const router = new SocialRouter({
    config: cfg,
    memoryEngine: mem,
    onWake: (ck, ctx) => wakes.push({ ck, ctx }),
  });

  // Blacklisted user @mention and poke in whitelisted group are completely ignored
  const blockedAt = router.handleIncomingMessage({
    chatKey: 'group:200000001',
    msgId: 'm1',
    userId: '999999999',
    senderName: 'SpamUser',
    isSelf: false,
    atSelf: true,
    content: '@ME 刷屏消息',
    tsMs: Date.now(),
  });
  assert.equal(blockedAt.accepted, false);
  assert.equal(blockedAt.reason, 'blacklisted_user');

  const blockedPoke = router.handlePoke({
    chatKey: 'group:200000001',
    userId: '999999999',
    targetId: '200000888',
    targetIsSelf: true,
    tsMs: Date.now(),
  });
  assert.equal(blockedPoke.accepted, false);

  // Normal member in same group still triggers normally
  const allowedAt = router.handleIncomingMessage({
    chatKey: 'group:200000001',
    msgId: 'm2',
    userId: '100000002',
    senderName: 'NormalPeer',
    isSelf: false,
    atSelf: true,
    content: '@ME 今天排练几点？',
    tsMs: Date.now(),
  });
  assert.equal(allowedAt.accepted, true);
  router.stopAll();
  mem.close();
});

test('5-layer Gateway runSelfCheck verifies live OneBot RPC, silent protocol offline, invalid group IDs, and mute state', async () => {
  const tmpDir = fs.mkdtempSync(path.join(os.tmpdir(), 'qq-selfcheck-'));
  const cfg = deepMerge(DEFAULT_CONFIG, {
    ownerQQ: '100000001',
    allow: { groups: ['200000001'], private: ['100000001'] },
    deny: { groups: [], private: [], users: [] },
    onebot: {
      transport: 'reverse-ws',
      reverseWs: { enabled: true, host: '127.0.0.1', port: 0, path: '/onebot/v11/ws', accessToken: '' },
    },
    control: { host: '127.0.0.1', port: 0 },
    _meta: {
      dbPath: path.join(tmpDir, 'mem.db'),
      dataDir: tmpDir,
      personaPath: '',
      projectRoot: tmpDir,
    },
  });

  let mockProtocolOnline = true;
  const mockRuntime = {
    runChatTurn: async () => ({ ok: true }),
    profileStats: {},
  };

  const gw = new QqBotGateway({
    config: cfg,
    runtimeAdapter: mockRuntime,
    logger: () => {},
  });

  try {
    // 1. Before Reverse WS connects -> onebot_bridge reports error
    const beforeWs = await gw.runSelfCheck({ autoHeal: false, probeNtqq: false });
    assert.equal(beforeWs.overall, 'error');
    assert.equal(beforeWs.checks.find((c) => c.id === 'onebot_bridge')?.status, 'error');

    // 2. Simulate active Reverse WS connection + live get_status RPC responder
    gw.reverseWs = {
      connected: true,
      callAction: async (action) => {
        if (action === 'get_status') return { online: mockProtocolOnline, good: mockProtocolOnline };
        return {};
      },
      stop: async () => {},
    };

    const healthy = await gw.runSelfCheck({ autoHeal: false, probeNtqq: false });
    assert.equal(healthy.overall, 'healthy');
    assert.equal(healthy.checks.length, 5);
    assert.equal(healthy.checks.every((c) => c.status === 'ok'), true);

    // 3. Silent MSF offline (WS connected, but get_status reports online=false) -> immediately caught as warning!
    mockProtocolOnline = false;
    const silentDrop = await gw.runSelfCheck({ autoHeal: false, probeNtqq: false });
    assert.equal(silentDrop.overall, 'warning');
    assert.equal(silentDrop.checks.find((c) => c.id === 'onebot_bridge')?.status, 'warn');

    // 4. Invalid short group ID '0' or global mute -> caught by router_policy check
    mockProtocolOnline = true;
    gw.config.allow.groups = ['0'];
    const badGrp = await gw.runSelfCheck({ autoHeal: false, probeNtqq: false });
    assert.equal(badGrp.overall, 'warning');
    assert.equal(badGrp.checks.find((c) => c.id === 'router_policy')?.status, 'warn');
  } finally {
    await gw.stop();
    fs.rmSync(tmpDir, { recursive: true, force: true });
  }
});

test('Multimodal QQ vision: PreToolUse allows ONLY current-conversation offloaded step media_<N> images while blocking all other read_file paths', () => {
  const convId = '0d4a0fa4-7dc9-41e4-a774-c3b804a3857c';
  const otherConvId = '11111111-2222-4333-8444-555555555555';
  const ctx = { managedInfo: { managed: true, chatKey: 'private:100000001' } };

  const validMediaPath = path.join(os.homedir(), '.gemini', 'antigravity', 'brain', convId, '.system_generated', 'steps', '11', 'media_0.jpg');
  const allowDirect = evaluatePreToolUse(
    {
      conversationId: convId,
      toolCall: { name: 'read_file', args: { Path: validMediaPath } },
    },
    ctx
  );
  assert.equal(allowDirect.decision, 'allow');

  // JSON-quoted argument format (as recorded in some protojson step wrappers)
  const allowQuoted = evaluatePreToolUse(
    {
      conversationId: convId,
      toolCall: { name: 'read_file', args: { Path: JSON.stringify(validMediaPath) } },
    },
    ctx
  );
  assert.equal(allowQuoted.decision, 'allow');

  // Must DENY reading another conversation's offloaded media
  const otherMediaPath = path.join(os.homedir(), '.gemini', 'antigravity', 'brain', otherConvId, '.system_generated', 'steps', '11', 'media_0.jpg');
  assert.equal(
    evaluatePreToolUse({ conversationId: convId, toolCall: { name: 'read_file', args: { Path: otherMediaPath } } }, ctx).decision,
    'deny'
  );

  // Must DENY reading transcript.jsonl inside the same conversation's .system_generated/logs
  const transcriptPath = path.join(os.homedir(), '.gemini', 'antigravity', 'brain', convId, '.system_generated', 'logs', 'transcript.jsonl');
  assert.equal(
    evaluatePreToolUse({ conversationId: convId, toolCall: { name: 'read_file', args: { Path: transcriptPath } } }, ctx).decision,
    'deny'
  );

  // Must DENY path traversal out of steps/
  const traversalPath = path.join(os.homedir(), '.gemini', 'antigravity', 'brain', convId, '.system_generated', 'steps', '11', '..', '..', '..', 'notes.md');
  assert.equal(
    evaluatePreToolUse({ conversationId: convId, toolCall: { name: 'read_file', args: { Path: traversalPath } } }, ctx).decision,
    'deny'
  );

  // Must DENY text-line slicing options on read_file
  assert.equal(
    evaluatePreToolUse({ conversationId: convId, toolCall: { name: 'read_file', args: { Path: validMediaPath, StartLine: 1 } } }, ctx).decision,
    'deny'
  );

  // Also verify NTQQ image ntMsgId & marketFaceElement sticker preservation
  const evt = ntRecordToOneBotEvent({
    msgId: '7722811603433000001',
    msgSeq: '42',
    chatType: 1,
    peerUid: 'u_test_peer',
    peerUin: '100000001',
    senderUid: 'u_test_peer',
    senderUin: '100000001',
    msgTime: '1798100000',
    elements: [
      {
        elementType: 2,
        elementId: '7722811603433173692',
        picElement: { fileName: 'cat.jpg', md5HexStr: '0d73ee41489a86afc786181139a31ddc', originImageUrl: '/download?appid=1406&fileid=abc', summary: '[动画表情]' },
      },
      {
        elementType: 11,
        marketFaceElement: { faceName: '[蹭蹭]' },
      },
    ],
  });
  assert.ok(evt);
  const parsed = parseOneBotMessage(evt, '200000009');
  assert.equal(parsed.media?.[0]?.ntMsgId, '7722811603433000001');
  assert.match(parsed.content, /\[图片:\[动画表情\]\]/);
  assert.match(parsed.content, /\[蹭蹭\]/);
});

test('Multimodal QQ voice & MP3 audio hearing: PTT conversion, MP3/WAV/SILK staging, and PreToolUse audio-inspect sandbox', async () => {
  const tmpDir = fs.mkdtempSync(path.join(os.tmpdir(), 'qq-audio-'));
  try {
    // 1. Verify elementType=4 pttElement -> OneBot record -> [语音 6s] with full metadata
    const pttEvt = ntRecordToOneBotEvent({
      msgId: '7722811603433999001',
      msgSeq: '88',
      chatType: 1,
      peerUid: 'u_peer_1',
      peerUin: '100000001',
      senderUid: 'u_peer_1',
      senderUin: '100000001',
      msgTime: '1798138000',
      elements: [
        {
          elementType: 4,
          elementId: '7722811603433999002',
          pttElement: {
            fileName: 'abcd1234.amr',
            filePath: path.join(tmpDir, 'abcd1234.amr'),
            md5HexStr: '0123456789abcdef0123456789abcdef',
            duration: 6,
            fileSize: '4096',
            formatType: 2,
          },
        },
      ],
    });
    assert.ok(pttEvt);
    const parsedVoice = parseOneBotMessage(pttEvt, '200000009');
    assert.equal(parsedVoice.content, '[语音 6s]');
    assert.equal(parsedVoice.media?.[0]?.type, 'audio');
    assert.equal(parsedVoice.media?.[0]?.duration, 6);
    assert.equal(parsedVoice.media?.[0]?.ntMsgId, '7722811603433999001');

    // 2. Verify WAV & MP3 native staging + PreToolUse audio-inspect capability guard
    assert.equal(isAudioFileName('春日影.mp3'), true);
    assert.equal(isAudioFileName('guitar_riff.wav'), true);
    assert.equal(isAudioFileName('report.pdf'), false);

    // Build minimal valid 0.1s 24kHz 16-bit mono WAV
    const pcmSamples = 2400;
    const wavBuf = Buffer.alloc(44 + pcmSamples * 2);
    wavBuf.write('RIFF', 0);
    wavBuf.writeUInt32LE(36 + pcmSamples * 2, 4);
    wavBuf.write('WAVEfmt ', 8);
    wavBuf.writeUInt32LE(16, 16);
    wavBuf.writeUInt16LE(1, 20);
    wavBuf.writeUInt16LE(1, 22);
    wavBuf.writeUInt32LE(24000, 24);
    wavBuf.writeUInt32LE(48000, 28);
    wavBuf.writeUInt16LE(2, 32);
    wavBuf.writeUInt16LE(16, 34);
    wavBuf.write('data', 36);
    wavBuf.writeUInt32LE(pcmSamples * 2, 40);

    const srcMp3 = path.join(tmpDir, 'song.mp3');
    fs.writeFileSync(srcMp3, Buffer.concat([Buffer.from('ID3\x04\x00\x00\x00\x00\x00\x00'), Buffer.alloc(256, 0x55)]));
    const stageDir = path.join(tmpDir, 'media', 'audio-inspect');
    const stagedMp3 = stageAudioForInspection(srcMp3, { stageDir, originalName: 'song.mp3' });
    assert.equal(stagedMp3.ok, true);
    assert.equal(stagedMp3.mimeType, 'audio/mpeg');
    assert.match(path.basename(stagedMp3.stagedPath), /^aud_[0-9a-f]{32}\.mp3$/);

    const srcWav = path.join(tmpDir, 'demo.wav');
    fs.writeFileSync(srcWav, wavBuf);
    const stagedWav = stageAudioForInspection(srcWav, { stageDir, originalName: 'demo.wav' });
    assert.equal(stagedWav.ok, true);
    assert.equal(stagedWav.mimeType, 'audio/wav');
    assert.equal(stagedWav.durationSec, 0.1);

    // PreToolUse ALLOWS staged aud_<hex>.mp3 (with optional AudioOptions)
    const ctx = { managedInfo: { managed: true, chatKey: 'private:100000001' }, dataDir: tmpDir };
    assert.equal(
      evaluatePreToolUse(
        {
          conversationId: 'conv-audio-1',
          toolCall: { name: 'read_file', args: { Path: stagedMp3.stagedPath, AudioOptions: { StartTime: 0, EndTime: 60000 } } },
        },
        ctx
      ).decision,
      'allow'
    );

    // PreToolUse DENIES arbitrary non-token file even inside audio-inspect or outside
    const rogueAudio = path.join(stageDir, 'secret.mp3');
    fs.writeFileSync(rogueAudio, 'nope');
    assert.equal(
      evaluatePreToolUse({ conversationId: 'conv-audio-1', toolCall: { name: 'read_file', args: { Path: rogueAudio } } }, ctx).decision,
      'deny'
    );
    assert.equal(
      evaluatePreToolUse({ conversationId: 'conv-audio-1', toolCall: { name: 'read_file', args: { Path: srcMp3 } } }, ctx).decision,
      'deny'
    );
    assert.equal(
      evaluatePreToolUse({ conversationId: 'conv-audio-1', toolCall: { name: 'read_file', args: { Path: stagedMp3.stagedPath, StartLine: 1 } } }, ctx).decision,
      'deny'
    );

    // 3. Verify Gateway handleMcpFile auto-delegates .mp3 attachments to handleMcpAudio
    const cfg = deepMerge(DEFAULT_CONFIG, {
      ownerQQ: '100000001',
      allow: { groups: [], private: ['100000001'] },
      _meta: { dbPath: path.join(tmpDir, 'gw.db'), dataDir: tmpDir, personaPath: '', projectRoot: tmpDir },
    });
    const gw = new QqBotGateway({
      config: cfg,
      runtimeAdapter: { runChatTurn: async () => ({ ok: true }), profileStats: {} },
      logger: () => {},
    });
    try {
      gw.memory.ingestMessage({
        chatKey: 'private:100000001',
        msgId: '99001',
        userId: '100000001',
        senderName: 'Owner',
        content: '[文件:song.mp3]',
        media: [{ type: 'file', name: 'song.mp3', localPath: srcMp3, fileSize: 266 }],
      });
      const viaFileAction = await gw.handleMcpFile({ chat_key: 'private:100000001', msg_id: '99001' });
      assert.equal(viaFileAction.ok, true);
      assert.equal(viaFileAction.kind, 'audio_file');
      assert.equal(viaFileAction.mimeType, 'audio/mpeg');
      assert.ok(fs.existsSync(viaFileAction.inspectPath));
    } finally {
      await gw.stop();
    }
  } finally {
    fs.rmSync(tmpDir, { recursive: true, force: true });
  }
});
