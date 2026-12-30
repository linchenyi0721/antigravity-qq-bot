import test from 'node:test';
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import path from 'node:path';
import os from 'node:os';
import fs from 'node:fs';
import { createQqHubMcpServer } from '../src/mcp/server.mjs';
import { CognitiveMemoryEngine } from '../src/memory/engine.mjs';
import { isChatAllowed, resolveEffectiveReplyToMsgId, SafeOneBotHttpClient } from '../src/qq/onebot-http.mjs';
import { QqBotGateway } from '../src/gateway/index.mjs';
import { deepMerge, DEFAULT_CONFIG, loadConfig, saveUserConfigPatch } from '../src/config.mjs';

test('Lean MCP server exposes exactly 5 tools under 1000 tokens total schema footprint', async () => {
  const cfg = deepMerge(DEFAULT_CONFIG, {
    allow: { groups: ['123456789'], private: [] },
    _meta: { dbPath: ':memory:', dataDir: os.tmpdir(), personaPath: '' },
  });
  const mem = new CognitiveMemoryEngine(':memory:');
  const { server, schemaTokensEst } = createQqHubMcpServer({
    config: cfg,
    memoryEngine: mem,
    controlToken: 'test_token_1234567890',
  });

  const list = server.listToolsPayload();
  assert.equal(list.length, 5);
  assert.deepEqual(
    list.map((t) => t.name),
    ['qq_send', 'qq_context', 'memory_recall', 'memory_mutate', 'qq_sleep_hint']
  );
  assert.equal(schemaTokensEst < 1000, true, `Expected <1000 schema tokens, got ${schemaTokensEst}`);

  // Round-trip memory_mutate + memory_recall through JSON-RPC handler
  const initResp = await server.handleMessage({ jsonrpc: '2.0', id: 1, method: 'initialize', params: { protocolVersion: '2025-03-26' } });
  assert.equal(initResp.result.serverInfo.name, 'qq-hub');

  const mutResp = await server.handleMessage({
    jsonrpc: '2.0',
    id: 2,
    method: 'tools/call',
    params: {
      name: 'memory_mutate',
      arguments: {
        chat_key: 'group:123456789',
        action: 'upsert_fact',
        entity_id: 'user:1001',
        kind: 'preference',
        content: '小明喜欢抹茶冰激凌',
        salience: 0.8,
      },
    },
  });
  const mutJson = JSON.parse(mutResp.result.content[0].text);
  assert.equal(mutJson.ok, true);

  const recResp = await server.handleMessage({
    jsonrpc: '2.0',
    id: 3,
    method: 'tools/call',
    params: {
      name: 'memory_recall',
      arguments: { chat_key: 'group:123456789', query: '抹茶', user_id: '1001' },
    },
  });
  const recJson = JSON.parse(recResp.result.content[0].text);
  assert.equal(recJson.ok, true);
  assert.match(recJson.facts[0].content, /抹茶/);

  mem.close();
});

test('MCP stdio subprocess speaks JSON-RPC 2.0 cleanly over stdin/stdout', async () => {
  const tmpDir = fs.mkdtempSync(path.join(os.tmpdir(), 'qq-mcp-test-'));
  const dbPath = path.join(tmpDir, 'memory.db');
  const child = spawn(process.execPath, [path.resolve('src/mcp/server.mjs')], {
    env: { ...process.env, QQ_BOT_DB_PATH: dbPath },
    stdio: ['pipe', 'pipe', 'pipe'],
  });

  const responses = [];
  let buf = '';
  child.stdout.setEncoding('utf8');
  child.stdout.on('data', (chunk) => {
    buf += chunk;
    let idx;
    while ((idx = buf.indexOf('\n')) >= 0) {
      const line = buf.slice(0, idx).trim();
      buf = buf.slice(idx + 1);
      if (line) responses.push(JSON.parse(line));
    }
  });

  child.stdin.write(JSON.stringify({ jsonrpc: '2.0', id: 10, method: 'initialize', params: {} }) + '\n');
  child.stdin.write(JSON.stringify({ jsonrpc: '2.0', id: 11, method: 'tools/list', params: {} }) + '\n');

  const deadline = Date.now() + 4000;
  while (responses.length < 2 && Date.now() < deadline) {
    await new Promise((r) => setTimeout(r, 30));
  }

  const exited = new Promise((resolve) => child.once('close', resolve));
  child.kill();
  await exited;
  fs.rmSync(tmpDir, { recursive: true, force: true });

  assert.equal(responses.length, 2);
  assert.equal(responses[0].id, 10);
  assert.equal(responses[1].result.tools.length, 5);
});

test('qq_send does not fall back to local client when Gateway RPC times out', async () => {
  const cfg = deepMerge(DEFAULT_CONFIG, {
    allow: { groups: [], private: [] },
    _meta: { dbPath: ':memory:', dataDir: os.tmpdir(), personaPath: '' },
  });
  const mem = new CognitiveMemoryEngine(':memory:');
  let localCalled = false;
  const fakeOneBot = {
    async sendMessages() {
      localCalled = true;
      return { ok: false, error: 'Refused: should never be called on timeout' };
    },
  };
  const { server } = createQqHubMcpServer({
    config: cfg,
    memoryEngine: mem,
    onebotClient: fakeOneBot,
    controlToken: 'test_token_1234567890',
    controlFetch: async () => {
      const err = new Error('The operation was aborted due to timeout');
      err.name = 'TimeoutError';
      throw err;
    },
  });

  const resp = await server.handleMessage({
    jsonrpc: '2.0',
    id: 21,
    method: 'tools/call',
    params: {
      name: 'qq_send',
      arguments: { chat_key: 'group:200000001', messages: ['hello'] },
    },
  });
  const parsed = JSON.parse(resp.result.content[0].text);
  assert.equal(localCalled, false);
  assert.equal(parsed.ok, false);
  assert.match(parsed.error, /timed out/i);
  mem.close();
});

test('SafeOneBotHttpClient.sendMessages returns structured error instead of throwing on RPC failure', async () => {
  const cfg = deepMerge(DEFAULT_CONFIG, {
    allow: { groups: ['200000001'], private: [] },
  });
  const client = new SafeOneBotHttpClient({
    config: cfg,
    wsActionCaller: async () => {
      throw new Error('OneBot WS action failed: retcode=500 Invalid argument');
    },
  });
  const res = await client.sendMessages({
    chatKey: 'group:200000001',
    messages: ['测试'],
    replyToMsgId: '100001',
  });
  assert.equal(res.ok, false);
  assert.match(res.error, /Invalid argument/);
});

test('qq_context action=image returns native MCP multimodal image content block', async () => {
  const cfg = deepMerge(DEFAULT_CONFIG, {
    allow: { groups: ['200000001'], private: [] },
    _meta: { dbPath: ':memory:', dataDir: os.tmpdir(), personaPath: '' },
  });
  const mem = new CognitiveMemoryEngine(':memory:');
  const fakeB64 = Buffer.from([0xff, 0xd8, 0xff, 0xe0, 0x00, 0x10]).toString('base64');
  const { server } = createQqHubMcpServer({
    config: cfg,
    memoryEngine: mem,
    controlToken: 'test_token_1234567890',
    controlFetch: async () => ({
      ok: true,
      async json() {
        return { ok: true, mimeType: 'image/jpeg', base64: fakeB64, bytes: 6, fileName: 'test.jpg' };
      },
    }),
  });

  const resp = await server.handleMessage({
    jsonrpc: '2.0',
    id: 31,
    method: 'tools/call',
    params: {
      name: 'qq_context',
      arguments: { chat_key: 'group:200000001', action: 'image', msg_id: '100031' },
    },
  });
  assert.equal(resp.result.isError, false);
  assert.equal(resp.result.content.length, 2);
  assert.equal(resp.result.content[0].type, 'text');
  assert.equal(resp.result.content[1].type, 'image');
  assert.equal(resp.result.content[1].mimeType, 'image/jpeg');
  assert.equal(resp.result.content[1].data, fakeB64);
  mem.close();
});

test('Gateway strictly ignores non-whitelisted group messages before DB ingestion', () => {
  const cfg = deepMerge(DEFAULT_CONFIG, {
    allow: { groups: ['200000001'], private: [] },
    _meta: { dbPath: ':memory:', dataDir: os.tmpdir(), personaPath: '', configPath: '' },
  });
  const mem = new CognitiveMemoryEngine(':memory:');
  const gw = new QqBotGateway({ config: cfg, memoryEngine: mem });

  gw.reverseWs.emit('message', {
    chatKey: 'group:900000009',
    msgId: '999',
    userId: '10001',
    senderName: '路人',
    isSelf: false,
    content: '不该被入库的消息',
    tsMs: Date.now(),
  });
  gw.reverseWs.emit('message', {
    chatKey: 'group:200000001',
    msgId: '1000',
    userId: '100000001',
    senderName: 'OwnerUser',
    isSelf: false,
    content: '白名单群消息',
    tsMs: Date.now(),
  });

  assert.equal(mem.getRecentMessages('group:900000009').length, 0);
  assert.equal(mem.getRecentMessages('group:200000001').length, 1);
  gw.router.stopAll();
  mem.close();
});

test('modelPinned prevents QQ_BOT_MODEL env var from reverting config.json model', () => {
  const tmpDir = fs.mkdtempSync(path.join(os.tmpdir(), 'qq-cfg-pin-'));
  const cfgPath = path.join(tmpDir, 'config.json');
  fs.writeFileSync(cfgPath, JSON.stringify({ runtime: { model: 'gemini-helium-high' } }), 'utf8');
  const prevEnv = process.env.QQ_BOT_MODEL;
  process.env.QQ_BOT_MODEL = 'gemini-helium-high';
  try {
    const initial = loadConfig(cfgPath);
    const updated = saveUserConfigPatch(initial, { runtime: { model: 'gemini-helium-low' } });
    assert.equal(updated.runtime.model, 'gemini-helium-low');
    assert.equal(updated.runtime.modelPinned, true);
    const reloaded = loadConfig(cfgPath);
    assert.equal(reloaded.runtime.model, 'gemini-helium-low');
  } finally {
    if (prevEnv === undefined) delete process.env.QQ_BOT_MODEL;
    else process.env.QQ_BOT_MODEL = prevEnv;
    fs.rmSync(tmpDir, { recursive: true, force: true });
  }
});

test('MCP qq_context and memory_recall enforce whitelist while bridging DM to shared whitelisted groups', async () => {
  const cfg = deepMerge(DEFAULT_CONFIG, {
    ownerQQ: '100000001',
    allow: { groups: ['200000001'], private: ['100000001'] },
    allowAllWhenEmpty: false,
    _meta: { dbPath: ':memory:', dataDir: os.tmpdir(), personaPath: '' },
  });
  const mem = new CognitiveMemoryEngine(':memory:');
  try {
    mem.ingestMessage({
      chatKey: 'group:200000001',
      msgId: '7000000000000000001',
      userId: '100000002',
      senderName: 'FriendUser',
      content: '[文件:示例课程表.xlsx]',
      media: [{ type: 'file', name: '示例课程表.xlsx' }],
    });
    mem.upsertFact({
      scope: 'group:200000001',
      entityId: 'user:100000002',
      kind: 'event',
      content: 'FriendUser在群里发了示例课程表格',
      salience: 0.85,
    });

    const { server } = createQqHubMcpServer({
      config: cfg,
      memoryEngine: mem,
      controlToken: 'test_token_1234567890',
    });

    // Non-whitelisted group is strictly denied
    const denied = await server.handleMessage({
      jsonrpc: '2.0',
      id: 41,
      method: 'tools/call',
      params: { name: 'qq_context', arguments: { chat_key: 'group:999999999', action: 'history' } },
    });
    assert.equal(JSON.parse(denied.result.content[0].text).ok, false);

    // Owner DM recall automatically searches shared group:200000001
    const dmRecall = await server.handleMessage({
      jsonrpc: '2.0',
      id: 42,
      method: 'tools/call',
      params: { name: 'memory_recall', arguments: { chat_key: 'private:100000001', query: '示例课程', include_raw_messages: true } },
    });
    const recData = JSON.parse(dmRecall.result.content[0].text);
    assert.equal(recData.ok, true);
    assert.equal(recData.facts.some((f) => /示例课程/.test(f.content) && f.scope === 'group:200000001'), true);
    assert.equal(recData.rawMessages.some((m) => m.msgId === '7000000000000000001' && m.chatKey === 'group:200000001'), true);

    // Owner DM message_detail resolves a group msg_id cleanly
    const dmDetail = await server.handleMessage({
      jsonrpc: '2.0',
      id: 43,
      method: 'tools/call',
      params: { name: 'qq_context', arguments: { chat_key: 'private:100000001', action: 'message_detail', msg_id: '7000000000000000001' } },
    });
    const detData = JSON.parse(dmDetail.result.content[0].text);
    assert.equal(detData.ok, true);
    assert.equal(detData.message.chatKey, 'group:200000001');
  } finally {
    mem.close();
  }
});

test('MCP server hot-reloads config.json on mtimeMs change without restart while keeping schema < 1000 tokens', async () => {
  const tmpDir = fs.mkdtempSync(path.join(os.tmpdir(), 'qq-mcp-hotreload-'));
  const cfgPath = path.join(tmpDir, 'config.json');
  const dbPath = path.join(tmpDir, 'memory.db');
  const prevEnv = process.env.QQ_BOT_CONFIG;
  process.env.QQ_BOT_CONFIG = cfgPath;

  fs.writeFileSync(
    cfgPath,
    JSON.stringify({
      allow: { groups: ['111111'], private: [] },
      allowAllWhenEmpty: false,
      memory: { dbPath },
    }, null, 2),
    'utf8'
  );

  const { server, memory, schemaTokensEst } = createQqHubMcpServer({
    controlToken: 'hotreload_token_123456',
  });

  try {
    assert.equal(schemaTokensEst < 1000, true, `Schema must stay under 1000 tokens, got ${schemaTokensEst}`);

    // Initially group:222222 is NOT in whitelist -> refused
    const before = await server.callToolDirect('qq_context', {
      chat_key: 'group:222222',
      action: 'history',
    });
    assert.equal(JSON.parse(before.content[0].text).ok, false);

    // Update config.json on disk to add group 222222 and bump mtime explicitly
    fs.writeFileSync(
      cfgPath,
      JSON.stringify({
        allow: { groups: ['111111', '222222'], private: [] },
        allowAllWhenEmpty: false,
        memory: { dbPath },
      }, null, 2),
      'utf8'
    );
    const future = new Date(Date.now() + 5000);
    fs.utimesSync(cfgPath, future, future);

    // Without restarting MCP server, group:222222 is now allowed!
    const after = await server.callToolDirect('qq_context', {
      chat_key: 'group:222222',
      action: 'history',
    });
    assert.equal(JSON.parse(after.content[0].text).ok, true);
  } finally {
    memory.close();
    if (prevEnv === undefined) delete process.env.QQ_BOT_CONFIG;
    else process.env.QQ_BOT_CONFIG = prevEnv;
    fs.rmSync(tmpDir, { recursive: true, force: true });
  }
});

test('resolveEffectiveReplyToMsgId strips robotic quote-replies in 1-on-1 DM and uninterrupted bottom group turns', () => {
  const mem = new CognitiveMemoryEngine(':memory:');
  try {
    assert.equal(typeof isChatAllowed, 'function');
    const dm = 'private:100001';
    mem.ingestMessage({ chatKey: dm, msgId: 'dm1', userId: '100001', senderName: 'U', content: '早些时候的话题', isSelf: false });
    mem.ingestMessage({ chatKey: dm, msgId: 'dm2', userId: '100001', senderName: 'U', content: '其实我留下来也行', isSelf: false });
    mem.ingestMessage({ chatKey: dm, msgId: 'dm3', userId: '100001', senderName: 'U', content: '哎', isSelf: false });
    mem.ingestMessage({ chatKey: dm, msgId: 'dm4', userId: '100001', senderName: 'U', content: '我拿不定主意', isSelf: false });

    // Latest 3 bubbles in DM -> stripped to null (plain bubble)
    assert.equal(resolveEffectiveReplyToMsgId(mem, dm, 'dm4'), null);
    assert.equal(resolveEffectiveReplyToMsgId(mem, dm, 'dm3'), null);
    assert.equal(resolveEffectiveReplyToMsgId(mem, dm, 'dm2'), null);
    // Reaching back 3+ human messages in DM -> preserved
    assert.equal(resolveEffectiveReplyToMsgId(mem, dm, 'dm1'), 'dm1');

    const grp = 'group:200001';
    mem.ingestMessage({ chatKey: grp, msgId: 'g1', userId: '101', senderName: 'A', content: '@ME 今晚吃啥', isSelf: false });
    // Uninterrupted at bottom of group chat -> stripped to null
    assert.equal(resolveEffectiveReplyToMsgId(mem, grp, 'g1'), null);

    // Another group member speaks in between -> quote-reply preserved to disambiguate
    mem.ingestMessage({ chatKey: grp, msgId: 'g2', userId: '102', senderName: 'B', content: '大家晚上好', isSelf: false });
    assert.equal(resolveEffectiveReplyToMsgId(mem, grp, 'g1'), 'g1');
    assert.equal(resolveEffectiveReplyToMsgId(mem, grp, 'g2'), null);
  } finally {
    mem.close();
  }
});

test('Merged-forward messages route via Gateway Reverse WS, support allowAnyChatType child records, and fall back to XML/Ark previews', async () => {
  const { ntRecordToOneBotEvent, MsgCache } = await import('../src/qq/native-ntqq/onebot-converter.mjs');
  const { parseOneBotMessage } = await import('../src/qq/text-utils.mjs');
  const { QqBotGateway } = await import('../src/gateway/index.mjs');

  const cache = new MsgCache();
  // 1) multiForwardMsgElement XML extraction + media persistence
  const xml = '<msg serviceID="35" m_resid="res_abc" m_fileName="fn_1"><item layout="1"><title>群聊的聊天记录</title><title>室友A: 今晚点烧烤吗</title><title>室友B: 点！加两串烤面筋</title><summary>查看2条转发消息</summary></item></msg>';
  const fwdEvt = ntRecordToOneBotEvent({
    msgId: '7725000000000000001',
    chatType: 1,
    peerUid: 'u_owner',
    peerUin: '100001',
    senderUin: '100001',
    senderUid: 'u_owner',
    msgTime: 1700000000,
    elements: [{ elementType: 16, multiForwardMsgElement: { xmlContent: xml, resId: 'res_abc' } }],
  }, { selfUin: '999999', msgCache: cache });
  const parsedFwd = parseOneBotMessage(fwdEvt, '999999');
  assert.match(parsedFwd.content, /\[转发消息 id=100001 \(群聊的聊天记录\)\]/);
  assert.equal(parsedFwd.media[0].type, 'forward');
  assert.equal(parsedFwd.media[0].ntMsgId, '7725000000000000001');
  assert.deepEqual(parsedFwd.media[0].previewLines, ['室友A: 今晚点烧烤吗', '室友B: 点！加两串烤面筋']);

  // 2) Child record inside getMultiMsg with non-1/2 chatType (e.g. chatType=8) succeeds when allowAnyChatType=true
  const childEvt = ntRecordToOneBotEvent({
    msgId: '7725000000000000002',
    chatType: 8,
    peerUid: 'multimsg',
    senderUin: '200002',
    sendNickName: '合租室友',
    msgTime: 1700000010,
    elements: [{ elementType: 1, textElement: { content: '水电费我交啦', atType: 0 } }],
  }, { selfUin: '999999', msgCache: cache, allowAnyChatType: true });
  assert.ok(childEvt);
  assert.equal(childEvt.raw_message, '水电费我交啦');

  // 3) Ark JSON merged forward (`com.tencent.multimsg`) & share card
  const arkFwdEvt = ntRecordToOneBotEvent({
    msgId: '7725000000000000003',
    chatType: 1,
    peerUid: 'u_owner',
    peerUin: '100001',
    senderUin: '100001',
    elements: [{
      elementType: 10,
      arkElement: {
        bytesData: JSON.stringify({
          app: 'com.tencent.multimsg',
          prompt: '[聊天记录]',
          meta: { detail: { source: '私聊的聊天记录', resid: 'ark_res_1', uniseq: 'u_1', news: [{ text: '甲: 明天几点起' }] } },
        }),
      },
    }],
  }, { selfUin: '999999', msgCache: cache });
  assert.equal(arkFwdEvt.message[0].type, 'forward');
  assert.deepEqual(arkFwdEvt.message[0].data.previewLines, ['甲: 明天几点起']);

  // 4) End-to-end MCP qq_context(action='forward') -> Gateway handleMcpForward -> Reverse WS RPC + preview fallback
  const mem = new CognitiveMemoryEngine(':memory:');
  const cfg = deepMerge(DEFAULT_CONFIG, {
    ownerQQ: '100001',
    allow: { groups: [], private: ['100001'] },
    control: { token: 'fwd_test_token_123456' },
    _meta: { dbPath: ':memory:', dataDir: os.tmpdir(), personaPath: '' },
  });
  mem.ingestMessage({
    chatKey: 'private:100001',
    msgId: '100001',
    userId: '100001',
    senderName: 'Owner',
    content: parsedFwd.content,
    media: parsedFwd.media,
  });

  let rpcShouldFail = false;
  const gw = new QqBotGateway({
    config: cfg,
    memoryEngine: mem,
    logger: () => {},
  });
  gw.onebotHttp.setWsActionCaller(async (action, params) => {
    if (action === 'get_forward_msg') {
      assert.equal(params.ntMsgId, '7725000000000000001');
      if (rpcShouldFail) throw new Error('Forward message not found in cache');
      return {
        handled: true,
        data: {
          messages: [
            { msgId: '100099', time: 1700000010, depth: 0, sender: { user_id: 200002, nickname: '合租室友' }, content: '今晚回来吃火锅！', hasImage: true },
            { msgId: '100100', time: 1700000020, depth: 1, sender: { user_id: 200003, nickname: '房东' }, content: '下个月免物业费' },
          ],
        },
      };
    }
    return { handled: false };
  });

  try {
    const { server } = createQqHubMcpServer({
      config: cfg,
      memoryEngine: mem,
      controlToken: 'fwd_test_token_123456',
      controlFetch: async (_url, init) => {
        const out = await gw.handleMcpForward(JSON.parse(init.body));
        return { ok: out.ok, status: out.ok ? 200 : 400, json: async () => out };
      },
    });

    const okRes = JSON.parse((await server.callToolDirect('qq_context', {
      chat_key: 'private:100001',
      action: 'forward',
      msg_id: '100001', // Also test msg_id alias when forward_id omitted!
    })).content[0].text);
    assert.equal(okRes.ok, true);
    assert.equal(okRes.count, 2);
    assert.match(okRes.lines[0], /合租室友\(u200002\).*今晚回来吃火锅！/);
    assert.match(okRes.lines[1], /↳ .*房东\(u200003\).*下个月免物业费/);

    // Simulate cache eviction -> falls back cleanly to stored XML preview lines!
    rpcShouldFail = true;
    const fbRes = JSON.parse((await server.callToolDirect('qq_context', {
      chat_key: 'private:100001',
      action: 'forward',
      forward_id: '100001',
    })).content[0].text);
    assert.equal(fbRes.ok, true);
    assert.equal(fbRes.previewOnly, true);
    assert.deepEqual(fbRes.lines, ['室友A: 今晚点烧烤吗', '室友B: 点！加两串烤面筋']);
  } finally {
    gw.router.stopAll();
    mem.close();
  }
});

test('Multimodal QQ video watching: NTQQ videoElement conversion, MP4/WebM staging, PreToolUse video-inspect sandbox, and MCP < 1000 tokens', async () => {
  const { ntRecordToOneBotEvent, MsgCache } = await import('../src/qq/native-ntqq/onebot-converter.mjs');
  const { parseOneBotMessage } = await import('../src/qq/text-utils.mjs');
  const { evaluatePreToolUse } = await import('../src/hooks/pre-tool-guard.mjs');
  const { QqBotGateway } = await import('../src/gateway/index.mjs');

  const tmpDir = fs.mkdtempSync(path.join(os.tmpdir(), 'qq-video-test-'));
  try {
    // 1) Minimal valid ISO-BMFF MP4 header (`00 00 00 18 ftyp mp42 ...`)
    const fakeMp4Path = path.join(tmpDir, 'clip.mp4');
    const mp4Buf = Buffer.alloc(64);
    mp4Buf.writeUInt32BE(24, 0);
    mp4Buf.write('ftypmp42', 4, 'ascii');
    fs.writeFileSync(fakeMp4Path, mp4Buf);

    // 2) NTQQ elementType === 5 (videoElement) -> OneBot video segment -> [视频 12s]
    const cache = new MsgCache();
    const vidEvt = ntRecordToOneBotEvent({
      msgId: '7725080000000000099',
      chatType: 1,
      peerUid: 'u_owner',
      peerUin: '100001',
      senderUin: '100001',
      senderUid: 'u_owner',
      msgTime: 1700000100,
      elements: [{
        elementId: '7725080000000000098',
        elementType: 5,
        videoElement: {
          fileName: 'a1b2c3d4e5f60718293a4b5c6d7e8f90.mp4',
          videoMd5: 'a1b2c3d4e5f60718293a4b5c6d7e8f90',
          fileTime: 12,
          fileSize: '64',
          filePath: '',
          thumbPath: new Map([[0, path.join(tmpDir, 'thumb_0.png')]]),
        },
      }],
    }, { selfUin: '999999', msgCache: cache });

    assert.ok(vidEvt);
    assert.equal(vidEvt.message[0].type, 'video');
    assert.match(vidEvt.raw_message, /\[CQ:video,file=a1b2c3d4e5f60718293a4b5c6d7e8f90\.mp4\]/);

    const parsedVid = parseOneBotMessage(vidEvt, '999999');
    assert.equal(parsedVid.content, '[视频 12s]');
    assert.equal(parsedVid.media[0].type, 'video');
    assert.equal(parsedVid.media[0].duration, 12);
    assert.equal(parsedVid.media[0].ntMsgId, '7725080000000000099');
    assert.equal(parsedVid.media[0].elementId, '7725080000000000098');

    // 3) End-to-end Gateway handleMcpVideo + qq_context(action='video')
    const mem = new CognitiveMemoryEngine(':memory:');
    const cfg = deepMerge(DEFAULT_CONFIG, {
      ownerQQ: '100001',
      allow: { groups: [], private: ['100001'] },
      control: { token: 'vid_test_token_123456' },
      _meta: { dbPath: ':memory:', dataDir: tmpDir, personaPath: '' },
    });
    mem.ingestMessage({
      chatKey: 'private:100001',
      msgId: '100001',
      userId: '100001',
      senderName: 'Owner',
      content: parsedVid.content,
      media: parsedVid.media,
    });

    const gw = new QqBotGateway({ config: cfg, memoryEngine: mem, logger: () => {} });
    gw.onebotHttp.setWsActionCaller(async (action, params) => {
      if (action === 'get_msg_video') {
        assert.equal(params.ntMsgId, '7725080000000000099');
        return { handled: true, data: { ok: true, localPath: fakeMp4Path, duration: 12, sizeBytes: 64 } };
      }
      return { handled: false };
    });

    try {
      const { server, schemaTokensEst } = createQqHubMcpServer({
        config: cfg,
        memoryEngine: mem,
        controlToken: 'vid_test_token_123456',
        controlFetch: async (url, init) => {
          const body = JSON.parse(init.body);
          const out = String(url).endsWith('/api/mcp/file')
            ? await gw.handleMcpFile(body)
            : (String(url).endsWith('/api/mcp/forward')
              ? await gw.handleMcpForward(body)
              : await gw.handleMcpVideo(body));
          return { ok: out.ok, status: out.ok ? 200 : 400, json: async () => out };
        },
      });
      assert.equal(server.listToolsPayload().length, 5);
      assert.equal(schemaTokensEst < 1000, true, `Expected schema < 1000 tokens, got ${schemaTokensEst}`);

      const vidRes = JSON.parse((await server.callToolDirect('qq_context', {
        chat_key: 'private:100001',
        action: 'video',
        msg_id: '100001',
      })).content[0].text);
      assert.equal(vidRes.ok, true);
      assert.equal(vidRes.mimeType, 'video/mp4');
      assert.equal(vidRes.durationSec, 12);
      assert.match(vidRes.inspectPath, /video-inspect[\\/]vid_[0-9a-f]{32}\.mp4$/);
      assert.equal(fs.existsSync(vidRes.inspectPath), true);

      // Polymorphic action='file' also resolves [视频] AND historical [转发消息] seamlessly
      // (ensuring zero-restart compatibility even when an existing stdio MCP schema is cached!)
      const vidViaFile = JSON.parse((await server.callToolDirect('qq_context', {
        chat_key: 'private:100001',
        action: 'file',
        msg_id: '100001',
      })).content[0].text);
      assert.equal(vidViaFile.ok, true);
      assert.equal(vidViaFile.kind, 'video');
      assert.equal(fs.existsSync(vidViaFile.inspectPath), true);

      mem.ingestMessage({
        chatKey: 'private:100001',
        msgId: '100002',
        userId: '100001',
        senderName: 'Owner',
        content: '[转发消息 id=100002]',
        media: null,
      });
      gw.onebotHttp.setWsActionCaller(async (action) => {
        if (action === 'get_forward_msg') {
          return {
            handled: true,
            data: { messages: [{ msgId: '9001', time: 1700000200, sender: { nickname: 'Alice', user_id: 20002 }, content: '测试合并转发直读' }] },
          };
        }
        return { handled: false };
      });
      const fwdViaFile = JSON.parse((await server.callToolDirect('qq_context', {
        chat_key: 'private:100001',
        action: 'file',
        msg_id: '100002',
      })).content[0].text);
      assert.equal(fwdViaFile.ok, true);
      assert.equal(fwdViaFile.count, 1);
      assert.match(fwdViaFile.lines[0], /测试合并转发直读/);

      // 4) PreToolUse sandbox allows read_file(Path=inspectPath, VideoOptions={FPS:0.5})
      //    and hard-blocks arbitrary host .mp4 files or StartLine/DocumentOptions!
      const allowRead = evaluatePreToolUse({
        conversationId: 'conv-vid-test-123456',
        lastUserInput: '[PROTOCOL]\nchat_key=private:100001\n',
        toolCall: { name: 'read_file', args: { Path: vidRes.inspectPath, VideoOptions: { FPS: 0.5 } } },
      }, { config: cfg, dataDir: tmpDir });
      assert.equal(allowRead.decision, 'allow');

      const denyHostMp4 = evaluatePreToolUse({
        conversationId: 'conv-vid-test-123456',
        lastUserInput: '[PROTOCOL]\nchat_key=private:100001\n',
        toolCall: { name: 'read_file', args: { Path: fakeMp4Path } },
      }, { config: cfg, dataDir: tmpDir });
      assert.equal(denyHostMp4.decision, 'deny');

      const denyWrongOpt = evaluatePreToolUse({
        conversationId: 'conv-vid-test-123456',
        lastUserInput: '[PROTOCOL]\nchat_key=private:100001\n',
        toolCall: { name: 'read_file', args: { Path: vidRes.inspectPath, StartLine: 1 } },
      }, { config: cfg, dataDir: tmpDir });
      assert.equal(denyWrongOpt.decision, 'deny');

      const denyHeavyVideoOpt = evaluatePreToolUse({
        conversationId: 'conv-vid-test-123456',
        lastUserInput: '[PROTOCOL]\nchat_key=private:100001\n',
        toolCall: { name: 'read_file', args: { Path: vidRes.inspectPath, VideoOptions: { MediaResolution: 'high', FPS: 2 } } },
      }, { config: cfg, dataDir: tmpDir });
      assert.equal(denyHeavyVideoOpt.decision, 'deny');
      assert.match(denyHeavyVideoOpt.reason, /Video guardrail/);
    } finally {
      gw.router.stopAll();
      mem.close();
    }
  } finally {
    fs.rmSync(tmpDir, { recursive: true, force: true });
  }
});
