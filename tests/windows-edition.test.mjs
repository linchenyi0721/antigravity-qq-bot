import test from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync, spawn } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createZipBuffer, extractFileContent } from '../src/qq/file-parser.mjs';
import { isChatAllowed, isUserDenied } from '../src/qq/onebot-http.mjs';
import { SocialRouter } from '../src/qq/social-router.mjs';
import { QqBotGateway } from '../src/gateway/index.mjs';
import { resolveLocalFileUri } from '../src/qq/native-ntqq/onebot-converter.mjs';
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
