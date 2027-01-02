import path from 'node:path';
import { pathToFileURL } from 'node:url';
import {
  faceBubble,
  MAX_QQ_FACES,
  parseFaceMarkers,
  stripValidFaceMarkers,
} from './qq-faces.mjs';
import { rateWindow } from './rate-window.mjs';
import { containsSticker } from './sticker-command.mjs';
import { auditOutboundText, mdToPlain, splitForQQ } from './text-utils.mjs';

export function parseChatKey(chatKey) {
  const m = /^(group|private):(\d+)$/.exec(String(chatKey ?? '').trim());
  if (!m) return null;
  return { kind: m[1], id: m[2], key: `${m[1]}:${m[2]}` };
}

/**
 * Strips robotic redundant QQ quote-reply boxes (`reply_to_msg_id`):
 * - In `private:*`, never quote-reply the latest 3 human bubbles; only keep `reply_to_msg_id`
 *   when explicitly reaching back 3+ human messages to an older topic.
 * - In `group:*`, strip `reply_to_msg_id` when replying uninterrupted to the speaker at the
 *   bottom of the chat, and preserve it when another group member intervened in between.
 */
export function resolveEffectiveReplyToMsgId(memory, chatKey, rawReplyToMsgId) {
  const clean = String(rawReplyToMsgId ?? '').trim();
  if (!clean) return null;
  const isPrivate = String(chatKey || '').startsWith('private:');
  if (!memory || typeof memory.getRecentMessages !== 'function') return isPrivate ? null : clean;
  const recent = memory.getRecentMessages(chatKey, { limit: 8 });
  const idx = recent.findLastIndex((m) => m?.msgId != null && String(m.msgId) === clean);
  if (isPrivate) {
    if (idx === -1) return null;
    const humanAfter = recent.slice(idx + 1).filter((m) => !m.isSelf).length;
    return humanAfter >= 3 ? clean : null;
  }
  if (idx === -1) return clean;
  const targetAuthor = String(recent[idx]?.userId ?? '');
  const otherHumanSpokeAfter = recent.slice(idx + 1).some((m) => !m.isSelf && String(m.userId ?? '') !== targetAuthor);
  return otherHumanSpokeAfter ? clean : null;
}

export function isUserDenied(config, userId) {
  const uid = String(userId ?? '').trim();
  if (!uid) return false;
  const deniedUsers = config?.deny?.users || [];
  return Array.isArray(deniedUsers) && deniedUsers.includes(uid);
}

export function isChatAllowed(config, chatKey) {
  const parsed = parseChatKey(chatKey);
  if (!parsed) return false;
  const denyList = parsed.kind === 'group' ? (config?.deny?.groups || []) : (config?.deny?.private || []);
  const allowList = parsed.kind === 'group' ? (config?.allow?.groups || []) : (config?.allow?.private || []);
  if (denyList.includes(parsed.id)) return false;
  if (parsed.kind === 'private' && isUserDenied(config, parsed.id)) return false;
  if (parsed.kind === 'private') {
    const ownerQQ = String(config?.ownerQQ ?? '').trim();
    if (ownerQQ && parsed.id === ownerQQ) return true;
  }
  if (allowList.length > 0) return allowList.includes(parsed.id);
  return config?.allowAllWhenEmpty === true;
}

/**
 * Two-tier group speaking check:
 * Even when a group is in `allow.groups` (whitelisted for listening/memory/context),
 * when `allow.speakGroups` is configured as an Array, the group MUST ALSO be checked
 * in `allow.speakGroups` before the bot is allowed to speak or poke in that group.
 */
export function isChatSpeakAllowed(config, chatKey) {
  if (!isChatAllowed(config, chatKey)) return false;
  const parsed = parseChatKey(chatKey);
  if (!parsed) return false;
  if (parsed.kind !== 'group') return true;
  if (Array.isArray(config?.allow?.speakGroups)) {
    return config.allow.speakGroups.map((x) => String(x).trim()).includes(parsed.id);
  }
  return true;
}

export class SafeOneBotHttpClient {
  constructor({
    config,
    httpUrl = 'http://127.0.0.1:3000',
    httpToken = '',
    knownSecrets = [],
    paceMs = 650,
    fetchImpl = globalThis.fetch,
    wsActionCaller = null,
  }) {
    this.config = config;
    this.httpUrl = String(httpUrl).replace(/\/+$/, '');
    this.httpToken = String(httpToken || '');
    this.knownSecrets = new Set(knownSecrets.filter(Boolean));
    if (this.httpToken) this.knownSecrets.add(this.httpToken);
    this.paceMs = paceMs;
    this.fetchImpl = fetchImpl;
    this.wsActionCaller = wsActionCaller;
    this.sendTimestamps = [];
  }

  setWsActionCaller(fn) {
    this.wsActionCaller = fn;
  }

  updateEndpoint({ httpUrl, httpToken, wsToken } = {}) {
    if (httpUrl) this.httpUrl = String(httpUrl).replace(/\/+$/, '');
    if (httpToken !== undefined) {
      this.httpToken = String(httpToken || '');
      if (this.httpToken) this.knownSecrets.add(this.httpToken);
    }
    if (wsToken) this.knownSecrets.add(String(wsToken));
  }

  addSecret(secret) {
    if (secret && String(secret).length >= 8) this.knownSecrets.add(String(secret));
  }

  sendBudget(nowMs = Date.now()) {
    const limits = this.config.social?.rateLimit ?? {};
    return {
      minute: rateWindow(this.sendTimestamps, nowMs, 60_000, Number(limits.maxSendsPerMinute) || 32),
      hour: rateWindow(this.sendTimestamps, nowMs, 3_600_000, Number(limits.maxSendsPerHour) || 480),
    };
  }

  _checkSendRateLimit(nowMs = Date.now()) {
    const limits = this.config.social?.rateLimit ?? {};
    const maxMin = Number(limits.maxSendsPerMinute) || 32;
    const maxHr = Number(limits.maxSendsPerHour) || 480;
    this.sendTimestamps = this.sendTimestamps.filter((t) => nowMs - t < 3_600_000);
    const inLastMin = this.sendTimestamps.filter((t) => nowMs - t < 60_000).length;
    if (inLastMin >= maxMin) {
      return { ok: false, error: `Rate limit exceeded: >= ${maxMin} sends in the last minute.` };
    }
    if (this.sendTimestamps.length >= maxHr) {
      return { ok: false, error: `Rate limit exceeded: >= ${maxHr} sends in the last hour.` };
    }
    return { ok: true };
  }

  async call(action, params = {}, { timeoutMs = 10_000 } = {}) {
    // Prefer active Reverse WS action RPC (Lagrange.OneBot / NapCat / native-ntqq) when available!
    if (typeof this.wsActionCaller === 'function') {
      const wsRes = await this.wsActionCaller(action, params, { timeoutMs });
      if (wsRes && wsRes.handled) return wsRes.data;
    }
    const res = await this.fetchImpl(`${this.httpUrl}/${action}`, {
      method: 'POST',
      headers: {
        'content-type': 'application/json',
        ...(this.httpToken ? { authorization: `Bearer ${this.httpToken}` } : {}),
      },
      body: JSON.stringify(params),
      signal: AbortSignal.timeout(timeoutMs),
    });
    if (!res.ok) {
      throw new Error(`OneBot HTTP ${res.status} on ${action}`);
    }
    const body = await res.json();
    if (body.status !== 'ok' || body.retcode !== 0) {
      throw new Error(`OneBot ${action} failed: retcode=${body.retcode} ${body.wording ?? ''}`);
    }
    return body.data;
  }

  async getStatus() {
    const login = await this.call('get_login_info');
    let status = {};
    try { status = await this.call('get_status'); } catch {}
    return {
      userId: String(login?.user_id ?? ''),
      nickname: String(login?.nickname ?? ''),
      online: status?.online ?? true,
      good: status?.good ?? true,
    };
  }

  async getGroupMembers(chatKey, limit = 50) {
    const parsed = parseChatKey(chatKey);
    if (!parsed || parsed.kind !== 'group' || !isChatAllowed(this.config, chatKey)) {
      throw new Error(`Access denied for chatKey: ${chatKey}`);
    }
    const list = await this.call('get_group_member_list', { group_id: Number(parsed.id) });
    const arr = Array.isArray(list) ? list : [];
    return arr.slice(0, Math.min(100, Math.max(1, Number(limit) || 50))).map((m) => ({
      userId: String(m.user_id),
      nickname: m.card || m.nickname || '',
      role: m.role || 'member',
    }));
  }

  async getForwardMessage(chatKey, forwardId) {
    if (!isChatAllowed(this.config, chatKey)) {
      throw new Error(`Access denied for chatKey: ${chatKey}`);
    }
    return this.call('get_forward_msg', { id: String(forwardId) });
  }

  async sendPoke(chatKey, targetUserId) {
    const parsed = parseChatKey(chatKey);
    if (!parsed || !isChatAllowed(this.config, chatKey)) {
      return { ok: false, error: `Chat ${chatKey} is not in allowlist.` };
    }
    if (!isChatSpeakAllowed(this.config, chatKey)) {
      return { ok: false, error: `Refused: ${chatKey} is in whitelist (listen-only), not selected for speaking.` };
    }
    try {
      if (parsed.kind === 'group') {
        await this.call('group_poke', { group_id: Number(parsed.id), user_id: Number(targetUserId) });
      } else {
        await this.call('friend_poke', { user_id: Number(targetUserId || parsed.id) });
      }
      return { ok: true, poked: String(targetUserId || parsed.id) };
    } catch (err) {
      return { ok: false, error: err?.message ?? String(err) };
    }
  }

  /**
   * Unified safe message sender:
   * - Validates fail-closed whitelist & speakGroups
   * - Enforces rate limits
   * - Strips Markdown -> QQ plain text
   * - Validates/limits native QQ faces (MAX_QQ_FACES = 2) or strips when allowSystemFaces === false
   * - Audits outbound text against known secrets & local paths (including joined text across faces/bubbles)
   * - Splits long lines without breaking UTF-16 pairs or native QQ faces
   * - Supports optional quote-reply, @mention, screenshot/sticker image, StickerStore meme, and SILK voice PTT
   */
  async sendMessages({
    chatKey,
    messages,
    replyToMsgId = null,
    atUserId = null,
    imagePath = null,
    isSticker = false,
    stickerItem = null,
    voiceItem = null,
    nowMs = Date.now(),
  }) {
    const parsed = parseChatKey(chatKey);
    if (!parsed) return { ok: false, error: `Invalid chat_key: ${chatKey}` };
    if (!isChatAllowed(this.config, chatKey)) {
      return { ok: false, error: `Refused: ${chatKey} is not allowed by whitelist policy.` };
    }
    if (!isChatSpeakAllowed(this.config, chatKey)) {
      return { ok: false, error: `Refused: ${chatKey} is in whitelist (listen-only), not selected for speaking.` };
    }

    const allowSystemFaces = this.config?.stickers?.allowSystemFaces !== false;
    const rawList = messages == null ? [] : (Array.isArray(messages) ? messages : [messages]);
    const cleanBubbles = [];
    const secrets = [...this.knownSecrets];
    const visibleTexts = [];
    let remaining = MAX_QQ_FACES;

    for (const item of rawList) {
      if (item != null && typeof item !== 'string') return { ok: false, error: 'Use text bubbles in messages.' };
      let plain = mdToPlain(String(item ?? ''));
      if (!allowSystemFaces && plain) {
        plain = stripValidFaceMarkers(plain);
      }
      if (!plain) continue;
      if (containsSticker(plain)) return { ok: false, error: 'Invalid sticker reference.' };
      const plan = parseFaceMarkers(plain, remaining);
      if (plan.error) return { ok: false, error: plan.error };
      if (isSticker && plan.faces.length) return { ok: false, error: 'Choose either QQ faces or a sticker.' };
      remaining -= plan.faces.length;
      const fragments = [];
      let start = 0;
      for (const chunk of splitForQQ(plan.text, 3800)) {
        const bubble = faceBubble(chunk, plan.faces, start);
        cleanBubbles.push(bubble);
        if (plan.faces.length) {
          for (const seg of bubble.segments) if (seg.type === 'text') fragments.push(seg.data.text);
        }
        start += chunk.length;
      }
      const visible = plan.faces.length ? fragments.join('') : plain;
      visibleTexts.push(visible);
      for (const text of plan.faces.length ? [plain, ...fragments, visible] : [plain]) {
        const audit = auditOutboundText(text, secrets);
        if (!audit.ok) return { ok: false, error: audit.reason, blockedBySecurity: true };
      }
    }
    if (remaining < MAX_QQ_FACES && visibleTexts.length > 1) {
      const audit = auditOutboundText(visibleTexts.join(''), secrets);
      if (!audit.ok) return { ok: false, error: audit.reason, blockedBySecurity: true };
    }

    const cleanVoicePath = voiceItem?.path ? String(voiceItem.path).trim() : '';
    if (cleanVoicePath) {
      const vAudit = auditOutboundText(String(voiceItem?.spokenText ?? ''), secrets);
      if (!vAudit.ok) {
        return { ok: false, error: vAudit.reason, blockedBySecurity: true };
      }
    }

    const cleanImagePath = imagePath ? String(imagePath).trim() : '';
    const cleanStickerPath = stickerItem?.path ? String(stickerItem.path).trim() : '';
    if (cleanBubbles.length === 0 && !cleanImagePath && !cleanStickerPath && !cleanVoicePath) {
      return { ok: false, error: 'Nothing to send after plain-text sanitization.' };
    }

    const sentIds = [];
    const sentTexts = [];
    const action = parsed.kind === 'group' ? 'send_group_msg' : 'send_private_msg';

    for (let i = 0; i < cleanBubbles.length; i += 1) {
      const rl = this._checkSendRateLimit(nowMs + i * 100);
      if (!rl.ok) {
        return { ok: sentIds.length > 0, partial: sentIds.length > 0, sentIds, sentTexts, error: rl.error };
      }

      if (i > 0 && this.paceMs > 0) {
        const delay = Math.min(1400, Math.max(300, Math.round(this.paceMs + cleanBubbles[i].content.length * 18)));
        await new Promise((r) => setTimeout(r, delay));
      }

      const segments = [];
      if (i === 0 && replyToMsgId != null && String(replyToMsgId).trim() !== '') {
        segments.push({ type: 'reply', data: { id: String(replyToMsgId).trim() } });
      }
      if (i === 0 && parsed.kind === 'group' && atUserId != null && String(atUserId).trim() !== '') {
        segments.push({ type: 'at', data: { qq: String(atUserId).trim() } });
        segments.push({ type: 'text', data: { text: ' ' } });
      }
      segments.push(...cleanBubbles[i].segments);

      const payload = parsed.kind === 'group'
        ? { group_id: Number(parsed.id), message: segments }
        : { user_id: Number(parsed.id), message: segments };

      let data;
      try {
        data = await this.call(action, payload);
      } catch (err) {
        return {
          ok: sentIds.length > 0,
          partial: sentIds.length > 0,
          sentIds,
          sentTexts,
          error: err?.message ?? String(err),
        };
      }
      this.sendTimestamps.push(Date.now());
      sentIds.push(data?.message_id != null ? String(data.message_id) : null);
      sentTexts.push(cleanBubbles[i].content);
    }

    let sentImage = false;
    if (cleanImagePath) {
      const rl = this._checkSendRateLimit(nowMs + cleanBubbles.length * 100);
      if (!rl.ok) {
        return { ok: sentIds.length > 0, partial: sentIds.length > 0, sentIds, sentTexts, sentImage: false, error: rl.error };
      }
      if (cleanBubbles.length > 0 && this.paceMs > 0) {
        await new Promise((r) => setTimeout(r, Math.min(600, this.paceMs)));
      }
      const fileUri = pathToFileURL(path.resolve(cleanImagePath)).href;
      const imgSegments = [];
      if (isSticker && !cleanBubbles.length) {
        if (String(replyToMsgId ?? '').trim()) imgSegments.push({ type: 'reply', data: { id: String(replyToMsgId).trim() } });
        if (parsed.kind === 'group' && String(atUserId ?? '').trim()) imgSegments.push({ type: 'at', data: { qq: String(atUserId).trim() } });
      }
      imgSegments.push({
        type: 'image',
        data: {
          file: fileUri,
          path: cleanImagePath,
          ...(isSticker ? { subType: 1, summary: '[动画表情]' } : {}),
        },
      });
      const imgPayload = parsed.kind === 'group'
        ? { group_id: Number(parsed.id), message: imgSegments }
        : { user_id: Number(parsed.id), message: imgSegments };
      try {
        const imgData = await this.call(action, imgPayload, { timeoutMs: 30_000 });
        this.sendTimestamps.push(Date.now());
        sentIds.push(imgData?.message_id != null ? String(imgData.message_id) : null);
        sentTexts.push(isSticker ? '[表情包]' : '[图片:桌面截图]');
        sentImage = true;
      } catch (err) {
        return {
          ok: sentIds.length > 0,
          partial: sentIds.length > 0,
          sentIds,
          sentTexts,
          sentImage: false,
          error: isSticker ? 'Sticker delivery unconfirmed. Check history before retrying.' : `Image send failed: ${err?.message ?? String(err)}`,
        };
      }
    }

    let sentSticker = false;
    if (cleanStickerPath) {
      const rl = this._checkSendRateLimit(nowMs + (cleanBubbles.length + (sentImage ? 1 : 0)) * 100);
      if (!rl.ok) {
        return { ok: sentIds.length > 0, partial: sentIds.length > 0, sentIds, sentTexts, sentSticker: false, error: rl.error };
      }
      if ((cleanBubbles.length > 0 || sentImage) && this.paceMs > 0) {
        await new Promise((r) => setTimeout(r, Math.min(550, this.paceMs)));
      }
      const stickerUri = pathToFileURL(path.resolve(cleanStickerPath)).href;
      const stickerSegs = [];
      if (cleanBubbles.length === 0 && replyToMsgId != null && String(replyToMsgId).trim() !== '') {
        stickerSegs.push({ type: 'reply', data: { id: String(replyToMsgId).trim() } });
      }
      stickerSegs.push({
        type: 'image',
        data: {
          file: stickerUri,
          path: cleanStickerPath,
          subType: 1,
          summary: '[动画表情]',
        },
      });
      const stkPayload = parsed.kind === 'group'
        ? { group_id: Number(parsed.id), message: stickerSegs }
        : { user_id: Number(parsed.id), message: stickerSegs };
      try {
        const stkData = await this.call(action, stkPayload, { timeoutMs: 25_000 });
        this.sendTimestamps.push(Date.now());
        sentIds.push(stkData?.message_id != null ? String(stkData.message_id) : null);
        const label = String(stickerItem?.label || stickerItem?.caption || stickerItem?.tags || '动画表情').trim();
        sentTexts.push(`[动画表情:${label}]`);
        sentSticker = true;
      } catch (err) {
        return {
          ok: sentIds.length > 0,
          partial: sentIds.length > 0,
          sentIds,
          sentTexts,
          sentSticker: false,
          error: `Sticker send failed: ${err?.message ?? String(err)}`,
        };
      }
    }

    let sentVoice = false;
    if (cleanVoicePath) {
      const rl = this._checkSendRateLimit(nowMs + (cleanBubbles.length + (sentImage ? 1 : 0)) * 100);
      if (!rl.ok) {
        return { ok: sentIds.length > 0, partial: sentIds.length > 0, sentIds, sentTexts, sentVoice: false, error: rl.error };
      }
      if ((cleanBubbles.length > 0 || sentImage) && this.paceMs > 0) {
        await new Promise((r) => setTimeout(r, Math.min(600, this.paceMs)));
      }
      const voiceUri = pathToFileURL(path.resolve(cleanVoicePath)).href;
      const recSegments = [{
        type: 'record',
        data: {
          file: voiceUri,
          path: cleanVoicePath,
          duration: Number(voiceItem?.duration) || 1,
          waveAmplitudes: Array.isArray(voiceItem?.waveAmplitudes) ? voiceItem.waveAmplitudes : undefined,
          formatType: voiceItem?.formatType ?? 1,
        },
      }];
      const recPayload = parsed.kind === 'group'
        ? { group_id: Number(parsed.id), message: recSegments }
        : { user_id: Number(parsed.id), message: recSegments };
      try {
        const recData = await this.call(action, recPayload, { timeoutMs: 30_000 });
        this.sendTimestamps.push(Date.now());
        sentIds.push(recData?.message_id != null ? String(recData.message_id) : null);
        const durTag = Number(voiceItem?.duration) ? `${Number(voiceItem.duration)}s` : '语音';
        sentTexts.push(`[语音:${durTag}] ${String(voiceItem?.spokenText || '').trim()}`.trim());
        sentVoice = true;
      } catch (err) {
        return {
          ok: sentIds.length > 0,
          partial: sentIds.length > 0,
          sentIds,
          sentTexts,
          sentVoice: false,
          error: `Voice send failed: ${err?.message ?? String(err)}`,
        };
      }
    }

    return {
      ok: true,
      chatKey: parsed.key,
      count: sentIds.length,
      sentIds,
      sentTexts,
      ...(sentImage ? { sentImage: true } : {}),
      ...(sentSticker ? { sentSticker: true } : {}),
      ...(sentVoice ? { sentVoice: true } : {}),
    };
  }
}
