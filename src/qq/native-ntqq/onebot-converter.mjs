// Pure JS bidirectional converter between NTQQ wrapper.node records/elements
// and standard OneBot v11 events/segments. Zero native dependencies so it is
// fully unit-testable outside the macOS shim process.

import crypto from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

export function resolveLocalFileUri(rawPath) {
  const trimmed = String(rawPath || '').trim();
  if (!trimmed) return '';
  if (!/^file:\/\//i.test(trimmed)) return trimmed;

  // Handle non-standard Windows `file://C:\foo` or `file://C:/foo` (2 slashes + drive letter)
  const winTwoSlash = /^file:\/\/([A-Za-z]:[\\/][\s\S]*)$/i.exec(trimmed);
  if (winTwoSlash) {
    try {
      return decodeURIComponent(winTwoSlash[1]);
    } catch {
      return winTwoSlash[1];
    }
  }

  try {
    return fileURLToPath(trimmed);
  } catch {
    let fallback = trimmed.replace(/^file:\/+/i, '');
    if (process.platform !== 'win32' && !fallback.startsWith('/')) {
      fallback = `/${fallback}`;
    } else if (process.platform === 'win32' && /^\/[A-Za-z]:/.test(fallback)) {
      fallback = fallback.slice(1);
    }
    try {
      return decodeURIComponent(fallback);
    } catch {
      return fallback;
    }
  }
}

export function readImageInfo(buf, filePath = '') {
  let width = 0;
  let height = 0;
  let ext = 'jpg';
  let picType = 1000; // JPEG

  if (buf && buf.length >= 24) {
    // PNG
    if (buf[0] === 0x89 && buf[1] === 0x50 && buf[2] === 0x4e && buf[3] === 0x47) {
      ext = 'png';
      picType = 1001;
      width = buf.readUInt32BE(16);
      height = buf.readUInt32BE(20);
    } else if (buf[0] === 0x47 && buf[1] === 0x49 && buf[2] === 0x46) {
      // GIF
      ext = 'gif';
      picType = 2000;
      width = buf.readUInt16LE(6);
      height = buf.readUInt16LE(8);
    } else if (buf[0] === 0xff && buf[1] === 0xd8) {
      // JPEG: scan SOF markers
      ext = 'jpg';
      picType = 1000;
      let off = 2;
      while (off + 8 < buf.length) {
        if (buf[off] !== 0xff) { off += 1; continue; }
        while (off < buf.length && buf[off] === 0xff) off += 1;
        if (off >= buf.length) break;
        const marker = buf[off++];
        if (marker === 0xd8 || marker === 0xd9 || marker === 0x01 || (marker >= 0xd0 && marker <= 0xd7)) continue;
        if (off + 2 > buf.length) break;
        const segLen = buf.readUInt16BE(off);
        if (
          (marker >= 0xc0 && marker <= 0xc3) ||
          (marker >= 0xc5 && marker <= 0xc7) ||
          (marker >= 0xc9 && marker <= 0xcb) ||
          (marker >= 0xcd && marker <= 0xcf)
        ) {
          if (off + 7 <= buf.length) {
            height = buf.readUInt16BE(off + 3);
            width = buf.readUInt16BE(off + 5);
          }
          break;
        }
        if (segLen < 2) break;
        off += segLen;
      }
    } else if (buf.subarray(0, 4).toString('ascii') === 'RIFF' && buf.subarray(8, 12).toString('ascii') === 'WEBP') {
      ext = 'webp';
      picType = 1002;
      const chunk = buf.subarray(12, 16).toString('ascii');
      if (chunk === 'VP8X' && buf.length >= 30) {
        width = 1 + (buf[24] | (buf[25] << 8) | (buf[26] << 16));
        height = 1 + (buf[27] | (buf[28] << 8) | (buf[29] << 16));
      } else if (chunk === 'VP8 ' && buf.length >= 30) {
        width = buf.readUInt16LE(26) & 0x3fff;
        height = buf.readUInt16LE(28) & 0x3fff;
      } else if (chunk === 'VP8L' && buf.length >= 25 && buf[20] === 0x2f) {
        const b1 = buf[21];
        const b2 = buf[22];
        const b3 = buf[23];
        const b4 = buf[24];
        width = 1 + (b1 | ((b2 & 0x3f) << 8));
        height = 1 + (((b2 >> 6) & 0x03) | (b3 << 2) | ((b4 & 0x0f) << 10));
      }
    }
  } else if (filePath) {
    const low = String(filePath).toLowerCase();
    if (low.endsWith('.png')) { ext = 'png'; picType = 1001; }
    else if (low.endsWith('.gif')) { ext = 'gif'; picType = 2000; }
    else if (low.endsWith('.webp')) { ext = 'webp'; picType = 1002; }
  }

  const md5HexStr = crypto.createHash('md5').update(buf || Buffer.alloc(0)).digest('hex');
  return {
    md5HexStr,
    fileSize: String(buf ? buf.length : 0),
    picWidth: width || 1280,
    picHeight: height || 800,
    picType,
    ext,
    fileName: `${md5HexStr}.${ext}`,
  };
}

export function buildNtPicElementFromPath(
  rawPath,
  {
    targetPath = null,
    thumbPaths = null,
    thumbFileSize = 0,
    original = false,
    md5Override = '',
    summary = '',
    picSubType = 0,
  } = {}
) {
  const cleanPath = resolveLocalFileUri(rawPath);
  if (!cleanPath || !fs.existsSync(cleanPath)) return null;
  const stat = fs.statSync(cleanPath);
  if (!stat.isFile() || stat.size <= 0 || stat.size > 15 * 1024 * 1024) return null;
  const buf = fs.readFileSync(cleanPath);
  const info = readImageInfo(buf, cleanPath);
  const md5HexStr = String(md5Override || info.md5HexStr).trim().toLowerCase() || info.md5HexStr;
  const fileName = `${md5HexStr}.${info.ext}`;
  const resolvedSource = targetPath ? path.resolve(targetPath) : path.resolve(cleanPath);

  let resolvedThumbMap;
  if (thumbPaths instanceof Map) {
    resolvedThumbMap = thumbPaths;
  } else if (typeof thumbPaths === 'string' && thumbPaths.trim()) {
    const tp = path.resolve(thumbPaths.trim());
    resolvedThumbMap = new Map([[0, tp], [720, tp]]);
  } else {
    resolvedThumbMap = new Map();
  }

  // Exact 20-field NodePicElement matching macOS QQ 6.9.71 wrapper.node NodePicElement::toCpp
  // (originImageMd5 and storeID are non-optional; import_rich_media_context intentionally omitted)
  return {
    elementType: 2,
    elementId: '',
    picElement: {
      picSubType: Number(picSubType) === 1 ? 1 : 0,
      fileName,
      fileSize: info.fileSize,
      picWidth: info.picWidth,
      picHeight: info.picHeight,
      original: Boolean(original),
      md5HexStr,
      sourcePath: resolvedSource,
      thumbPath: resolvedThumbMap,
      transferStatus: 0,
      progress: 0,
      picType: info.picType,
      invalidState: 0,
      fileUuid: '',
      fileSubId: '',
      thumbFileSize: Math.max(0, Number(thumbFileSize) || 0),
      summary: String(summary || ''),
      originImageMd5: md5HexStr,
      isFlashPic: false,
      storeID: 0,
    },
  };
}

export function buildNtPttElementFromPath(
  rawPath,
  {
    targetPath = null,
    md5Override = '',
    duration = 0,
    formatType = null,
    waveAmplitudes = null,
  } = {}
) {
  const cleanPath = resolveLocalFileUri(rawPath);
  if (!cleanPath || !fs.existsSync(cleanPath)) return null;
  const stat = fs.statSync(cleanPath);
  if (!stat.isFile() || stat.size <= 0 || stat.size > 15 * 1024 * 1024) return null;
  const buf = fs.readFileSync(cleanPath);
  const md5HexStr = String(
    md5Override || crypto.createHash('md5').update(buf).digest('hex')
  ).trim().toLowerCase();
  const resolvedSource = targetPath ? path.resolve(targetPath) : path.resolve(cleanPath);

  const isSilk = (buf.length >= 10 && buf[0] === 0x02 && buf.subarray(1, 10).toString('ascii') === '#!SILK_V3')
    || (buf.length >= 9 && buf.subarray(0, 9).toString('ascii') === '#!SILK_V3');
  const resolvedFormatType = formatType != null ? Number(formatType) : (isSilk ? 1 : 0);
  const estDuration = Math.max(1, Math.min(60, Math.round(Number(duration) || Math.max(1, Math.round(buf.length / 3000)))));
  const waves = Array.isArray(waveAmplitudes) && waveAmplitudes.length >= 4
    ? waveAmplitudes.map((v) => Math.max(4, Math.min(99, Math.round(Number(v) || 24))))
    : Array.from({ length: 24 }, (_, i) => 20 + ((i * 23) % 58));

  // Complete 23-field NodePttElement compatible with Windows QQNT 9.9.37 & macOS QQNT 6.9.71
  // (includes otherBusinessInfo.aiVoiceType and storeID required by NTQQ >= 9.9.36).
  return {
    elementType: 4,
    elementId: '',
    pttElement: {
      fileName: `${md5HexStr}.amr`,
      filePath: resolvedSource,
      md5HexStr,
      fileSize: String(buf.length),
      duration: estDuration,
      formatType: resolvedFormatType,
      voiceType: 1,
      autoConvertText: 0,
      voiceChangeType: 0,
      canConvert2Text: true,
      fileId: 0,
      fileUuid: '',
      text: '',
      translateStatus: 0,
      transferStatus: 0,
      progress: 0,
      playState: 0,
      waveAmplitudes: waves,
      invalidState: 0,
      fileSubId: '',
      fileBizId: null,
      otherBusinessInfo: { aiVoiceType: 0 },
      storeID: 0,
    },
  };
}

export class UinUidMap {
  constructor() {
    this.uinToUid = new Map();
    this.uidToUin = new Map();
  }

  remember(uin, uid) {
    const uinStr = uin != null ? String(uin).trim() : '';
    const uidStr = uid != null ? String(uid).trim() : '';
    if (!uinStr || uinStr === '0' || !/^\d+$/.test(uinStr)) return;
    if (!uidStr || uidStr === '0') return;
    this.uinToUid.set(uinStr, uidStr);
    this.uidToUin.set(uidStr, uinStr);
  }

  getUid(uin) {
    if (uin == null) return '';
    return this.uinToUid.get(String(uin).trim()) || '';
  }

  getUin(uid) {
    if (uid == null) return '';
    return this.uidToUin.get(String(uid).trim()) || '';
  }
}

export class MsgCache {
  constructor({ capacity = 2000, startId = 100001 } = {}) {
    this.capacity = capacity;
    this.nextShortId = startId;
    this.byShortId = new Map();
    this.byNtMsgId = new Map();
    this.byPeerSeq = new Map();
    this.order = [];
  }

  _evictIfNeeded() {
    while (this.order.length > this.capacity) {
      const oldestShortId = this.order.shift();
      const entry = this.byShortId.get(oldestShortId);
      if (!entry) continue;
      this.byShortId.delete(oldestShortId);
      if (entry.ntMsgId && this.byNtMsgId.get(entry.ntMsgId) === entry) {
        this.byNtMsgId.delete(entry.ntMsgId);
      }
      if (entry.peerUid && entry.msgSeq != null) {
        const key = `${entry.peerUid}:${entry.msgSeq}`;
        if (this.byPeerSeq.get(key) === entry) {
          this.byPeerSeq.delete(key);
        }
      }
    }
  }

  put({ ntMsgId, chatType, peerUid, msgSeq, senderUin, senderUid, msgTime, raw = null }) {
    const ntIdStr = ntMsgId != null ? String(ntMsgId).trim() : '';
    if (ntIdStr && this.byNtMsgId.has(ntIdStr)) {
      const existing = this.byNtMsgId.get(ntIdStr);
      if (msgSeq != null && String(msgSeq) !== '0') {
        existing.msgSeq = String(msgSeq);
        if (existing.peerUid) {
          this.byPeerSeq.set(`${existing.peerUid}:${existing.msgSeq}`, existing);
        }
      }
      if (senderUin && String(senderUin) !== '0') existing.senderUin = String(senderUin);
      if (senderUid) existing.senderUid = String(senderUid);
      if (msgTime) existing.msgTime = String(msgTime);
      if (raw) existing.raw = raw;
      return existing;
    }

    const shortId = this.nextShortId++;
    const entry = {
      shortId,
      ntMsgId: ntIdStr,
      chatType: Number(chatType) || 0,
      peerUid: peerUid != null ? String(peerUid) : '',
      msgSeq: msgSeq != null ? String(msgSeq) : '0',
      senderUin: senderUin != null ? String(senderUin) : '',
      senderUid: senderUid != null ? String(senderUid) : '',
      msgTime: msgTime != null ? String(msgTime) : String(Math.floor(Date.now() / 1000)),
      raw,
    };

    this.byShortId.set(shortId, entry);
    if (ntIdStr) this.byNtMsgId.set(ntIdStr, entry);
    if (entry.peerUid && entry.msgSeq && entry.msgSeq !== '0') {
      this.byPeerSeq.set(`${entry.peerUid}:${entry.msgSeq}`, entry);
    }
    this.order.push(shortId);
    this._evictIfNeeded();
    return entry;
  }

  getByShortId(shortId) {
    if (shortId == null) return null;
    const key = Number(shortId);
    return Number.isFinite(key) ? (this.byShortId.get(key) || null) : null;
  }

  getByNtMsgId(ntMsgId) {
    if (ntMsgId == null) return null;
    return this.byNtMsgId.get(String(ntMsgId).trim()) || null;
  }

  getByPeerSeq(peerUid, msgSeq) {
    if (!peerUid || msgSeq == null) return null;
    return this.byPeerSeq.get(`${String(peerUid)}:${String(msgSeq)}`) || null;
  }

  resolve(id) {
    if (id == null) return null;
    const str = String(id).trim();
    if (!str) return null;
    return this.getByNtMsgId(str) || this.getByShortId(str);
  }
}

function tryParsePokeGrayTip(grayTipElement, { selfUin, chatType, peerUid, msgTime }) {
  if (!grayTipElement) return null;
  const time = Number(msgTime) || Math.floor(Date.now() / 1000);

  const jsonTip = grayTipElement.jsonGrayTipElement;
  if (jsonTip && (String(jsonTip.busiId) === '1061' || /poke|戳了戳|nudge/i.test(String(jsonTip.jsonStr || '')))) {
    try {
      const parsed = JSON.parse(String(jsonTip.jsonStr || '{}'));
      const items = Array.isArray(parsed.items) ? parsed.items : [];
      const uins = [];
      for (const item of items) {
        if (item?.type === 'qq' && item.uid && /^\d+$/.test(String(item.uid))) {
          uins.push(String(item.uid));
        }
      }
      if (uins.length >= 2) {
        return {
          post_type: 'notice',
          notice_type: 'notify',
          sub_type: 'poke',
          self_id: Number(selfUin) || 0,
          ...(chatType === 2 ? { group_id: Number(peerUid) || 0 } : {}),
          user_id: Number(uins[0]) || 0,
          target_id: Number(uins[1]) || 0,
          time,
        };
      }
    } catch {}
  }

  const xmlTip = grayTipElement.xmlElement;
  if (xmlTip && (String(xmlTip.busiId) === '1061' || /jp=".*?poke|戳了戳/i.test(String(xmlTip.content || '')))) {
    const content = String(xmlTip.content || '');
    const uinMatches = [...content.matchAll(/uin="(\d+)"/g)].map((m) => m[1]);
    if (uinMatches.length >= 2) {
      return {
        post_type: 'notice',
        notice_type: 'notify',
        sub_type: 'poke',
        self_id: Number(selfUin) || 0,
        ...(chatType === 2 ? { group_id: Number(peerUid) || 0 } : {}),
        user_id: Number(uinMatches[0]) || 0,
        target_id: Number(uinMatches[1]) || 0,
        time,
      };
    }
  }

  return null;
}

function decodeXmlEntities(str) {
  return String(str || '')
    .replace(/&lt;/g, '<')
    .replace(/&gt;/g, '>')
    .replace(/&quot;/g, '"')
    .replace(/&#39;|&apos;/g, "'")
    .replace(/&amp;/g, '&');
}

export function parseMultiForwardXml(xmlContent) {
  const xml = String(xmlContent || '').trim();
  if (!xml) return { title: '', summary: '', resId: '', fileName: '', previewLines: [] };
  const resId = (/\bm_resid="([^"]+)"/i.exec(xml)?.[1] || '').trim();
  const fileName = (/\bm_fileName="([^"]+)"/i.exec(xml)?.[1] || '').trim();
  const titles = [...xml.matchAll(/<title[^>]*>([\s\S]*?)<\/title>/gi)]
    .map((m) => decodeXmlEntities(m[1]).replace(/\s+/g, ' ').trim())
    .filter(Boolean);
  const summary = decodeXmlEntities(/<summary[^>]*>([\s\S]*?)<\/summary>/i.exec(xml)?.[1] || '')
    .replace(/\s+/g, ' ')
    .trim();
  return {
    title: titles[0] || '',
    summary,
    resId,
    fileName,
    previewLines: titles.slice(1, 8),
  };
}

export function parseArkCard(bytesData) {
  const raw = String(bytesData || '').trim();
  if (!raw || !raw.startsWith('{')) return null;
  let obj;
  try {
    obj = JSON.parse(raw);
  } catch {
    return null;
  }
  const app = String(obj?.app || '').trim();
  const prompt = String(obj?.prompt || '').trim();
  const meta = obj?.meta && typeof obj.meta === 'object' ? obj.meta : {};

  // Merged-forward JSON card (`com.tencent.multimsg`)
  if (app === 'com.tencent.multimsg' || (meta.detail && Array.isArray(meta.detail.news) && (meta.detail.resid || meta.detail.uniseq))) {
    const det = meta.detail || {};
    const news = Array.isArray(det.news)
      ? det.news.map((n) => String(n?.text || '').trim()).filter(Boolean).slice(0, 8)
      : [];
    const title = String(det.source || prompt || '合并转发聊天记录').replace(/^\[聊天记录\]\s*/, '').trim();
    return {
      isForward: true,
      resId: String(det.resid || '').trim(),
      fileName: String(det.uniseq || '').trim(),
      title,
      summary: String(det.summary || '').trim(),
      previewLines: news,
    };
  }

  // Generic share card (Bilibili, QQ Music, MiniApp, Web link)
  const card = meta.detail_1 || meta.news || meta.music || meta.video || Object.values(meta).find((v) => v && typeof v === 'object') || {};
  const title = String(card.title || card.desc || prompt || '').trim();
  const desc = String(card.desc && card.desc !== title ? card.desc : (card.tag || '')).trim();
  const url = String(card.qqdocurl || card.jumpUrl || card.musicUrl || card.preview || '').trim();
  const cleanUrl = /^https?:\/\//i.test(url) ? url : '';
  const bits = [title, desc, cleanUrl].filter(Boolean);
  if (bits.length === 0) return null;
  return {
    isForward: false,
    text: `[卡片: ${bits.join(' · ')}]`,
  };
}

export function ntRecordToOneBotEvent(record, {
  selfUin = '',
  uinUidMap = new UinUidMap(),
  msgCache = new MsgCache(),
  allowAnyChatType = false,
} = {}) {
  if (!record || typeof record !== 'object') return null;
  const rawChatType = Number(record.chatType) || 0;
  let chatType = rawChatType;
  if (chatType !== 1 && chatType !== 2) {
    if (!allowAnyChatType) return null;
    chatType = record.groupCode && String(record.groupCode) !== '0' ? 2 : 1;
  }

  const peerUid = String(record.peerUid ?? '').trim();
  const senderUid = String(record.senderUid ?? '').trim();
  const rawSenderUin = record.senderUin != null ? String(record.senderUin).trim() : '';
  const rawPeerUin = record.peerUin != null ? String(record.peerUin).trim() : '';

  if (rawSenderUin && rawSenderUin !== '0' && senderUid) {
    uinUidMap.remember(rawSenderUin, senderUid);
  }
  if (chatType === 1 && rawPeerUin && rawPeerUin !== '0' && peerUid) {
    uinUidMap.remember(rawPeerUin, peerUid);
  }

  let senderUin = rawSenderUin && rawSenderUin !== '0' ? rawSenderUin : (uinUidMap.getUin(senderUid) || '');
  if (!senderUin && chatType === 1) {
    senderUin = rawPeerUin && rawPeerUin !== '0' ? rawPeerUin : (uinUidMap.getUin(peerUid) || '');
  }

  const msgTime = Number(record.msgTime) || Math.floor(Date.now() / 1000);
  const elements = Array.isArray(record.elements) ? record.elements : [];

  // Detect poke gray tip before building message segments
  for (const el of elements) {
    if (el?.elementType === 8 && el.grayTipElement) {
      const pokeEvt = tryParsePokeGrayTip(el.grayTipElement, { selfUin, chatType, peerUid, msgTime });
      if (pokeEvt) return pokeEvt;
    }
  }

  const cached = msgCache.put({
    ntMsgId: record.msgId,
    chatType,
    peerUid,
    msgSeq: record.msgSeq,
    senderUin,
    senderUid,
    msgTime,
    raw: record,
  });

  const segments = [];
  for (const el of elements) {
    if (!el || typeof el !== 'object') continue;
    const type = Number(el.elementType) || 0;

    if (type === 1 && el.textElement) {
      const te = el.textElement;
      if (Number(te.atType) === 1) {
        segments.push({ type: 'at', data: { qq: 'all' } });
      } else if (Number(te.atType) === 2) {
        const atUinDirect = te.atUid != null ? String(te.atUid).trim() : '';
        const atNtUid = te.atNtUid != null ? String(te.atNtUid).trim() : '';
        const resolvedUin = (/^\d+$/.test(atUinDirect) && atUinDirect !== '0')
          ? atUinDirect
          : (uinUidMap.getUin(atNtUid || atUinDirect) || '');
        const qq = resolvedUin || (atNtUid ? `uid:${atNtUid}` : 'unknown');
        segments.push({ type: 'at', data: { qq } });
      } else {
        segments.push({ type: 'text', data: { text: String(te.content ?? '') } });
      }
    } else if (type === 7 && el.replyElement) {
      const re = el.replyElement;
      const target = msgCache.getByPeerSeq(peerUid, re.replayMsgSeq) || msgCache.getByNtMsgId(re.replayMsgId);
      const replyId = target ? String(target.shortId) : String(re.replayMsgId || '');
      if (replyId) {
        segments.push({ type: 'reply', data: { id: replyId } });
      }
    } else if (type === 2 && el.picElement) {
      const pe = el.picElement;
      let url = String(pe.originImageUrl || pe.url || '').trim();
      if (url.startsWith('/')) {
        url = url.startsWith('/download') ? `https://multimedia.nt.qq.com.cn${url}` : `https://gchat.qpic.cn${url}`;
      }
      let thumbPath = '';
      if (typeof pe.thumbPath === 'string') {
        thumbPath = pe.thumbPath;
      } else if (pe.thumbPath instanceof Map) {
        for (const v of pe.thumbPath.values()) {
          if (v) { thumbPath = String(v); break; }
        }
      } else if (pe.thumbPath && typeof pe.thumbPath === 'object') {
        for (const v of Object.values(pe.thumbPath)) {
          if (v) { thumbPath = String(v); break; }
        }
      }
      const subType = Number(pe.picSubType || 0) === 1 ? 1 : 0;
      segments.push({
        type: 'image',
        data: {
          file: String(pe.fileName || pe.md5HexStr || 'image.jpg'),
          url,
          sourcePath: String(pe.sourcePath || ''),
          thumbPath,
          md5: String(pe.md5HexStr || '').trim().toLowerCase(),
          elementId: String(el.elementId || ''),
          ntMsgId: String(record.msgId || ''),
          summary: String(pe.summary || (subType === 1 ? '[动画表情]' : '')),
          subType,
          picWidth: Number(pe.picWidth || 0) || 0,
          picHeight: Number(pe.picHeight || 0) || 0,
          fileSize: Number(pe.fileSize || 0) || 0,
        },
      });
    } else if (type === 3 && el.fileElement) {
      const fe = el.fileElement;
      const fname = String(fe.fileName || 'file').trim() || 'file';
      segments.push({
        type: 'file',
        data: {
          name: fname,
          file: fname,
          fileSize: String(fe.fileSize || '0'),
          localPath: String(fe.filePath || ''),
          fileUuid: String(fe.fileUuid || ''),
          elementId: String(el.elementId || ''),
          ntMsgId: String(record.msgId || ''),
        },
      });
    } else if (type === 4 && el.pttElement) {
      const ptt = el.pttElement;
      const fname = String(ptt.fileName || ptt.md5HexStr || 'voice.amr').trim() || 'voice.amr';
      segments.push({
        type: 'record',
        data: {
          file: fname,
          localPath: String(ptt.filePath || ''),
          md5: String(ptt.md5HexStr || ''),
          duration: Number(ptt.duration || 0) || 0,
          fileSize: String(ptt.fileSize || '0'),
          formatType: Number(ptt.formatType || 0) || 0,
          text: String(ptt.text || ''),
          fileUuid: String(ptt.fileUuid || ''),
          elementId: String(el.elementId || ''),
          ntMsgId: String(record.msgId || ''),
        },
      });
    } else if (type === 5 && el.videoElement) {
      const ve = el.videoElement;
      let thumbPath = '';
      if (typeof ve.thumbPath === 'string') {
        thumbPath = ve.thumbPath;
      } else if (ve.thumbPath instanceof Map) {
        for (const v of ve.thumbPath.values()) {
          if (v) { thumbPath = String(v); break; }
        }
      } else if (ve.thumbPath && typeof ve.thumbPath === 'object') {
        for (const v of Object.values(ve.thumbPath)) {
          if (v) { thumbPath = String(v); break; }
        }
      }
      const md5 = String(ve.videoMd5 || '').trim().toLowerCase();
      const fname = String(ve.fileName || (md5 ? `${md5}.mp4` : 'video.mp4')).trim() || 'video.mp4';
      segments.push({
        type: 'video',
        data: {
          file: fname,
          localPath: String(ve.filePath || ''),
          thumbPath,
          md5,
          thumbMd5: String(ve.thumbMd5 || '').trim().toLowerCase(),
          duration: Number(ve.fileTime || 0) || 0,
          fileSize: String(ve.fileSize || '0'),
          fileUuid: String(ve.fileUuid || ''),
          elementId: String(el.elementId || ''),
          ntMsgId: String(record.msgId || ''),
        },
      });
    } else if (type === 6 && el.faceElement) {
      segments.push({
        type: 'face',
        data: { id: String(el.faceElement.faceIndex ?? 0) },
      });
    } else if (type === 11 && el.marketFaceElement) {
      const mfe = el.marketFaceElement;
      const faceName = String(mfe.faceName || mfe.summary || '商城表情').replace(/^\[|\]$/g, '').trim() || '商城表情';
      const emojiId = String(mfe.emojiId || '').trim().toLowerCase();
      const cdnUrl = /^[0-9a-f]{16,64}$/.test(emojiId)
        ? `https://gxh.vip.qq.com/club/item/parcel/item/${emojiId.slice(0, 2)}/${emojiId.slice(0, 32)}/raw300.gif`
        : '';
      segments.push({
        type: 'marketface',
        data: {
          name: faceName,
          emojiId,
          url: cdnUrl,
          elementId: String(el.elementId || ''),
          ntMsgId: String(record.msgId || ''),
        },
      });
    } else if (type === 16 || el.multiForwardMsgElement) {
      const mfe = el.multiForwardMsgElement || {};
      const xmlMeta = parseMultiForwardXml(mfe.xmlContent || '');
      segments.push({
        type: 'forward',
        data: {
          id: String(cached.shortId),
          ntMsgId: String(record.msgId || ''),
          resId: String(mfe.resId || xmlMeta.resId || ''),
          fileName: String(mfe.fileName || xmlMeta.fileName || ''),
          title: xmlMeta.title || '',
          summary: xmlMeta.summary || '',
          previewLines: xmlMeta.previewLines || [],
        },
      });
    } else if (type === 10 && el.arkElement) {
      const ark = parseArkCard(el.arkElement.bytesData || '');
      if (ark?.isForward) {
        segments.push({
          type: 'forward',
          data: {
            id: String(cached.shortId),
            ntMsgId: String(record.msgId || ''),
            resId: ark.resId || '',
            fileName: ark.fileName || '',
            title: ark.title || '',
            summary: ark.summary || '',
            previewLines: ark.previewLines || [],
          },
        });
      } else if (ark?.text) {
        segments.push({
          type: 'text',
          data: { text: ark.text },
        });
      }
    }
  }

  if (segments.length === 0) return null;

  const isSelf = (selfUin && senderUin && String(senderUin) === String(selfUin)) || Number(record.sendType) === 1;
  const nickname = String(record.sendNickName || senderUin || '');
  const card = String(record.sendMemberName || nickname || '');
  const rawMessage = segments.map((s) => {
    if (s.type === 'text') return s.data.text;
    if (s.type === 'at') return `[CQ:at,qq=${s.data.qq}]`;
    if (s.type === 'reply') return `[CQ:reply,id=${s.data.id}]`;
    if (s.type === 'image') return `[CQ:image,file=${s.data.file}]`;
    if (s.type === 'record') return `[CQ:record,file=${s.data.file}]`;
    if (s.type === 'video') return `[CQ:video,file=${s.data.file}]`;
    if (s.type === 'file') return `[CQ:file,name=${s.data.name || s.data.file}]`;
    if (s.type === 'face') return `[CQ:face,id=${s.data.id}]`;
    if (s.type === 'marketface') return `[商城表情:${s.data.name || ''}]`;
    if (s.type === 'forward') return `[CQ:forward,id=${s.data.id}]`;
    return '';
  }).join('');

  return {
    time: msgTime,
    self_id: Number(selfUin) || 0,
    post_type: isSelf ? 'message_sent' : 'message',
    message_type: chatType === 2 ? 'group' : 'private',
    sub_type: chatType === 2 ? 'normal' : 'friend',
    message_id: cached.shortId,
    ...(chatType === 2 ? { group_id: Number(peerUid) || 0 } : {}),
    user_id: Number(senderUin) || 0,
    anonymous: null,
    message: segments,
    raw_message: rawMessage,
    font: 0,
    sender: {
      user_id: Number(senderUin) || 0,
      nickname,
      card,
      role: 'member',
    },
  };
}

export function oneBotSegmentsToNtElements(message, {
  uinUidMap = new UinUidMap(),
  msgCache = new MsgCache(),
  memberNameMap = new Map(),
} = {}) {
  const segments = typeof message === 'string'
    ? [{ type: 'text', data: { text: message } }]
    : (Array.isArray(message) ? message : []);

  const elements = [];
  for (const seg of segments) {
    if (!seg || typeof seg !== 'object') continue;
    const type = seg.type;
    const data = seg.data || {};

    if (type === 'reply') {
      const entry = msgCache.resolve(data.id);
      if (entry && entry.ntMsgId) {
        elements.push({
          elementType: 7,
          elementId: '',
          replyElement: {
            replayMsgId: String(entry.ntMsgId),
            replayMsgSeq: String(entry.msgSeq || '0'),
            replayMsgRootSeq: '0',
            replayMsgRootMsgId: '0',
            replayMsgRootCommentCnt: '0',
            sourceMsgIdInRecords: String(entry.ntMsgId),
            sourceMsgText: '',
            sourceMsgTextElems: [],
            senderUid: String(entry.senderUin || '0'),
            senderUidStr: String(entry.senderUid || ''),
            replyMsgClientSeq: '0',
            replyMsgTime: String(entry.msgTime || '0'),
            replyMsgRevokeType: 0,
            sourceMsgIsIncPic: false,
            sourceMsgExpired: false,
            anonymousNickName: '',
            originalMsgState: 0,
          },
        });
      }
    } else if (type === 'at') {
      const qq = String(data.qq ?? '').trim();
      if (qq === 'all') {
        elements.push({
          elementType: 1,
          elementId: '',
          textElement: {
            content: '@全体成员',
            atType: 1,
            atUid: 'all',
            atTinyId: '',
            atNtUid: '',
          },
        });
      } else if (qq) {
        const ntUid = uinUidMap.getUid(qq);
        const displayName = memberNameMap.get(qq) || qq;
        if (ntUid) {
          elements.push({
            elementType: 1,
            elementId: '',
            textElement: {
              content: `@${displayName}`,
              atType: 2,
              atUid: qq,
              atTinyId: '',
              atNtUid: ntUid,
            },
          });
        } else {
          // Graceful fallback so wrapper.node never rejects an empty atNtUid
          elements.push({
            elementType: 1,
            elementId: '',
            textElement: {
              content: `@${qq}`,
              atType: 0,
              atUid: '',
              atTinyId: '',
              atNtUid: '',
            },
          });
        }
      }
    } else if (type === 'text') {
      const text = String(data.text ?? '');
      if (text) {
        elements.push({
          elementType: 1,
          elementId: '',
          textElement: {
            content: text,
            atType: 0,
            atUid: '',
            atTinyId: '',
            atNtUid: '',
          },
        });
      }
    } else if (type === 'face') {
      elements.push({
        elementType: 6,
        elementId: '',
        faceElement: {
          faceIndex: Number(data.id) || 0,
          faceType: 1,
        },
      });
    } else if (type === 'image') {
      const subType = Number(data.subType ?? data.picSubType ?? 0) === 1 ? 1 : 0;
      const picEl = buildNtPicElementFromPath(data.path || data.file || '', {
        targetPath: data.resolvedPath || null,
        thumbPaths: data.thumbPaths || null,
        thumbFileSize: data.thumbFileSize || 0,
        original: Boolean(data.original ?? false),
        md5Override: data.md5HexStr || '',
        summary: data.summary || (subType === 1 ? '[动画表情]' : ''),
        picSubType: subType,
      });
      if (picEl) elements.push(picEl);
    } else if (type === 'record') {
      const pttEl = buildNtPttElementFromPath(data.path || data.file || '', {
        targetPath: data.resolvedPath || null,
        md5Override: data.md5HexStr || '',
        duration: data.duration || 0,
        formatType: data.formatType ?? null,
        waveAmplitudes: data.waveAmplitudes || null,
      });
      if (pttEl) elements.push(pttEl);
    }
  }

  // QQNT requires pttElement (elementType === 4) to be sent as a standalone element without mixed text/reply
  if (elements.some((e) => e.elementType === 4) && elements.length > 1) {
    return [elements.find((e) => e.elementType === 4)];
  }

  return elements;
}
