// Zero-npm-dependency QQ Native Voice (PTT) Synthesizer & Tencent SILK_V3 Encoder.
// Supports:
//   1. 'edge-neural' (Default, 0 API key): Pure-Node RFC 6455 TLS WebSocket to Microsoft Edge Neural TTS
//      (zh-CN-XiaoyiNeural lively teen girl voice, XiaoxiaoNeural, XiaoshuangNeural, ja-JP-NanamiNeural)
//   2. 'gpt-sovits': Local/remote GPT-SoVITS v1/v2 API (http://127.0.0.1:9880) for Chihaya Anon voice cloning!
//   3. 'openai-tts': OpenAI / SiliconFlow / Fish-Speech / CosyVoice compatible /v1/audio/speech endpoint
//   4. 'windows-sapi': Offline Windows System.Speech fallback
// Encodes synthesized audio -> 24kHz 16-bit mono PCM (ffmpeg / WAV parser) -> 24-bar waveAmplitudes + Tencent \x02#!SILK_V3 (.amr) via pysilk.

import crypto from 'node:crypto';
import { execFile } from 'node:child_process';
import fs from 'node:fs';
import https from 'node:https';
import os from 'node:os';
import path from 'node:path';
import { promisify } from 'node:util';
import { buildCleanSubprocessEnv, resolvePythonCommand } from './file-parser.mjs';
import { mdToPlain } from './text-utils.mjs';

const execFileAsync = promisify(execFile);

export const EDGE_VOICE_PRESETS = Object.freeze([
  { id: 'zh-CN-XiaoyiNeural', label: '晓伊 · 元气活泼少女音（推荐 · 最贴近高中女生感）' },
  { id: 'zh-CN-XiaoxiaoNeural', label: '晓晓 · 自然清亮少女音（吐字细腻自然）' },
  { id: 'zh-CN-XiaoshuangNeural', label: '晓双 · 灵动甜美萌系音' },
  { id: 'ja-JP-NanamiNeural', label: '七海 · 日系动漫少女音（适合日语台词）' },
]);

const EDGE_TRUSTED_TOKEN = '6A5AA1D4EAFF4E9FB37E23D68491D6F4';
const EDGE_GEC_VERSION = '1-143.0.3650.75';

/**
 * Strips decorative symbols (♪, ☆, ★, emojis, stage directions, URLs) that TTS engines
 * would awkwardly read out loud ("五角星", "音符"), preserving natural spoken sentences.
 */
export function cleanTextForTts(rawText, { maxChars = 260 } = {}) {
  let s = mdToPlain(String(rawText ?? ''));
  // Remove CQ codes & URLs
  s = s.replace(/\[CQ:[^\]]+\]/g, '');
  s = s.replace(/https?:\/\/\S+/gi, '');
  // Remove parenthetical stage/action descriptions like （轻笑） (挠头) *叹气*
  s = s.replace(/（[^）]{1,14}）/g, '');
  s = s.replace(/\([^)]{1,14}\)/g, '');
  s = s.replace(/\*[^*]{1,16}\*/g, '');
  // Remove decorative music notes, stars, hearts, kaomoji symbols
  s = s.replace(/[♪♫♬♩☆★✦✧♡♥❤✨🌙🌸🐾⚡🔥💫🎉🎊]/g, ' ');
  // Remove surrogate-pair emojis so TTS doesn't read emoji names aloud
  s = s.replace(/[\uD800-\uDBFF][\uDC00-\uDFFF]/g, ' ');
  s = s.replace(/\s+/g, ' ').trim();
  if (s.length > maxChars) {
    s = s.slice(0, maxChars).replace(/[，、；,\s]+$/, '') + '。';
  }
  return s;
}

function makeSecMsGec(nowMs = Date.now()) {
  const ticks = Math.floor(nowMs / 1000) + 11644473600;
  const rounded = ticks - (ticks % 300);
  return crypto
    .createHash('sha256')
    .update(`${rounded}0000000${EDGE_TRUSTED_TOKEN}`, 'ascii')
    .digest('hex')
    .toUpperCase();
}

function buildClientWsFrame(opcode, payloadBuf) {
  const mask = crypto.randomBytes(4);
  const len = payloadBuf.length;
  let hdr;
  if (len < 126) {
    hdr = Buffer.alloc(6);
    hdr[0] = 0x80 | opcode;
    hdr[1] = 0x80 | len;
    mask.copy(hdr, 2);
  } else if (len < 65536) {
    hdr = Buffer.alloc(8);
    hdr[0] = 0x80 | opcode;
    hdr[1] = 0x80 | 126;
    hdr.writeUInt16BE(len, 2);
    mask.copy(hdr, 4);
  } else {
    hdr = Buffer.alloc(14);
    hdr[0] = 0x80 | opcode;
    hdr[1] = 0x80 | 127;
    hdr.writeBigUInt64BE(BigInt(len), 2);
    mask.copy(hdr, 10);
  }
  const masked = Buffer.allocUnsafe(len);
  for (let i = 0; i < len; i += 1) {
    masked[i] = payloadBuf[i] ^ mask[i & 3];
  }
  return Buffer.concat([hdr, masked]);
}

function escapeXml(s) {
  return String(s).replace(/[&<>'"]/g, (c) => (
    { '&': '&amp;', '<': '&lt;', '>': '&gt;', "'": '&apos;', '"': '&quot;' }[c]
  ));
}

/**
 * Pure-Node RFC 6455 TLS WebSocket client for Microsoft Edge Neural TTS (0 external packages).
 * Returns MP3 Buffer (24kHz 48kbps mono).
 */
export function synthesizeEdgeNeuralMp3(text, {
  voice = 'zh-CN-XiaoyiNeural',
  rate = '+4%',
  pitch = '+5Hz',
  timeoutMs = 15_000,
} = {}) {
  const cleanVoice = /^[A-Za-z0-9-]+$/.test(String(voice || '').trim())
    ? String(voice).trim()
    : 'zh-CN-XiaoyiNeural';
  const cleanRate = /^[+-]?\d{1,3}%$/.test(String(rate || '').trim()) ? String(rate).trim() : '+4%';
  const cleanPitch = /^[+-]?\d{1,3}(Hz|st|%)$/i.test(String(pitch || '').trim()) ? String(pitch).trim() : '+5Hz';
  const xmlLang = cleanVoice.startsWith('ja-') ? 'ja-JP' : (cleanVoice.startsWith('en-') ? 'en-US' : 'zh-CN');

  const reqId = crypto.randomUUID().replace(/-/g, '');
  const gec = makeSecMsGec();
  const muid = crypto.randomBytes(16).toString('hex').toUpperCase();
  const wsKey = crypto.randomBytes(16).toString('base64');
  const wsPath = `/tts/cognitiveservices/websocket/v1?Ocp-Apim-Subscription-Key=${EDGE_TRUSTED_TOKEN}&Sec-MS-GEC=${gec}&Sec-MS-GEC-Version=${EDGE_GEC_VERSION}&ConnectionId=${reqId}`;

  return new Promise((resolve, reject) => {
    let settled = false;
    let socketRef = null;
    const done = (err, data) => {
      if (settled) return;
      settled = true;
      clearTimeout(timer);
      try { socketRef?.destroy(); } catch {}
      if (err) reject(err);
      else resolve(data);
    };

    const timer = setTimeout(() => done(new Error('Edge Neural TTS timed out')), timeoutMs);
    timer.unref?.();

    const req = https.request({
      hostname: 'api.msedgeservices.com',
      port: 443,
      path: wsPath,
      method: 'GET',
      headers: {
        Connection: 'Upgrade',
        Upgrade: 'websocket',
        'Sec-WebSocket-Version': '13',
        'Sec-WebSocket-Key': wsKey,
        Pragma: 'no-cache',
        'Cache-Control': 'no-cache',
        Cookie: `muid=${muid};`,
        Origin: 'chrome-extension://jdiccldimpdaibmpdkjnbmckianbfold',
        'User-Agent': 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/143.0.0.0 Safari/537.36 Edg/143.0.0.0',
      },
    });

    req.on('response', (res) => {
      done(new Error(`Edge Neural TTS HTTP ${res.statusCode} (upgrade rejected)`));
    });

    req.on('error', (err) => done(err));

    req.on('upgrade', (_res, socket, head) => {
      socketRef = socket;
      const mp3Chunks = [];
      let rxBuf = head && head.length > 0 ? Buffer.from(head) : Buffer.alloc(0);
      let fragOpcode = 0;
      let fragParts = [];

      const cfgPayload =
        'Content-Type:application/json; charset=utf-8\r\nPath:speech.config\r\n\r\n' +
        '{"context":{"synthesis":{"audio":{"metadataoptions":{"sentenceBoundaryEnabled":"false","wordBoundaryEnabled":"false"},"outputFormat":"audio-24khz-48kbitrate-mono-mp3"}}}}';
      const ssml =
        `<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='${xmlLang}'>` +
        `<voice name='${cleanVoice}'><prosody pitch='${cleanPitch}' rate='${cleanRate}'>${escapeXml(text)}</prosody></voice></speak>`;
      const ssmlPayload =
        `X-RequestId:${reqId}\r\nContent-Type:application/ssml+xml\r\nPath:ssml\r\n\r\n${ssml}`;

      socket.write(buildClientWsFrame(0x01, Buffer.from(cfgPayload, 'utf8')));
      socket.write(buildClientWsFrame(0x01, Buffer.from(ssmlPayload, 'utf8')));

      const handleCompleteMessage = (opcode, msgBuf) => {
        if (opcode === 0x01) {
          const txt = msgBuf.toString('utf8');
          if (txt.includes('Path:turn.end')) {
            if (mp3Chunks.length === 0) {
              done(new Error('Edge Neural TTS returned empty audio stream'));
            } else {
              done(null, Buffer.concat(mp3Chunks));
            }
          }
        } else if (opcode === 0x02) {
          if (msgBuf.length >= 2) {
            const hdrLen = msgBuf.readUInt16BE(0);
            if (msgBuf.length > 2 + hdrLen) {
              const hdr = msgBuf.subarray(2, 2 + hdrLen).toString('utf8');
              if (hdr.includes('Path:audio')) {
                mp3Chunks.push(msgBuf.subarray(2 + hdrLen));
              }
            }
          }
        } else if (opcode === 0x08) {
          if (mp3Chunks.length > 0) done(null, Buffer.concat(mp3Chunks));
          else done(new Error('Edge Neural TTS socket closed before audio completed'));
        } else if (opcode === 0x09) {
          try { socket.write(buildClientWsFrame(0x0a, msgBuf)); } catch {}
        }
      };

      const parseFrames = () => {
        while (rxBuf.length >= 2) {
          const b0 = rxBuf[0];
          const b1 = rxBuf[1];
          const fin = (b0 & 0x80) !== 0;
          const op = b0 & 0x0f;
          const masked = (b1 & 0x80) !== 0;
          let len = b1 & 0x7f;
          let off = 2;
          if (len === 126) {
            if (rxBuf.length < 4) return;
            len = rxBuf.readUInt16BE(2);
            off = 4;
          } else if (len === 127) {
            if (rxBuf.length < 10) return;
            len = Number(rxBuf.readBigUInt64BE(2));
            off = 10;
          }
          const maskLen = masked ? 4 : 0;
          if (rxBuf.length < off + maskLen + len) return;
          let payload = rxBuf.subarray(off + maskLen, off + maskLen + len);
          if (masked) {
            const m = rxBuf.subarray(off, off + 4);
            const unmasked = Buffer.allocUnsafe(len);
            for (let i = 0; i < len; i += 1) unmasked[i] = payload[i] ^ m[i & 3];
            payload = unmasked;
          } else {
            payload = Buffer.from(payload);
          }
          rxBuf = rxBuf.subarray(off + maskLen + len);

          if (op >= 0x08) {
            handleCompleteMessage(op, payload);
          } else if (op !== 0) {
            if (fin) {
              handleCompleteMessage(op, payload);
            } else {
              fragOpcode = op;
              fragParts = [payload];
            }
          } else if (fragOpcode !== 0) {
            fragParts.push(payload);
            if (fin) {
              const full = Buffer.concat(fragParts);
              const curOp = fragOpcode;
              fragOpcode = 0;
              fragParts = [];
              handleCompleteMessage(curOp, full);
            }
          }
        }
      };

      if (rxBuf.length > 0) parseFrames();
      socket.on('data', (chunk) => {
        rxBuf = rxBuf.length === 0 ? chunk : Buffer.concat([rxBuf, chunk]);
        parseFrames();
      });
      socket.on('error', (err) => done(err));
      socket.on('end', () => {
        if (mp3Chunks.length > 0) done(null, Buffer.concat(mp3Chunks));
        else done(new Error('Edge Neural TTS connection ended unexpectedly'));
      });
    });

    req.end();
  });
}

/**
 * GPT-SoVITS v1 / v2 voice cloning client (e.g. Chihaya Anon model on http://127.0.0.1:9880).
 */
export async function synthesizeGptSovitsAudio(text, gptCfg = {}, { fetchImpl = globalThis.fetch } = {}) {
  const base = String(gptCfg?.endpoint || 'http://127.0.0.1:9880').trim().replace(/\/+$/, '');
  if (!base) throw new Error('GPT-SoVITS endpoint is empty');
  const refAudioPath = String(gptCfg?.refAudioPath || '').trim();
  const promptText = String(gptCfg?.promptText || '').trim();
  const promptLang = String(gptCfg?.promptLang || 'zh').trim() || 'zh';
  const textLang = String(gptCfg?.textLang || 'zh').trim() || 'zh';

  // Try GPT-SoVITS v2 (/tts) first when refAudioPath is provided, then GPT-SoVITS v1 (/) default speaker mode
  const attempts = [];
  if (refAudioPath) {
    attempts.push({
      url: `${base}/tts`,
      body: {
        text,
        text_lang: textLang,
        ref_audio_path: refAudioPath,
        prompt_text: promptText,
        prompt_lang: promptLang,
        media_type: 'wav',
        streaming_mode: false,
      },
    });
  }
  attempts.push({
    url: base.endsWith('/tts') ? base : `${base}/`,
    body: {
      text,
      text_language: textLang,
      text_lang: textLang,
      ...(refAudioPath ? { refer_wav_path: refAudioPath, ref_audio_path: refAudioPath, prompt_text: promptText, prompt_language: promptLang, prompt_lang: promptLang } : {}),
    },
  });

  let lastErr = null;
  for (const att of attempts) {
    try {
      const res = await fetchImpl(att.url, {
        method: 'POST',
        headers: { 'content-type': 'application/json' },
        body: JSON.stringify(att.body),
        signal: AbortSignal.timeout(25_000),
      });
      if (!res.ok) {
        lastErr = new Error(`GPT-SoVITS HTTP ${res.status} at ${att.url}`);
        continue;
      }
      const buf = Buffer.from(await res.arrayBuffer());
      if (buf.length > 128) {
        const ext = buf.subarray(0, 4).toString('ascii') === 'RIFF' ? '.wav' : '.mp3';
        return { buf, ext };
      }
    } catch (err) {
      lastErr = err;
    }
  }
  throw lastErr || new Error('GPT-SoVITS synthesis failed');
}

/**
 * OpenAI-compatible /v1/audio/speech TTS client (SiliconFlow / Fish-Speech / CosyVoice / OpenAI).
 */
export async function synthesizeOpenAiCompatibleAudio(text, apiCfg = {}, { fetchImpl = globalThis.fetch } = {}) {
  const endpoint = String(apiCfg?.endpoint || '').trim();
  if (!endpoint) throw new Error('OpenAI-compatible TTS endpoint is not configured');
  const keyEnv = String(apiCfg?.apiKeyEnv || 'QQ_BOT_TTS_API_KEY').trim();
  const apiKey = keyEnv ? String(process.env[keyEnv] || '').trim() : '';
  const res = await fetchImpl(endpoint, {
    method: 'POST',
    headers: {
      'content-type': 'application/json',
      ...(apiKey ? { authorization: `Bearer ${apiKey}` } : {}),
    },
    body: JSON.stringify({
      model: String(apiCfg?.model || 'gpt-4o-mini-tts').trim(),
      voice: String(apiCfg?.voice || 'alloy').trim(),
      input: text,
      response_format: 'mp3',
    }),
    signal: AbortSignal.timeout(20_000),
  });
  if (!res.ok) throw new Error(`Custom TTS HTTP ${res.status}`);
  const buf = Buffer.from(await res.arrayBuffer());
  if (buf.length < 128) throw new Error('Custom TTS returned empty audio');
  const ext = buf.subarray(0, 4).toString('ascii') === 'RIFF' ? '.wav' : '.mp3';
  return { buf, ext };
}

/**
 * Offline Windows System.Speech / macOS `say` fallback (0 network required).
 */
export async function synthesizeLocalOsWav(text, outWavPath) {
  if (process.platform === 'win32') {
    const ps = [
      '$ErrorActionPreference = "Stop"',
      'Add-Type -AssemblyName System.Speech',
      '$s = New-Object System.Speech.Synthesis.SpeechSynthesizer',
      'try {',
      '  foreach ($v in $s.GetInstalledVoices()) {',
      '    if ($v.VoiceInfo.Culture.Name -like "zh-*") { $s.SelectVoice($v.VoiceInfo.Name); break }',
      '  }',
      '  $s.Rate = 1',
      '  $s.SetOutputToWaveFile($env:QQ_TTS_OUT)',
      '  $s.Speak($env:QQ_TTS_TEXT)',
      '} finally { $s.Dispose() }',
    ].join('; ');
    await execFileAsync('powershell.exe', ['-NoProfile', '-NonInteractive', '-WindowStyle', 'Hidden', '-Command', ps], {
      timeout: 12_000,
      windowsHide: true,
      env: { ...buildCleanSubprocessEnv(), QQ_TTS_TEXT: text, QQ_TTS_OUT: outWavPath },
    });
    return fs.existsSync(outWavPath) && fs.statSync(outWavPath).size > 128;
  }
  if (process.platform === 'darwin' && fs.existsSync('/usr/bin/say')) {
    await execFileAsync('/usr/bin/say', ['-o', outWavPath, '--data-format=LEI16@24000', text], {
      timeout: 12_000,
      env: buildCleanSubprocessEnv(),
    });
    return fs.existsSync(outWavPath) && fs.statSync(outWavPath).size > 128;
  }
  return false;
}

/**
 * Computes 24 realistic QQ voice-bubble waveform amplitude bars (range 8..96) from 16-bit signed LE PCM.
 */
export function computeWaveAmplitudes(pcmBuf, barCount = 24) {
  if (!Buffer.isBuffer(pcmBuf) || pcmBuf.length < 64) {
    return Array.from({ length: barCount }, (_, i) => 22 + ((i * 19) % 48));
  }
  const totalSamples = Math.floor(pcmBuf.length / 2);
  const samplesPerBar = Math.max(1, Math.floor(totalSamples / barCount));
  const rmsValues = [];
  let peakRms = 1;

  for (let b = 0; b < barCount; b += 1) {
    const start = b * samplesPerBar;
    const end = Math.min(totalSamples, start + samplesPerBar);
    const step = Math.max(1, Math.floor((end - start) / 400));
    let sumSq = 0;
    let cnt = 0;
    for (let i = start; i < end; i += step) {
      const s = pcmBuf.readInt16LE(i * 2);
      sumSq += s * s;
      cnt += 1;
    }
    const rms = cnt > 0 ? Math.sqrt(sumSq / cnt) : 0;
    if (rms > peakRms) peakRms = rms;
    rmsValues.push(rms);
  }

  return rmsValues.map((rms) => {
    const norm = Math.pow(Math.min(1, rms / peakRms), 0.72);
    return Math.max(8, Math.min(96, Math.round(8 + norm * 88)));
  });
}

function extractPcm24kFromSimpleWav(wavBuf) {
  if (!Buffer.isBuffer(wavBuf) || wavBuf.length < 44) return null;
  if (wavBuf.subarray(0, 4).toString('ascii') !== 'RIFF' || wavBuf.subarray(8, 12).toString('ascii') !== 'WAVE') return null;
  let off = 12;
  let channels = 1;
  let sampleRate = 24000;
  let bits = 16;
  let fmtCode = 1;
  while (off + 8 <= wavBuf.length) {
    const id = wavBuf.subarray(off, off + 4).toString('ascii');
    const sz = wavBuf.readUInt32LE(off + 4);
    if (id === 'fmt ' && sz >= 16 && off + 24 <= wavBuf.length) {
      fmtCode = wavBuf.readUInt16LE(off + 8);
      channels = wavBuf.readUInt16LE(off + 10);
      sampleRate = wavBuf.readUInt32LE(off + 12);
      bits = wavBuf.readUInt16LE(off + 22);
    } else if (id === 'data') {
      const pcmSlice = wavBuf.subarray(off + 8, Math.min(wavBuf.length, off + 8 + sz));
      if (fmtCode === 1 && bits === 16 && channels === 1 && sampleRate === 24000) {
        return Buffer.from(pcmSlice);
      }
      return null;
    }
    off += 8 + sz + (sz & 1);
  }
  return null;
}

/**
 * Converts an input audio file (.mp3 / .wav / .ogg) into a Tencent QQ Native PTT SILK_V3 file (\x02#!SILK_V3).
 */
export async function encodeAudioFileToTencentSilk(inputAudioPath, outputSilkPath) {
  const tmpPcmPath = `${outputSilkPath}.24k.pcm`;
  const env = buildCleanSubprocessEnv();
  let pcmBuf = null;

  try {
    await execFileAsync(
      'ffmpeg',
      ['-y', '-i', inputAudioPath, '-ar', '24000', '-ac', '1', '-f', 's16le', tmpPcmPath],
      { timeout: 15_000, windowsHide: true, env }
    );
    if (fs.existsSync(tmpPcmPath)) {
      pcmBuf = fs.readFileSync(tmpPcmPath);
    }
  } catch {
    // Fallback if input is already 24kHz 16-bit mono WAV
    try {
      pcmBuf = extractPcm24kFromSimpleWav(fs.readFileSync(inputAudioPath));
      if (pcmBuf) fs.writeFileSync(tmpPcmPath, pcmBuf);
    } catch {}
  }

  try {
    if (!pcmBuf || pcmBuf.length < 480) {
      throw new Error('Failed to decode audio to 24kHz PCM (check ffmpeg installation)');
    }
    const durationSec = Math.max(1, Math.min(60, Math.round(pcmBuf.length / (24000 * 2))));
    const waveAmplitudes = computeWaveAmplitudes(pcmBuf, 24);

    const py = resolvePythonCommand();
    if (!py) {
      throw new Error('Python 3 with pysilk is required to encode QQ SILK_V3 voice messages');
    }
    const pyCode = [
      'import os, pathlib',
      'pcm_path = os.environ["QQ_PCM_IN"]',
      'out_path = os.environ["QQ_SILK_OUT"]',
      'try:',
      '  import pysilk',
      '  silk = pysilk.encode(pathlib.Path(pcm_path).read_bytes(), data_rate=24000, sample_rate=24000)',
      '  if not silk.startswith(b"\\x02#!SILK_V3") and silk.startswith(b"#!SILK_V3"):',
      '    silk = b"\\x02" + (silk[:-2] if silk.endswith(b"\\xff\\xff") else silk)',
      '  pathlib.Path(out_path).write_bytes(silk)',
      'except ImportError:',
      '  import pilk',
      '  pilk.encode(pcm_path, out_path, pcm_rate=24000, tencent=True)',
    ].join('\n');
    await execFileAsync(py.bin, [...py.prefixArgs, '-c', pyCode], {
      timeout: 15_000,
      windowsHide: true,
      env: { ...env, QQ_PCM_IN: tmpPcmPath, QQ_SILK_OUT: outputSilkPath },
    });

    if (!fs.existsSync(outputSilkPath) || fs.statSync(outputSilkPath).size < 16) {
      throw new Error('pysilk failed to produce SILK_V3 output');
    }
    return {
      ok: true,
      silkPath: outputSilkPath,
      duration: durationSec,
      waveAmplitudes,
      formatType: 1, // 1 = SILK_V3
    };
  } finally {
    try { if (fs.existsSync(tmpPcmPath)) fs.unlinkSync(tmpPcmPath); } catch {}
  }
}

/**
 * High-level TTS + Tencent SILK_V3 pipeline for QQ voice messages.
 * Returns { ok, silkPath, mp3PreviewPath, duration, waveAmplitudes, providerUsed, spokenText }.
 */
export async function synthesizeVoiceForQq(rawText, {
  ttsConfig = {},
  outDir = path.join(os.tmpdir(), 'antigravity-qq-tts'),
  encodeSilk = true,
  fetchImpl = globalThis.fetch,
} = {}) {
  const spokenText = cleanTextForTts(rawText);
  if (!spokenText) {
    return { ok: false, error: 'Empty spoken text after stripping symbols/URLs' };
  }

  fs.mkdirSync(outDir, { recursive: true });
  const jobId = `tts_${Date.now()}_${crypto.randomBytes(4).toString('hex')}`;
  const provider = String(ttsConfig?.provider || 'edge-neural').trim().toLowerCase();
  const fallbackToEdge = ttsConfig?.fallbackToEdge !== false;

  let rawAudioPath = '';
  let providerUsed = provider;
  const errors = [];

  const tryEdge = async () => {
    const mp3 = await synthesizeEdgeNeuralMp3(spokenText, {
      voice: ttsConfig?.edgeVoice || 'zh-CN-XiaoyiNeural',
      rate: ttsConfig?.rate || '+4%',
      pitch: ttsConfig?.pitch || '+5Hz',
    });
    const p = path.join(outDir, `${jobId}.mp3`);
    fs.writeFileSync(p, mp3);
    rawAudioPath = p;
    providerUsed = 'edge-neural';
  };

  if (provider === 'gpt-sovits') {
    try {
      const { buf, ext } = await synthesizeGptSovitsAudio(spokenText, ttsConfig?.gptSovits, { fetchImpl });
      rawAudioPath = path.join(outDir, `${jobId}${ext}`);
      fs.writeFileSync(rawAudioPath, buf);
      providerUsed = 'gpt-sovits';
    } catch (err) {
      errors.push(`gpt-sovits: ${err?.message || err}`);
      if (fallbackToEdge) {
        try { await tryEdge(); } catch (e2) { errors.push(`edge-fallback: ${e2?.message || e2}`); }
      }
    }
  } else if (provider === 'openai-tts') {
    try {
      const { buf, ext } = await synthesizeOpenAiCompatibleAudio(spokenText, ttsConfig?.openaiTts, { fetchImpl });
      rawAudioPath = path.join(outDir, `${jobId}${ext}`);
      fs.writeFileSync(rawAudioPath, buf);
      providerUsed = 'openai-tts';
    } catch (err) {
      errors.push(`openai-tts: ${err?.message || err}`);
      if (fallbackToEdge) {
        try { await tryEdge(); } catch (e2) { errors.push(`edge-fallback: ${e2?.message || e2}`); }
      }
    }
  } else if (provider === 'windows-sapi') {
    const wavPath = path.join(outDir, `${jobId}.wav`);
    const ok = await synthesizeLocalOsWav(spokenText, wavPath).catch(() => false);
    if (ok) {
      rawAudioPath = wavPath;
      providerUsed = 'windows-sapi';
    } else {
      errors.push('windows-sapi failed');
    }
  } else {
    try {
      await tryEdge();
    } catch (err) {
      errors.push(`edge-neural: ${err?.message || err}`);
    }
  }

  // Last-resort offline OS SAPI fallback so voice replies never fail during transient network blips
  if (!rawAudioPath && provider !== 'windows-sapi') {
    const wavPath = path.join(outDir, `${jobId}.wav`);
    const ok = await synthesizeLocalOsWav(spokenText, wavPath).catch(() => false);
    if (ok) {
      rawAudioPath = wavPath;
      providerUsed = 'local-os-fallback';
    }
  }

  if (!rawAudioPath || !fs.existsSync(rawAudioPath)) {
    return { ok: false, error: `TTS synthesis failed (${errors.join('; ') || 'no audio generated'})` };
  }

  if (!encodeSilk) {
    return {
      ok: true,
      audioPath: rawAudioPath,
      mimeType: rawAudioPath.endsWith('.wav') ? 'audio/wav' : 'audio/mpeg',
      providerUsed,
      spokenText,
    };
  }

  try {
    const silkPath = path.join(outDir, `${jobId}.amr`);
    const enc = await encodeAudioFileToTencentSilk(rawAudioPath, silkPath);
    try { fs.unlinkSync(rawAudioPath); } catch {}
    return {
      ok: true,
      silkPath: enc.silkPath,
      duration: enc.duration,
      waveAmplitudes: enc.waveAmplitudes,
      formatType: enc.formatType,
      providerUsed,
      spokenText,
    };
  } catch (err) {
    try { fs.unlinkSync(rawAudioPath); } catch {}
    return { ok: false, error: err?.message || String(err) };
  }
}
