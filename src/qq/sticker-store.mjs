// Sticker & Meme Gallery Store (`StickerStore`):
// 1) Stores approved animated/static QQ stickers on disk (`<dataDir>/stickers/<md5>.<ext>`)
//    and indexes metadata + tags + captions in SQLite (`stickers` table).
// 2) Provides 0-token MD5 semantic vision caching so recurring group stickers are understood
//    instantly (`[动画表情: <caption> #tag]`) without re-running vision.
// 3) Pre-filters & stages candidate chat stickers for AI safety/privacy/taste auditing,
//    preventing NSFW, gore, QR-ads, personal selfies, or phone screenshots from entering the gallery.
// 4) Picks matching stickers for outbound `qq_send(sticker='...')` with anti-repeat rotation.

import crypto from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import { readImageInfo } from './native-ntqq/onebot-converter.mjs';

const SUPPORTED_EXT_RE = /\.(?:gif|png|jpe?g|webp)$/i;

function mimeFromExt(ext) {
  const e = String(ext || '').toLowerCase().replace(/^\./, '');
  if (e === 'gif') return 'image/gif';
  if (e === 'png') return 'image/png';
  if (e === 'webp') return 'image/webp';
  return 'image/jpeg';
}

export function normalizeStickerTags(rawTags) {
  const list = Array.isArray(rawTags)
    ? rawTags
    : String(rawTags || '').split(/[,，、;/|\s#]+/);
  const out = [];
  for (const item of list) {
    const clean = String(item || '')
      .trim()
      .replace(/^[#[\]【】()（）]+|[[\]【】()（）]+$/g, '')
      .slice(0, 12);
    if (!clean) continue;
    if (!out.some((x) => x.toLowerCase() === clean.toLowerCase())) {
      out.push(clean);
    }
    if (out.length >= 8) break;
  }
  return out;
}

function inferTagsFromFileName(fileName) {
  const base = path.basename(String(fileName || ''), path.extname(String(fileName || ''))).trim();
  if (!base || /^[0-9a-f_-]{12,}$/i.test(base) || /^(?:img|image|pic|mmexport|screenshot|微信图片|qq图片)[-_0-9]*$/i.test(base)) {
    return { tags: [], caption: '' };
  }
  const parts = base
    .split(/[_\-\s.·]+/)
    .map((s) => s.trim())
    .filter((s) => s.length >= 1 && s.length <= 12 && !/^\d+$/.test(s));
  const tags = normalizeStickerTags(parts.slice(0, 4));
  return {
    tags,
    caption: parts.join(' ').slice(0, 32),
  };
}

export function looksLikeScreenshotDimensions(width, height) {
  const w = Number(width) || 0;
  const h = Number(height) || 0;
  if (w <= 0 || h <= 0) return false;
  if (w < 36 || h < 36) return true;
  const ratio = w / h;
  if (ratio < 0.38 || ratio > 2.8) return true;
  // Typical vertical phone screenshot (e.g. 1080x2400) or full desktop capture (1920x1080)
  if (h >= 1280 && h / w >= 1.65) return true;
  if (w >= 1440 && w / h >= 1.55) return true;
  return false;
}

export class StickerStore {
  constructor(db, dataDir) {
    this.db = db;
    this.dataDir = path.resolve(dataDir);
    this.stickersDir = path.join(this.dataDir, 'stickers');
    this.auditStageDir = path.join(this.dataDir, 'media', 'sticker-audit');
    fs.mkdirSync(this.stickersDir, { recursive: true });
    fs.mkdirSync(this.auditStageDir, { recursive: true });
  }

  getByMd5(md5) {
    const clean = String(md5 || '').trim().toLowerCase();
    if (!clean) return null;
    const row = this.db.prepare(`SELECT * FROM stickers WHERE md5 = ? LIMIT 1`).get(clean);
    return row ? this._mapRow(row) : null;
  }

  _mapRow(row) {
    const filePath = row.file_name ? path.join(this.stickersDir, row.file_name) : '';
    const existsOnDisk = Boolean(filePath && fs.existsSync(filePath));
    return {
      md5: row.md5,
      status: row.status,
      fileName: row.file_name,
      filePath: existsOnDisk ? filePath : '',
      existsOnDisk,
      ext: row.ext,
      mimeType: row.mime_type || mimeFromExt(row.ext),
      width: Number(row.width) || 0,
      height: Number(row.height) || 0,
      fileSize: Number(row.file_size) || 0,
      tags: normalizeStickerTags(row.tags),
      tagsText: row.tags || '',
      caption: row.caption || '',
      rejectReason: row.reject_reason || '',
      sourceChat: row.source_chat || '',
      sourceUser: row.source_user || '',
      pinned: Boolean(row.pinned),
      seenCount: Number(row.seen_count) || 0,
      usedCount: Number(row.used_count) || 0,
      lastUsedMs: Number(row.last_used_ms) || 0,
      createdMs: Number(row.created_ms) || 0,
      updatedMs: Number(row.updated_ms) || 0,
    };
  }

  countApproved() {
    const row = this.db.prepare(`SELECT COUNT(*) AS cnt FROM stickers WHERE status = 'approved'`).get();
    return Number(row?.cnt) || 0;
  }

  getStats() {
    const rows = this.db.prepare(`SELECT status, COUNT(*) AS cnt FROM stickers GROUP BY status`).all();
    const byStatus = { approved: 0, rejected: 0, blocked: 0, candidate: 0, evicted: 0 };
    for (const r of rows) {
      byStatus[r.status] = Number(r.cnt) || 0;
    }
    return {
      ...byStatus,
      totalKnownMd5: Object.values(byStatus).reduce((a, b) => a + b, 0),
      topTags: this.getAvailableTags(24),
    };
  }

  listStickers({ status = 'approved', limit = 120, query = '' } = {}) {
    const lim = Math.max(1, Math.min(300, Number(limit) || 120));
    const q = String(query || '').trim().toLowerCase();
    let rows;
    if (status === 'all') {
      rows = this.db.prepare(
        `SELECT * FROM stickers ORDER BY pinned DESC, (status = 'approved') DESC, updated_ms DESC LIMIT ?`
      ).all(lim);
    } else {
      rows = this.db.prepare(
        `SELECT * FROM stickers WHERE status = ? ORDER BY pinned DESC, used_count DESC, updated_ms DESC LIMIT ?`
      ).all(status, lim);
    }
    let items = rows.map((r) => this._mapRow(r));
    if (status === 'approved') {
      items = items.filter((it) => it.existsOnDisk);
    }
    if (q) {
      items = items.filter((it) =>
        it.md5.includes(q)
        || it.caption.toLowerCase().includes(q)
        || it.tags.some((t) => t.toLowerCase().includes(q))
      );
    }
    return items;
  }

  getAvailableTags(maxTags = 18) {
    const rows = this.db.prepare(
      `SELECT file_name, tags FROM stickers WHERE status = 'approved' AND tags != '' ORDER BY pinned DESC, used_count DESC, updated_ms DESC LIMIT 200`
    ).all();
    const counts = new Map();
    for (const r of rows) {
      if (!r.file_name || !fs.existsSync(path.join(this.stickersDir, r.file_name))) continue;
      for (const t of normalizeStickerTags(r.tags)) {
        counts.set(t, (counts.get(t) || 0) + 1);
      }
    }
    return [...counts.entries()]
      .sort((a, b) => b[1] - a[1])
      .slice(0, maxTags)
      .map(([tag]) => tag);
  }

  /**
   * 0-Token MD5 semantic enrichment for incoming QQ messages:
   * - Increments `seen_count` on known stickers
   * - Replaces bare `[动画表情]` with `[动画表情: <caption> #tag]` when already recognized!
   * - Returns candidate media items eligible for background AI sticker collection.
   */
  inspectIncomingMessage({
    chatKey,
    msgId,
    userId,
    content,
    media = [],
    isOwner = false,
    stickersConfig = {},
    nowMs = Date.now(),
  }) {
    let nextContent = String(content ?? '');
    const candidates = [];
    if (!Array.isArray(media) || media.length === 0) {
      return { content: nextContent, candidates };
    }

    const autoCollect = stickersConfig?.enabled !== false && stickersConfig?.autoCollect !== false;
    const minSeen = Math.max(1, Number(stickersConfig?.minSeenToCollect) || 1);

    for (let idx = 0; idx < media.length; idx += 1) {
      const m = media[idx];
      if (!m || m.type !== 'image' || !m.isSticker || m.isMarketFace) continue;
      const md5 = String(m.md5 || '').trim().toLowerCase();
      if (!/^[0-9a-f]{16,64}$/.test(md5)) continue;

      const existing = this.getByMd5(md5);
      if (existing) {
        try {
          this.db.prepare(`UPDATE stickers SET seen_count = seen_count + 1, updated_ms = ? WHERE md5 = ?`).run(nowMs, md5);
        } catch {}

        if (existing.status !== 'blocked' && (existing.caption || existing.tags.length > 0)) {
          const tagBit = existing.tags.length > 0 ? ` #${existing.tags.slice(0, 2).join('/')}` : '';
          const desc = existing.caption ? `${existing.caption}${tagBit}` : existing.tags.join('/');
          if (nextContent.includes('[图片:[动画表情]]')) {
            nextContent = nextContent.replace('[图片:[动画表情]]', `[动画表情: ${desc}]`);
          } else {
            nextContent = nextContent.replace('[动画表情]', `[动画表情: ${desc}]`);
          }
        }

        if (
          autoCollect
          && existing.status === 'candidate'
          && (isOwner || existing.seenCount + 1 >= minSeen)
        ) {
          candidates.push({ chatKey, msgId, index: idx, userId, md5, mediaItem: m, tsMs: nowMs });
        }
        continue;
      }

      // Fast 0-token geometry & size pre-filter before even recording as a candidate
      if (looksLikeScreenshotDimensions(m.width, m.height)) continue;
      if (Number(m.fileSize) > 6 * 1024 * 1024) continue;

      this.db.prepare(`
        INSERT OR IGNORE INTO stickers (
          md5, status, width, height, file_size, source_chat, source_user, seen_count, created_ms, updated_ms
        ) VALUES (?, 'candidate', ?, ?, ?, ?, ?, 1, ?, ?)
      `).run(
        md5,
        Number(m.width) || 0,
        Number(m.height) || 0,
        Number(m.fileSize) || 0,
        String(chatKey || ''),
        String(userId || ''),
        nowMs,
        nowMs
      );

      if (autoCollect && (isOwner || minSeen <= 1)) {
        candidates.push({ chatKey, msgId, index: idx, userId, md5, mediaItem: m, tsMs: nowMs });
      }
    }

    return { content: nextContent, candidates };
  }

  approveSticker({
    md5 = '',
    rawPath,
    tags = [],
    caption = '',
    sourceChat = '',
    sourceUser = '',
    pinned = false,
    maxLibrarySize = 200,
    nowMs = Date.now(),
  }) {
    if (!rawPath || !fs.existsSync(rawPath)) {
      return { ok: false, error: 'Raw sticker file missing' };
    }
    const buf = fs.readFileSync(rawPath);
    if (buf.length < 128 || buf.length > 8 * 1024 * 1024) {
      return { ok: false, error: 'Sticker file size out of range (128B..8MB)' };
    }
    const info = readImageInfo(buf, rawPath);
    const finalMd5 = String(md5 || info.md5HexStr).trim().toLowerCase() || info.md5HexStr;
    const existing = this.getByMd5(finalMd5);
    if (existing?.status === 'blocked') {
      return { ok: false, error: 'Sticker MD5 is blocked by user' };
    }

    const fileName = `${finalMd5}.${info.ext}`;
    const dstPath = path.join(this.stickersDir, fileName);
    if (path.resolve(rawPath) !== path.resolve(dstPath)) {
      const tmp = `${dstPath}.tmp-${process.pid}-${Date.now()}`;
      fs.writeFileSync(tmp, buf);
      fs.renameSync(tmp, dstPath);
    }

    const cleanTags = normalizeStickerTags(tags);
    const cleanCaption = String(caption || '').replace(/\s+/g, ' ').trim().slice(0, 48);
    const mimeType = mimeFromExt(info.ext);

    this.db.prepare(`
      INSERT INTO stickers (
        md5, status, file_name, ext, mime_type, width, height, file_size,
        tags, caption, reject_reason, source_chat, source_user, pinned,
        seen_count, used_count, last_used_ms, created_ms, updated_ms
      ) VALUES (?, 'approved', ?, ?, ?, ?, ?, ?, ?, ?, '', ?, ?, ?, 1, 0, 0, ?, ?)
      ON CONFLICT(md5) DO UPDATE SET
        status = 'approved',
        file_name = excluded.file_name,
        ext = excluded.ext,
        mime_type = excluded.mime_type,
        width = excluded.width,
        height = excluded.height,
        file_size = excluded.file_size,
        tags = CASE WHEN excluded.tags != '' THEN excluded.tags ELSE stickers.tags END,
        caption = CASE WHEN excluded.caption != '' THEN excluded.caption ELSE stickers.caption END,
        reject_reason = '',
        pinned = MAX(stickers.pinned, excluded.pinned),
        updated_ms = excluded.updated_ms
    `).run(
      finalMd5,
      fileName,
      info.ext,
      mimeType,
      info.picWidth,
      info.picHeight,
      buf.length,
      cleanTags.join(','),
      cleanCaption,
      String(sourceChat || existing?.sourceChat || ''),
      String(sourceUser || existing?.sourceUser || ''),
      pinned ? 1 : 0,
      nowMs,
      nowMs
    );

    this.enforceMaxLibrarySize(maxLibrarySize);
    return { ok: true, sticker: this.getByMd5(finalMd5) };
  }

  rejectSticker(md5, { reason = 'rejected_by_audit', caption = '', nowMs = Date.now() } = {}) {
    const clean = String(md5 || '').trim().toLowerCase();
    if (!clean) return { ok: false };
    const cleanCap = String(caption || '').replace(/\s+/g, ' ').trim().slice(0, 48);
    this.db.prepare(`
      INSERT INTO stickers (md5, status, caption, reject_reason, created_ms, updated_ms)
      VALUES (?, 'rejected', ?, ?, ?, ?)
      ON CONFLICT(md5) DO UPDATE SET
        status = CASE WHEN stickers.status = 'blocked' THEN 'blocked' ELSE 'rejected' END,
        caption = CASE WHEN excluded.caption != '' THEN excluded.caption ELSE stickers.caption END,
        reject_reason = excluded.reject_reason,
        updated_ms = excluded.updated_ms
    `).run(clean, cleanCap, String(reason || '').slice(0, 60), nowMs, nowMs);
    return { ok: true };
  }

  blockAndDeleteSticker(md5, { nowMs = Date.now() } = {}) {
    const clean = String(md5 || '').trim().toLowerCase();
    if (!clean) return { ok: false, error: 'md5 is required' };
    const existing = this.getByMd5(clean);
    if (existing?.fileName) {
      try { fs.unlinkSync(path.join(this.stickersDir, existing.fileName)); } catch {}
    }
    for (const ext of ['gif', 'png', 'jpg', 'jpeg', 'webp']) {
      try { fs.unlinkSync(path.join(this.stickersDir, `${clean}.${ext}`)); } catch {}
    }
    this.db.prepare(`
      INSERT INTO stickers (md5, status, file_name, reject_reason, created_ms, updated_ms)
      VALUES (?, 'blocked', '', 'deleted_by_owner', ?, ?)
      ON CONFLICT(md5) DO UPDATE SET
        status = 'blocked',
        file_name = '',
        pinned = 0,
        reject_reason = 'deleted_by_owner',
        updated_ms = excluded.updated_ms
    `).run(clean, nowMs, nowMs);
    return { ok: true, md5: clean };
  }

  updateStickerMeta(md5, { tags = null, caption = null, pinned = null, nowMs = Date.now() } = {}) {
    const clean = String(md5 || '').trim().toLowerCase();
    const existing = this.getByMd5(clean);
    if (!existing) return { ok: false, error: 'Sticker not found' };
    const nextTags = tags !== null ? normalizeStickerTags(tags).join(',') : existing.tagsText;
    const nextCaption = caption !== null ? String(caption).replace(/\s+/g, ' ').trim().slice(0, 48) : existing.caption;
    const nextPinned = pinned !== null ? (pinned ? 1 : 0) : (existing.pinned ? 1 : 0);
    this.db.prepare(`
      UPDATE stickers SET tags = ?, caption = ?, pinned = ?, updated_ms = ? WHERE md5 = ?
    `).run(nextTags, nextCaption, nextPinned, nowMs, clean);
    return { ok: true, sticker: this.getByMd5(clean) };
  }

  enforceMaxLibrarySize(maxSize = 200) {
    const cap = Math.max(10, Number(maxSize) || 200);
    const total = this.countApproved();
    if (total <= cap) return 0;
    const excess = total - cap;
    const victims = this.db.prepare(`
      SELECT md5, file_name FROM stickers
      WHERE status = 'approved' AND pinned = 0
      ORDER BY used_count ASC, updated_ms ASC
      LIMIT ?
    `).all(excess);
    for (const v of victims) {
      if (v.file_name) {
        try { fs.unlinkSync(path.join(this.stickersDir, v.file_name)); } catch {}
      }
      this.db.prepare(`UPDATE stickers SET status = 'evicted', file_name = '' WHERE md5 = ?`).run(v.md5);
    }
    return victims.length;
  }

  importLocalFile(filePath, { tags = '', caption = '', pinned = true, maxLibrarySize = 200 } = {}) {
    const abs = path.resolve(String(filePath || '').trim());
    if (!abs || !fs.existsSync(abs) || !fs.statSync(abs).isFile()) {
      return { ok: false, error: `文件不存在: ${filePath}` };
    }
    if (!SUPPORTED_EXT_RE.test(abs)) {
      return { ok: false, error: '仅支持导入 .gif / .png / .jpg / .webp 表情包图片' };
    }
    const inferred = inferTagsFromFileName(abs);
    const finalTags = normalizeStickerTags(tags || inferred.tags);
    const finalCaption = String(caption || inferred.caption || '').trim();
    const buf = fs.readFileSync(abs);
    const info = readImageInfo(buf, abs);
    // Unblock if the owner explicitly manually imports this file
    this.db.prepare(`DELETE FROM stickers WHERE md5 = ? AND status = 'blocked'`).run(info.md5HexStr);
    return this.approveSticker({
      md5: info.md5HexStr,
      rawPath: abs,
      tags: finalTags.length > 0 ? finalTags : ['表情'],
      caption: finalCaption,
      sourceChat: 'local_import',
      sourceUser: 'owner',
      pinned,
      maxLibrarySize,
    });
  }

  importDirectory(dirPath, { pinned = true, maxLibrarySize = 200 } = {}) {
    const abs = path.resolve(String(dirPath || '').trim());
    if (!abs || !fs.existsSync(abs)) {
      return { ok: false, error: `路径不存在: ${dirPath}` };
    }
    const st = fs.statSync(abs);
    if (st.isFile()) {
      const single = this.importLocalFile(abs, { pinned, maxLibrarySize });
      return single.ok
        ? { ok: true, importedCount: 1, skippedCount: 0, stickers: [single.sticker] }
        : single;
    }
    if (!st.isDirectory()) {
      return { ok: false, error: '无效的文件夹或图片路径' };
    }
    let importedCount = 0;
    let skippedCount = 0;
    const stickers = [];
    for (const entry of fs.readdirSync(abs, { withFileTypes: true })) {
      if (!entry.isFile() || !SUPPORTED_EXT_RE.test(entry.name)) continue;
      if (importedCount >= 150) break;
      const res = this.importLocalFile(path.join(abs, entry.name), { pinned, maxLibrarySize });
      if (res.ok && res.sticker) {
        importedCount += 1;
        stickers.push(res.sticker);
      } else {
        skippedCount += 1;
      }
    }
    return { ok: true, importedCount, skippedCount, stickers };
  }

  /**
   * Picks the best approved sticker matching an emotion/tag/keyword query,
   * rotating naturally to avoid repeating the same image twice in a row.
   */
  pickSticker(query = '', { nowMs = Date.now() } = {}) {
    const items = this.listStickers({ status: 'approved', limit: 250 });
    if (items.length === 0) return null;
    const q = String(query || '').trim().toLowerCase();

    let best = null;
    let bestScore = -Infinity;

    for (const it of items) {
      let score = it.pinned ? 2 : 0;
      if (q && q !== 'random' && q !== '任意' && q !== '随机') {
        if (it.md5 === q || (q.length >= 6 && it.md5.startsWith(q))) {
          score += 120;
        } else {
          let matched = false;
          for (const t of it.tags) {
            const tl = t.toLowerCase();
            if (tl === q) { score += 28; matched = true; }
            else if (tl.includes(q) || q.includes(tl)) { score += 15; matched = true; }
          }
          const capLow = it.caption.toLowerCase();
          if (capLow && (capLow.includes(q) || q.split(/\s+/).some((w) => w.length >= 2 && capLow.includes(w)))) {
            score += 12;
            matched = true;
          }
          if (!matched) {
            score -= 8;
          }
        }
      }

      const sinceUsedMs = it.lastUsedMs > 0 ? Math.max(0, nowMs - it.lastUsedMs) : Infinity;
      if (sinceUsedMs < 180_000) score -= 22;
      else if (sinceUsedMs < 600_000) score -= 10;

      // Mild randomness so multiple stickers sharing the same tag ("急了") rotate cleanly
      score += (crypto.randomInt(0, 450) / 100);

      if (score > bestScore) {
        bestScore = score;
        best = it;
      }
    }

    if (!best) return null;
    // If the model asked for a specific tag (e.g. "晚安") and zero stickers matched at all,
    // only return a fallback sticker when query was generic; avoid sending a totally wrong emotion!
    if (q && !['random', '任意', '随机', '表情', '斗图'].includes(q) && bestScore < 0) {
      return null;
    }

    try {
      this.db.prepare(
        `UPDATE stickers SET used_count = used_count + 1, last_used_ms = ?, updated_ms = ? WHERE md5 = ?`
      ).run(nowMs, nowMs, best.md5);
    } catch {}

    return best;
  }

  stagePreviewForAudit(previewSrcPath, md5) {
    this.sweepAuditStageDir();
    if (!previewSrcPath || !fs.existsSync(previewSrcPath)) return '';
    const buf = fs.readFileSync(previewSrcPath);
    if (buf.length < 64 || buf.length > 6 * 1024 * 1024) return '';
    const info = readImageInfo(buf, previewSrcPath);
    const safeExt = (info.ext === 'png' || info.ext === 'webp') ? info.ext : 'jpg';
    const token = crypto.randomBytes(16).toString('hex');
    const staged = path.join(this.auditStageDir, `stk_${token}.${safeExt}`);
    fs.writeFileSync(staged, buf);
    return staged;
  }

  sweepAuditStageDir(maxAgeMs = 15 * 60 * 1000) {
    try {
      const now = Date.now();
      for (const e of fs.readdirSync(this.auditStageDir, { withFileTypes: true })) {
        if (!e.isFile() || !e.name.startsWith('stk_')) continue;
        const full = path.join(this.auditStageDir, e.name);
        try {
          if (now - fs.statSync(full).mtimeMs > maxAgeMs) fs.unlinkSync(full);
        } catch {}
      }
    } catch {}
  }
}

export function buildStickerAuditPrompt(stagedItems, personaHint = '活泼网瘾女高中生（千早爱音 / 少女乐队风格）') {
  const listText = stagedItems
    .map((it, idx) => `${idx + 1}. md5="${it.md5}" previewPath=${JSON.stringify(it.stagedPreviewPath)}`)
    .join('\n');

  return [
    `[STICKER_AUDIT]`,
    `You are an automated QQ sticker safety & meme curator for persona: ${personaHint}.`,
    `Call read_file ONCE on each previewPath below to inspect the image visually, then output ONLY a valid JSON array (no markdown fences, no extra prose, do NOT call any other tool).`,
    ``,
    `Hard Safety & Privacy Reject Rules (set "approve": false if ANY match):`,
    `1. NSFW, sexual/suggestive, fetishes, gore,恐怖恶心, hate/abuse, or political content.`,
    `2. QR codes, payment codes, ads, watermarks promoting external groups/links.`,
    `3. Private real-person selfies/candid photos (protect group members' privacy!), ID/documents, long chat-log screenshots, UI/code screenshots, or plain scenery photos.`,
    `4. Blurry/unreadable or meaningless blank images.`,
    ``,
    `Approve Criteria ("approve": true):`,
    `- Safe, funny, expressive anime/ACG reaction memes (especially Bandori/MyGO/Anon/cute anime girls), cute cat/dog reaction memes, or classic clean internet reaction memes suitable for playful QQ banter.`,
    `- Provide 2 to 4 concise Chinese emotion/meme trigger tags in "tags" (e.g. ["得意","求夸"], ["急了","破防"], ["问号","疑惑"], ["无语","流汗"], ["委屈","哭哭"], ["偷笑","吃瓜"], ["比心","贴贴"]) and a <=24-char Chinese visual+text description in "caption".`,
    `- Even when "approve": false (for harmless screenshots/photos), provide a brief safe "caption" (<=20 chars) and "reason".`,
    ``,
    `Candidates:`,
    listText,
    ``,
    `Required JSON output format:`,
    `[{"md5":"...","approve":true,"tags":["标签1","标签2"],"caption":"简短画面与配字描述","reason":""}]`,
  ].join('\n');
}

export function parseStickerAuditResponse(rawText) {
  const txt = String(rawText || '').trim();
  if (!txt) return [];
  const stripped = txt.replace(/^```(?:json)?\s*/i, '').replace(/\s*```$/i, '').trim();
  const start = stripped.indexOf('[');
  const end = stripped.lastIndexOf(']');
  if (start < 0 || end <= start) return [];
  try {
    const arr = JSON.parse(stripped.slice(start, end + 1));
    if (!Array.isArray(arr)) return [];
    return arr
      .filter((x) => x && typeof x === 'object' && typeof x.md5 === 'string')
      .map((x) => ({
        md5: x.md5.trim().toLowerCase(),
        approve: x.approve === true,
        tags: normalizeStickerTags(x.tags),
        caption: String(x.caption || '').replace(/\s+/g, ' ').trim().slice(0, 48),
        reason: String(x.reason || '').replace(/\s+/g, ' ').trim().slice(0, 48),
      }));
  } catch {
    return [];
  }
}
