import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import test from 'node:test';
import { loadConfig } from '../src/config.mjs';
import { QqBotGateway, isExplicitVoiceRequestText } from '../src/gateway/index.mjs';
import { createQqHubMcpServer } from '../src/mcp/server.mjs';
import { buildNtPttElementFromPath, oneBotSegmentsToNtElements } from '../src/qq/native-ntqq/onebot-converter.mjs';
import {
  cleanTextForTts,
  computeWaveAmplitudes,
  encodeAudioFileToTencentSilk,
  synthesizeGptSovitsAudio,
} from '../src/qq/tts-engine.mjs';

test('TTS voice sanitization, 24-bar PCM waveAmplitudes, and NTQQ 9.9.37 NodePttElement schema', () => {
  const cleaned = cleanTextForTts('**你好呀** ♪（轻笑）我是千早爱音 ☆ https://example.com/a [CQ:at,qq=10001] 今天一起练琴吧！');
  assert.equal(cleaned, '你好呀 我是千早爱音 今天一起练琴吧！');

  // Construct synthetic 24kHz 16-bit PCM with silence then loud sine wave
  const samples = 24000; // 1.0s
  const pcm = Buffer.alloc(samples * 2);
  for (let i = 0; i < samples; i += 1) {
    const val = i < 6000 ? 0 : Math.round(Math.sin(i * 0.12) * 18000);
    pcm.writeInt16LE(val, i * 2);
  }
  const waves = computeWaveAmplitudes(pcm, 24);
  assert.equal(waves.length, 24);
  assert.ok(waves[0] <= 12, 'Leading silence bar should be low');
  assert.ok(waves[12] >= 75, 'Active speech bar should be high');
  assert.ok(waves.every((w) => Number.isInteger(w) && w >= 8 && w <= 96));

  // Verify NodePttElement 23-field schema for Tencent \x02#!SILK_V3
  const tmpDir = fs.mkdtempSync(path.join(os.tmpdir(), 'qq-ptt-test-'));
  try {
    const silkFile = path.join(tmpDir, 'sample.amr');
    const fakeSilk = Buffer.concat([Buffer.from('\x02#!SILK_V3', 'binary'), Buffer.alloc(640, 0x3a)]);
    fs.writeFileSync(silkFile, fakeSilk);

    const el = buildNtPttElementFromPath(silkFile, { duration: 4, waveAmplitudes: waves });
    assert.ok(el);
    assert.equal(el.elementType, 4);
    assert.equal(el.pttElement.formatType, 1);
    assert.equal(el.pttElement.voiceType, 1);
    assert.equal(el.pttElement.duration, 4);
    assert.equal(el.pttElement.storeID, 0);
    assert.deepEqual(el.pttElement.otherBusinessInfo, { aiVoiceType: 0 });
    assert.equal(el.pttElement.waveAmplitudes.length, 24);

    // Ensure mixed [reply, text, record] isolates pttElement as standalone elementType=4 for QQNT compatibility
    const ntEls = oneBotSegmentsToNtElements([
      { type: 'text', data: { text: 'should not mix into ptt packet' } },
      { type: 'record', data: { path: silkFile, duration: 4, waveAmplitudes: waves } },
    ]);
    assert.equal(ntEls.length, 1);
    assert.equal(ntEls[0].elementType, 4);
  } finally {
    try { fs.rmSync(tmpDir, { recursive: true, force: true }); } catch {}
  }
});

test('On-demand voice trigger gate, outbound secret block before TTS, GPT-SoVITS synthesis, and MCP < 1000 tokens', async () => {
  assert.equal(isExplicitVoiceRequestText('爱音发个语音听听'), true);
  assert.equal(isExplicitVoiceRequestText('来，说句话给我听'), true);
  assert.equal(isExplicitVoiceRequestText('能唱一句迷星叫吗'), true);
  assert.equal(isExplicitVoiceRequestText('今天晚饭吃什么好呢'), false);

  const tmpDir = fs.mkdtempSync(path.join(os.tmpdir(), 'qq-voice-gw-'));
  try {
    const cfgPath = path.join(tmpDir, 'config.json');
    fs.writeFileSync(cfgPath, JSON.stringify({
      ownerQQ: '10001',
      allow: { groups: ['20001'], private: ['10001'] },
      tts: {
        enabled: true,
        triggerMode: 'on-demand',
        provider: 'windows-sapi',
      },
    }), 'utf8');
    const cfg = loadConfig(cfgPath);

    // Verify MCP server still exposes exact 5 tools under 1000 tokens with voice_text added
    const mcp = createQqHubMcpServer({ config: cfg, controlToken: 'unit_test_control_secret_token_123456' });
    assert.equal(mcp.server.listToolsPayload().length, 5);
    assert.ok(mcp.schemaTokensEst < 1000, `Expected < 1000 tokens, got ${mcp.schemaTokensEst}`);
    mcp.memory.close();

    // Build tiny valid 24kHz 16-bit mono WAV for mock GPT-SoVITS test
    const pcmSamples = 12000; // 0.5s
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

    const sovitsRes = await synthesizeGptSovitsAudio(
      '你好，我是千早爱音',
      { endpoint: 'http://127.0.0.1:9880', refAudioPath: 'D:\\ref\\anon.wav', promptText: '测试' },
      {
        fetchImpl: async (url, init) => {
          assert.equal(url, 'http://127.0.0.1:9880/tts');
          const parsed = JSON.parse(init.body);
          assert.equal(parsed.ref_audio_path, 'D:\\ref\\anon.wav');
          return new Response(wavBuf, { status: 200, headers: { 'content-type': 'audio/wav' } });
        },
      }
    );
    assert.equal(sovitsRes.ext, '.wav');

    const wavFile = path.join(tmpDir, 'mock.wav');
    const silkOut = path.join(tmpDir, 'mock.amr');
    fs.writeFileSync(wavFile, wavBuf);
    const enc = await encodeAudioFileToTencentSilk(wavFile, silkOut);
    assert.equal(enc.ok, true);
    const silkHead = fs.readFileSync(silkOut).subarray(0, 10);
    assert.equal(silkHead[0], 0x02);
    assert.equal(silkHead.subarray(1, 10).toString('ascii'), '#!SILK_V3');

    // Gateway policy check:
    // 1) Blocks secret in voice_text BEFORE TTS
    // 2) Downgrades unprompted voice_text to plain text in 'on-demand' mode
    const sentPayloads = [];
    const gw = new QqBotGateway({ config: cfg, logger: () => {} });
    gw.onebotHttp.addSecret('SUPER_SECRET_TOKEN_99887766');
    gw.onebotHttp.setWsActionCaller(async (action, params) => {
      sentPayloads.push({ action, params });
      return { handled: true, data: { message_id: 777 } };
    });

    try {
      const blocked = await gw.handleMcpSend({
        chat_key: 'private:10001',
        voice_text: '我的密钥是 SUPER_SECRET_TOKEN_99887766',
      });
      assert.equal(blocked.ok, false);
      assert.equal(blocked.blockedBySecurity, true);
      assert.equal(sentPayloads.length, 0);

      // Normal message without voice request -> downgrades voice_text to text bubble
      gw.memory.ingestMessage({
        chatKey: 'private:10001',
        msgId: '101',
        userId: '10001',
        senderName: '主人',
        isSelf: false,
        content: '爱音今天天气真不错',
      });
      const downgraded = await gw.handleMcpSend({
        chat_key: 'private:10001',
        voice_text: '是呀，最适合去逛街啦',
      });
      assert.equal(downgraded.ok, true);
      assert.equal(Boolean(downgraded.sentVoice), false);
      assert.equal(sentPayloads.length, 1);
      assert.equal(sentPayloads[0].params.message[0].type, 'text');

      // Explicit voice request + LLM only passing `messages` (no `voice_text`) -> auto-upgrades to native QQ voice bar!
      gw.memory.ingestMessage({
        chatKey: 'private:10001',
        msgId: '102',
        userId: '10001',
        senderName: '主人',
        isSelf: false,
        content: '爱音发个语音听听',
      });
      const autoUpgraded = await gw.handleMcpSend({
        chat_key: 'private:10001',
        messages: '你好呀！我是千早爱音！',
      });
      assert.equal(autoUpgraded.ok, true);
      assert.equal(autoUpgraded.sentVoice, true);
      assert.equal(sentPayloads.length, 2);
      assert.equal(sentPayloads[1].params.message[0].type, 'record');

      // Next normal turn AFTER bot already replied with voice -> MUST NOT leak old voice trigger!
      gw.memory.ingestMessage({
        chatKey: 'private:10001',
        msgId: '103',
        userId: '10001',
        senderName: '主人',
        isSelf: false,
        content: '今天晚饭吃什么好呢',
      });
      const nextNormalTurn = await gw.handleMcpSend({
        chat_key: 'private:10001',
        messages: '去吃抹茶芭菲吧',
      });
      assert.equal(nextNormalTurn.ok, true);
      assert.equal(Boolean(nextNormalTurn.sentVoice), false);
      assert.equal(sentPayloads.length, 3);
      assert.equal(sentPayloads[2].params.message[0].type, 'text');
    } finally {
      await gw.stop();
    }
  } finally {
    try { fs.rmSync(tmpDir, { recursive: true, force: true }); } catch {}
  }
});
