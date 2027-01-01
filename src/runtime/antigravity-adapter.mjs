// Antigravity-native Runtime Adapter using `agentapi` + `ConversationService`.
// Implements bounded episode rotation (reusing 1 conversation for up to N turns
// within an active window so prefix prompt-caching stays hot, then retiring &
// auto-archiving before context can ever bloat!).

import { execFile } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { promisify } from 'node:util';
import { packChatTurn, resolveChatFrame } from '../memory/chat-context.mjs';
import {
  extractTurnTranscript,
  inspectTurnCompletionFromTranscript,
  inspectTurnSubagentState,
  parsePromptSections,
} from './transcript-reader.mjs';

const execFileAsync = promisify(execFile);

async function withDeadline(operation, timeoutMs) {
  let timer;
  try {
    return await Promise.race([
      operation,
      new Promise((_, reject) => {
        timer = setTimeout(() => reject(Object.assign(new Error('deadline'), { code: 'ETIMEDOUT' })), timeoutMs);
      }),
    ]);
  } finally {
    clearTimeout(timer);
  }
}

export function resolveWindowsAgentApiTarget(agentapiBin = 'agentapi.bat') {
  const candidates = [];
  if (agentapiBin && path.isAbsolute(agentapiBin)) {
    candidates.push(agentapiBin);
  }
  candidates.push(path.join(os.homedir(), '.gemini', 'antigravity', 'bin', 'agentapi.bat'));
  if (process.env.LOCALAPPDATA) {
    candidates.push(path.join(process.env.LOCALAPPDATA, 'Programs', 'antigravity', 'resources', 'bin', 'language_server.exe'));
    candidates.push(path.join(process.env.LOCALAPPDATA, 'Programs', 'Antigravity', 'resources', 'bin', 'language_server.exe'));
  }

  for (const cand of candidates) {
    if (!cand || !fs.existsSync(cand)) continue;
    if (/\.exe$/i.test(cand)) {
      return { bin: cand, prefixArgs: ['agentapi'], shell: false };
    }
    if (/\.bat$|\.cmd$/i.test(cand)) {
      try {
        const raw = fs.readFileSync(cand, 'utf8');
        const m = /"([^"]+\.exe)"\s+agentapi\s+%\*/i.exec(raw) || /(\S+\.exe)\s+agentapi\s+%\*/i.exec(raw);
        if (m && fs.existsSync(m[1])) {
          return { bin: m[1], prefixArgs: ['agentapi'], shell: false };
        }
      } catch {}
      return { bin: cand, prefixArgs: [], shell: true };
    }
  }

  const isBat = /\.bat$|\.cmd$/i.test(String(agentapiBin || ''));
  return { bin: agentapiBin || 'agentapi.bat', prefixArgs: [], shell: isBat };
}

const UUID_RE = /[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}/i;

// execFile errors normally include argv, i.e. the complete QQ prompt. Only
// expose a fixed diagnostic, never argv, stderr or response bodies.
function agentApiFailure(action, err) {
  const raw = String(err?.stderr || err?.stdout || err?.message || '');
  const detail = raw.startsWith('Command failed:') ? String(err?.stderr || '') : raw;
  let reason = 'command failed';
  if (err?.killed || err?.signal || err?.code === 'ETIMEDOUT') reason = 'timeout or interruption';
  else if (err?.code === 'ENOENT') reason = 'executable not found';
  else if (/--as-user|only be used by a sidecar/i.test(detail)) reason = 'as-user unsupported';
  else if (/invalid profile model alias/i.test(detail)) reason = 'invalid profile model alias';
  else if (/(?:profile|--profile).*(?:unrecognized|unknown|not found|invalid|unsupported)|(?:unknown|invalid|unsupported|no such).*(?:profile|--profile)/i.test(detail)) reason = 'invalid profile';
  else if (/conversation.*(?:not found|deleted|archived|does not exist)|no such conversation/i.test(detail)) reason = 'conversation unavailable';
  const error = new Error('agentapi ' + action + ': ' + reason);
  error.profileRejected = reason.startsWith('invalid profile');
  error.conversationGone = reason === 'conversation unavailable';
  error.asUserUnsupported = reason === 'as-user unsupported';
  return error;
}

export function parseConversationId(stdout) {
  const text = String(stdout ?? '').trim();
  if (!text) return null;
  try {
    const parsed = JSON.parse(text);
    const candidate = parsed.conversationId || parsed.conversation_id || parsed.id || parsed.conversation?.id;
    if (candidate) return String(candidate);
  } catch {}
  const m = UUID_RE.exec(text);
  if (m) return m[0];
  const line = text.split(/\r?\n/).map((l) => l.trim()).filter(Boolean).pop();
  return line && /^[A-Za-z0-9_-]{8,128}$/.test(line) ? line : null;
}

export function parseRunState(metadataOutput) {
  const text = String(metadataOutput ?? '').trim();
  if (!text) return 'UNKNOWN';
  try {
    const j = JSON.parse(text);
    return String(j?.state?.runState || j?.runState || j?.run_state || 'UNKNOWN');
  } catch {}
  if (/RUN_STATE_IDLE|idle/i.test(text)) return 'RUN_STATE_IDLE';
  if (/RUN_STATE_RUNNING|running/i.test(text)) return 'RUN_STATE_RUNNING';
  if (/RUN_STATE_CANCELLING|cancelling/i.test(text)) return 'RUN_STATE_CANCELLING';
  return 'UNKNOWN';
}

export class AntigravityRuntimeAdapter {
  constructor({
    config,
    memoryEngine,
    toolSchemaTokensEst = 680,
    execImpl = null,
    fetchImpl = globalThis.fetch,
    agentapiBin = process.platform === 'win32' ? 'agentapi.bat' : 'agentapi',
    lsAddress = process.env.ANTIGRAVITY_LS_ADDRESS || '',
    csrfToken = process.env.ANTIGRAVITY_CSRF_TOKEN || '',
    pollMs = 400,
    initialGraceMs = 200,
    onProfileFallback = null,
    logger = () => {},
  }) {
    this.config = config;
    this.memory = memoryEngine;
    this.toolSchemaTokensEst = toolSchemaTokensEst;
    this._hasCustomExec = Boolean(execImpl);
    this.execImpl = execImpl || ((cmd, args, opts) => execFileAsync(cmd, args, opts));
    this.fetchImpl = fetchImpl;
    this.agentapiBin = agentapiBin;
    this.lsAddress = lsAddress;
    this.csrfToken = csrfToken;
    this.pollMs = pollMs;
    this.initialGraceMs = initialGraceMs;
    this.onProfileFallback = onProfileFallback;
    this.logger = logger;
    this.profileStats = {
      lastUsedProfile: null,
      lastRequestedProfile: '',
      fallbackCount: 0,
      lastFallbackReason: '',
      lastFallbackAtMs: 0,
    };
    this._asUserSupported = null;
  }

  async _runAgentApi(args, { timeoutMs = 30_000, deadline = Infinity } = {}) {
    timeoutMs = Math.floor(Math.min(timeoutMs, deadline - Date.now()));
    if (timeoutMs <= 0) throw new Error('agentapi deadline reached');

    if (!this._hasCustomExec && process.platform === 'win32') {
      const target = resolveWindowsAgentApiTarget(this.agentapiBin);
      const winOpts = {
        timeout: timeoutMs,
        killSignal: 'SIGKILL',
        maxBuffer: 2 * 1024 * 1024,
        windowsHide: true,
        shell: target.shell,
      };
      try {
        const { stdout, stderr } = await withDeadline(
          this.execImpl(target.bin, [...target.prefixArgs, ...args], winOpts),
          timeoutMs
        );
        return { stdout: String(stdout ?? ''), stderr: String(stderr ?? '') };
      } catch (err) {
        throw agentApiFailure(args[0], err);
      }
    }

    const opts = {
      timeout: timeoutMs,
      // Only this short-lived CLI invocation is ours to terminate.
      killSignal: 'SIGKILL',
      maxBuffer: 2 * 1024 * 1024,
      windowsHide: true,
      shell: process.platform === 'win32' && /\.bat$/i.test(this.agentapiBin),
    };
    try {
      const { stdout, stderr } = await withDeadline(this.execImpl(this.agentapiBin, args, opts), timeoutMs);
      return { stdout: String(stdout ?? ''), stderr: String(stderr ?? '') };
    } catch (err) {
      throw agentApiFailure(args[0], err);
    }
  }

  async _createConversation({ prompt, model, title, profile, deadline = Date.now() + 60_000 }) {
    const buildArgs = (useProfile) => {
      const a = ['new-conversation'];
      if (model) a.push(`--model=${model}`);
      if (title) a.push(`--title=${title}`);
      if (useProfile && profile) a.push(`--profile=${profile}`);
      a.push(prompt);
      return a;
    };

    try {
      const res = await this._runAgentApi(buildArgs(Boolean(profile)), { deadline });
      const convId = parseConversationId(res.stdout) || parseConversationId(res.stderr);
      if (!convId) throw new Error('Missing conversation ID from agentapi');
      this.profileStats.lastUsedProfile = Boolean(profile);
      this.profileStats.lastRequestedProfile = String(profile || '');
      return { conversationId: convId, usedProfile: Boolean(profile) };
    } catch (err) {
      if (profile && err.profileRejected && this.config.runtime.fallbackWithoutProfile !== false) {
        const reason = String(err?.message ?? err).slice(0, 240);
        this.profileStats.fallbackCount += 1;
        this.profileStats.lastUsedProfile = false;
        this.profileStats.lastRequestedProfile = String(profile || '');
        this.profileStats.lastFallbackReason = reason;
        this.profileStats.lastFallbackAtMs = Date.now();
        this.logger(`[WARN] [PROFILE_FALLBACK] agentapi --profile=${profile} failed (${reason}); retrying without --profile (PreToolUse hook still guards tools).`);
        const res = await this._runAgentApi(buildArgs(false), { deadline });
        const convId = parseConversationId(res.stdout) || parseConversationId(res.stderr);
        if (!convId) throw new Error('Missing conversation ID on profile fallback');
        try {
          this.onProfileFallback?.({ profile, error: this.profileStats.lastFallbackReason, conversationId: convId });
        } catch {}
        return { conversationId: convId, usedProfile: false };
      }
      throw err;
    }
  }

  async _sendMessage({ conversationId, prompt, model, title, deadline }) {
    if (this._asUserSupported !== false) {
      const args = ['send-message', '--as-user'];
      if (model) args.push(`--model=${model}`);
      if (title) args.push(`--title=${title}`);
      args.push(String(conversationId), prompt);
      try {
        await this._runAgentApi(args, { deadline });
        this._asUserSupported = true;
        return { asUser: true };
      } catch (err) {
        if (!err.asUserUnsupported) {
          throw err;
        }
        this._asUserSupported = false;
      }
    }

    const fallbackArgs = ['send-message'];
    if (title) fallbackArgs.push(`--title=${title}`);
    fallbackArgs.push(String(conversationId), prompt);
    await this._runAgentApi(fallbackArgs, { deadline });
    return { asUser: false };
  }

  async _queryRunState(targetConvId, deadline = Date.now() + 13_000) {
    let state = 'UNKNOWN';
    if (this.lsAddress && this.csrfToken) {
      try {
        const res = await this.fetchImpl(
          `http://${this.lsAddress}/product.v1.ConversationService/GetConversation`,
          {
            method: 'POST',
            headers: {
              'content-type': 'application/json',
              'connect-protocol-version': '1',
              'x-antigravity-csrf-token': this.csrfToken,
            },
            body: JSON.stringify({ conversationId: String(targetConvId) }),
            signal: AbortSignal.timeout(Math.min(5000, Math.max(1, deadline - Date.now()))),
          }
        );
        if (res.ok) {
          const j = await res.json();
          state = String(j?.state?.runState || j?.conversation?.state?.runState || 'UNKNOWN');
        }
      } catch {}
    }
    if (state === 'UNKNOWN') {
      try {
        const remaining = deadline - Date.now();
        if (remaining <= 0) return 'POLL_ERROR';
        const { stdout } = await this._runAgentApi(['get-conversation-metadata', String(targetConvId)], { timeoutMs: Math.min(8000, remaining) });
        state = parseRunState(stdout);
      } catch {
        return 'POLL_ERROR';
      }
    }
    return state;
  }

  async probeReadiness() {
    const row = this.memory.db.prepare(
      "SELECT conversation_id FROM episodes WHERE status = 'active' AND chat_key NOT LIKE 'consolidate:%' ORDER BY last_active_ms DESC LIMIT 1"
    ).get();
    if (!row) return { state: 'NO_EPISODE', ok: null };
    const state = await withDeadline(this._queryRunState(row.conversation_id, Date.now() + 2500), 2500)
      .catch(() => 'POLL_ERROR');
    return { state, ok: state.startsWith('RUN_STATE_') };
  }

  async waitForIdle(
    conversationId,
    {
      timeoutMs = 90_000,
      pollMs = this.pollMs,
      turnIndex = null,
      appDataDir = undefined,
      onSubagentWait = null,
      subagentCheckEveryPolls = 3,
      deadSubagentMaxStrikes = 4,
    } = {}
  ) {
    const start = Date.now();
    const deadline = start + timeoutMs;
    const elapsed = () => Date.now() - start;
    const pause = (ms) => new Promise((resolve) => setTimeout(resolve, Math.max(0, Math.min(ms, deadline - Date.now()))));
    const query = async (id) => {
      if (Date.now() >= deadline) return 'POLL_ERROR';
      let timer;
      try {
        return await Promise.race([
          this._queryRunState(id, deadline),
          new Promise((resolve) => { timer = setTimeout(() => resolve('POLL_ERROR'), deadline - Date.now()); }),
        ]);
      } catch {
        return 'POLL_ERROR';
      } finally {
        clearTimeout(timer);
      }
    };
    // Brief grace delay so the language server transitions from IDLE -> RUNNING
    if (this.initialGraceMs > 0) {
      await pause(Math.min(this.initialGraceMs, pollMs));
    }
    const inspectOpts = appDataDir ? { appDataDir } : {};
    const idleSubagentStrikes = new Map();
    let subagentWaitPolls = 0;
    let pollErrors = 0;
    let idleSince = null;
    let lastTranscriptStepIdx = -1;
    let transcriptSettledStrikes = 0;

    while (Date.now() < deadline) {
      const state = await query(conversationId);
      if (Date.now() >= deadline) break;

      if (state === 'POLL_ERROR') {
        idleSince = null;
        if (++pollErrors >= 3) return { completed: false, state: 'POLL_ERROR', elapsedMs: elapsed() };
        await pause(pollMs * pollErrors);
        continue;
      }

      if (state === 'UNKNOWN') {
        idleSince = null;
        const txDone = inspectTurnCompletionFromTranscript(conversationId, turnIndex, inspectOpts);
        if (txDone.reason === 'no_transcript') {
          if (++pollErrors >= 3) return { completed: false, state: 'POLL_ERROR', elapsedMs: elapsed() };
          await pause(pollMs * pollErrors);
          continue;
        }
        pollErrors = 0;
        if (txDone.settled) {
          if (txDone.lastStepIndex === lastTranscriptStepIdx) {
            transcriptSettledStrikes += 1;
          } else {
            lastTranscriptStepIdx = txDone.lastStepIndex;
            transcriptSettledStrikes = 1;
          }
          if (transcriptSettledStrikes >= 2) {
            return {
              completed: true,
              state: 'RUN_STATE_IDLE_TRANSCRIPT',
              elapsedMs: elapsed(),
              subagentIds: txDone.spawnedIds || [],
            };
          }
        } else {
          transcriptSettledStrikes = 0;
          lastTranscriptStepIdx = -1;
          if (txDone.subagentState && !txDone.subagentState.allSettled) {
            try {
              onSubagentWait?.({
                pendingSubagentIds: txDone.subagentState.pendingSubagentIds,
                spawnedIds: txDone.subagentState.spawnedIds,
                elapsedMs: elapsed(),
              });
            } catch {}
          }
        }
        await pause(pollMs);
        continue;
      }

      pollErrors = 0;
      if (state !== 'RUN_STATE_IDLE') idleSince = null;
      if (state === 'RUN_STATE_IDLE') {
        idleSince ??= Date.now();
        const sub = inspectTurnSubagentState(conversationId, turnIndex, inspectOpts);
        const stale = sub.transcriptPresent
          ? (!sub.turnStarted || !sub.hasPlanner || sub.terminalError)
          : !this._hasCustomExec;
        if (stale || (!sub.transcriptPresent && this.initialGraceMs > 0 && Date.now() - idleSince < Math.min(1000, 5 * this.initialGraceMs))) {
          if (Date.now() - idleSince >= 2500) {
            return { completed: false, state: sub.terminalError ? 'MODEL_ERROR' : 'NO_TURN_PROGRESS', elapsedMs: elapsed() };
          }
          await pause(pollMs);
          continue;
        }
        if (sub.allSettled) {
          return { completed: true, state, elapsedMs: elapsed(), subagentIds: sub.spawnedIds };
        }

        try {
          onSubagentWait?.({
            pendingSubagentIds: sub.pendingSubagentIds,
            spawnedIds: sub.spawnedIds,
            elapsedMs: elapsed(),
          });
        } catch {}

        subagentWaitPolls += 1;
        if (sub.pendingSubagentIds.length > 0 && subagentWaitPolls % Math.max(1, subagentCheckEveryPolls) === 0) {
          const states = await Promise.all(sub.pendingSubagentIds.map(query));
          if (Date.now() >= deadline) break;
          for (const [idx, subId] of sub.pendingSubagentIds.entries()) {
            const subState = states[idx];
            if (subState === 'RUN_STATE_IDLE' || subState === 'RUN_STATE_CANCELLING') {
              idleSubagentStrikes.set(subId, (idleSubagentStrikes.get(subId) || 0) + 1);
            } else {
              idleSubagentStrikes.set(subId, 0);
            }
          }
          const allDead = sub.pendingSubagentIds.every(
            (id) => (idleSubagentStrikes.get(id) || 0) >= deadSubagentMaxStrikes
          );
          if (allDead) {
            const recheck = inspectTurnSubagentState(conversationId, turnIndex, inspectOpts);
            if (recheck.allSettled) {
              return { completed: true, state, elapsedMs: elapsed(), subagentIds: recheck.spawnedIds };
            }
            this.logger(
              `[WARN] [SUBAGENT_IDLE_NO_WAKE] Subagent(s) ${sub.pendingSubagentIds.join(',')} stuck IDLE without waking parent ${conversationId}; releasing chat lock.`
            );
            return {
              completed: true,
              state: 'SUBAGENT_IDLE_NO_WAKE',
              elapsedMs: elapsed(),
              subagentIds: sub.spawnedIds,
              deadSubagentIds: sub.pendingSubagentIds,
            };
          }
        }
      }
      await pause(pollMs);
    }
    return { completed: false, state: 'TIMEOUT', elapsedMs: elapsed() };
  }

  async archiveConversation(conversationId, { force = false } = {}) {
    if (!conversationId || (!force && !this.config.runtime.archiveRetiredEpisodes)) return { archived: false, skipped: true };
    if (this.lsAddress && this.csrfToken) {
      try {
        const res = await this.fetchImpl(
          `http://${this.lsAddress}/product.v1.ConversationService/UpdateConversation`,
          {
            method: 'POST',
            headers: {
              'content-type': 'application/json',
              'connect-protocol-version': '1',
              'x-antigravity-csrf-token': this.csrfToken,
            },
            body: JSON.stringify({
              conversationId: String(conversationId),
              annotations: { archived: true },
            }),
            signal: AbortSignal.timeout(5000),
          }
        );
        if (res.ok || res.status === 404) return { archived: true, status: res.status };
        return { archived: false, status: res.status };
      } catch {}
    }
    return { archived: false };
  }

  async sweepStaleBotConversations({ keepIds = new Set(), force = false } = {}) {
    if ((!force && !this.config.runtime.archiveRetiredEpisodes) || !this.lsAddress || !this.csrfToken) {
      return { archivedCount: 0 };
    }
    const BOT_TITLE_RE = /^QQ (?:group:|private:|Memory Consolidate\b|Sticker Audit\b)/;
    const staleIds = [];
    let pageToken = '';
    for (let page = 0; page < 5; page += 1) {
      let data = null;
      try {
        const res = await this.fetchImpl(
          `http://${this.lsAddress}/product.v1.ConversationService/ListConversations`,
          {
            method: 'POST',
            headers: {
              'content-type': 'application/json',
              'connect-protocol-version': '1',
              'x-antigravity-csrf-token': this.csrfToken,
            },
            body: JSON.stringify({
              pageSize: 100,
              includeArchived: false,
              ...(pageToken ? { pageToken } : {}),
            }),
            signal: AbortSignal.timeout(5000),
          }
        );
        if (!res.ok) break;
        data = await res.json();
      } catch {
        break;
      }
      const convs = Array.isArray(data?.conversations) ? data.conversations : [];
      for (const c of convs) {
        const cid = String(c?.id || '').trim();
        if (!cid || keepIds.has(cid)) continue;
        const title = String(c?.annotations?.title || '').trim();
        const runState = String(c?.state?.runState || '');
        if (BOT_TITLE_RE.test(title) && (!runState || runState === 'RUN_STATE_IDLE')) {
          staleIds.push(cid);
        }
      }
      pageToken = String(data?.nextPageToken || '').trim();
      if (!pageToken || convs.length === 0) break;
    }
    let archivedCount = 0;
    for (let i = 0; i < staleIds.length; i += 8) {
      const batch = staleIds.slice(i, i + 8);
      const results = await Promise.all(batch.map((id) => this.archiveConversation(id, { force }).catch(() => ({ archived: false }))));
      archivedCount += results.filter((r) => r?.archived).length;
    }
    return { archivedCount };
  }

  _retire(episode) {
    this.memory.retireEpisode(episode.id, { status: 'archived' });
    // Archival is bookkeeping. A slow language server should not hold up
    // the next user message or the release of a desktop grant.
    return this.archiveConversation(episode.conversationId).catch(() => {});
  }

  async runChatTurn({
    chatKey, botSelfId = '', personaText = '', recentMessages = [], triggerSummary = '',
    onSubagentWait = null, appDataDir, nowMs = Date.now(), prioritySeqs = [], incomingSeqs = null,
  }) {
    const startMs = Date.now();
    const model = this.config.runtime.model || 'gemini-helium-high';
    const deadline = startMs + (Number(this.config.runtime.turnTimeoutMs) || 180_000);
    const frame = resolveChatFrame(this.memory, this.config, { chatKey, personaText, botSelfId });
    const context = { recentMessages, triggerSummary, nowMs, prioritySeqs, incomingSeqs };
    let ep = this.memory.getActiveEpisode(chatKey);
    let cursor = ep && this.memory.getEpisodeCursor(ep);
    if (ep && (!cursor || ep.frozenCoreHash !== frame.coreHash ||
        ep.turnCount >= (Number(this.config.runtime.maxEpisodeTurns) || 6) ||
        nowMs - ep.lastActiveMs > (Number(this.config.runtime.episodeIdleMs) || 270_000))) {
      this._retire(ep);
      ep = null;
      cursor = null;
    }

    let prompt;
    let usedProfile;
    if (ep) {
      prompt = packChatTurn(this.memory, this.config, frame, { ...context, cursor });
      // Crash during delivery? On restart rotate instead of guessing what
      // reached the remote model or silently skipping back-to-back messages.
      this.memory.clearEpisodeCursor(chatKey);
      try {
        await this._sendMessage({ conversationId: ep.conversationId, prompt: prompt.text, model, deadline });
      } catch (error) {
        const retired = this._retire(ep);
        // A timeout is ambiguous. A second conversation could double-send.
        if (!error.conversationGone) throw error;
        await withDeadline(retired, Math.min(300, Math.max(1, deadline - Date.now()))).catch(() => {});
        this.logger('[WARN] Episode unavailable, rotating to a new conversation.');
        ep = null;
        cursor = null;
      }
    }
    if (!ep) {
      prompt = packChatTurn(this.memory, this.config, frame, context);
      const created = await this._createConversation({
        prompt: prompt.text, model, title: 'QQ ' + chatKey, deadline,
        profile: this.config.runtime.responderProfile || 'qq-responder',
      });
      usedProfile = created.usedProfile;
      ep = this.memory.createEpisode({
        chatKey, conversationId: created.conversationId, frozenCoreHash: frame.coreHash,
        promptTokensEst: prompt.tokensEst, nowMs,
      });
    }

    const reusedEpisode = Boolean(cursor);
    const turnIndex = reusedEpisode ? ep.turnCount + 1 : 1;
    const conversationId = ep.conversationId;
    let waitRes;
    let transcript;
    try {
      waitRes = await this.waitForIdle(conversationId, {
        timeoutMs: Math.max(0, deadline - Date.now()), turnIndex, onSubagentWait, appDataDir,
      });
      transcript = extractTurnTranscript(conversationId, turnIndex, { appDataDir });
    } catch (err) {
      this._retire(ep);
      throw err;
    }

    let failure = '';
    if (!waitRes.completed || waitRes.state === 'SUBAGENT_IDLE_NO_WAKE') failure = waitRes.state;
    else if (transcript.terminalError) failure = 'MODEL_ERROR';
    else if (transcript.partialSends) failure = 'SEND_PARTIAL';
    else if (transcript.pendingSends) failure = 'SEND_UNCONFIRMED';
    else if (transcript.failedSends && !transcript.confirmedSends) failure = 'SEND_FAILED';
    if (failure) {
      this._retire(ep);
    } else {
      if (reusedEpisode) this.memory.bumpEpisodeTurn(ep.id, { deltaTokensEst: prompt.tokensEst });
      this.memory.saveEpisodeCursor(ep, { seq: prompt.seq, turn: turnIndex, snapshot: prompt.snapshot });
    }

    const latencyMs = Date.now() - startMs;
    const estPromptTokens = prompt.tokensEst + (reusedEpisode ? 0 : this.toolSchemaTokensEst);
    const estCachedTokens = reusedEpisode ? ep.promptTokensEst + this.toolSchemaTokensEst : 0;
    const cachedPrefixTokensEst = transcript.totals?.cacheReadTokens ?? estCachedTokens;
    const record = {
      chatKey, kind: 'reply', episodeId: ep.id, turnIndex, model: transcript.model || model,
      latencyMs, tsMs: Date.now(),
    };
    const traceId = this.memory.saveTurnTrace({
      ...record, conversationId, reusedEpisode,
      triggerSummary: failure ? triggerSummary + ' [FAILED ' + failure + ']' : triggerSummary,
      promptSent: prompt.text, promptSections: parsePromptSections(prompt.text),
      thinking: transcript.thinkingSteps, toolCalls: transcript.toolCalls,
      sentMessages: transcript.confirmedMessages || [],
      actualInputTokens: transcript.totals?.inputTokens ?? null,
      actualCacheReadTokens: transcript.totals?.cacheReadTokens ?? null,
      actualOutputTokens: transcript.totals?.outputTokens ?? null,
      estPromptTokens, estCachedTokens,
    });
    this.memory.recordTelemetry({
      ...record, promptTokensEst: transcript.totals?.inputTokens ?? estPromptTokens,
      deltaTokensEst: prompt.tokensEst, cachedPrefixTokensEst, toolSchemaTokensEst: this.toolSchemaTokensEst,
    });
    return {
      ok: !failure, ...(failure ? { error: failure } : {}), traceId, reusedEpisode, episodeId: ep.id,
      conversationId, turnIndex, cachedPrefixTokensEst, waitRes,
      ...(reusedEpisode ? { deltaTokensEst: prompt.tokensEst } : { frameTokensEst: prompt.tokensEst, usedProfile }),
      sentCount: transcript.confirmedSends || 0, toolCallCount: transcript.toolCalls.length,
      transcriptFound: transcript.found,
    };
  }

  async runConsolidationTurn({ chatKey, prompt, tokensEst, appDataDir }) {
    const startMs = Date.now();
    const deadline = startMs + 90_000;
    const model = this.config.runtime.consolidatorModel || 'gemini-helium-medium';
    const created = await this._createConversation({
      prompt,
      model,
      title: `QQ Memory Consolidate (${chatKey})`,
      deadline,
      profile: this.config.runtime.consolidatorProfile || 'qq-consolidator',
    });
    const ep = this.memory.createEpisode({
      chatKey: `consolidate:${chatKey}`,
      conversationId: created.conversationId,
      frozenCoreHash: 'consolidate',
      promptTokensEst: tokensEst,
    });
    let waitRes;
    let transcript;
    try {
      waitRes = await this.waitForIdle(created.conversationId, {
        timeoutMs: Math.max(0, deadline - Date.now()), turnIndex: 1, appDataDir,
      });
      transcript = extractTurnTranscript(created.conversationId, 1, { appDataDir });
    } finally {
      const archive = this._retire(ep);
      // Successful background runs normally finish bookkeeping before
      // returning. Never block an already overdue run or the chat path.
      const remaining = Math.min(1500, deadline - Date.now());
      if (waitRes?.completed && remaining > 0) await withDeadline(archive, remaining).catch(() => {});
    }
    const latencyMs = Date.now() - startMs;
    const idleOk = waitRes.state === 'RUN_STATE_IDLE' || waitRes.state === 'RUN_STATE_IDLE_TRANSCRIPT';
    const ok = waitRes.completed && idleOk && !transcript.terminalError &&
      !transcript.pendingMutations && !transcript.failedMutations &&
      ((!transcript.found && this._hasCustomExec) || transcript.confirmedMutations > 0 ||
        /^SKIP$/i.test(transcript.assistantText?.trim() || ''));

    this.memory.saveTurnTrace({
      chatKey,
      episodeId: ep.id,
      conversationId: created.conversationId,
      kind: 'consolidate',
      turnIndex: 1,
      reusedEpisode: false,
      model: transcript.model || model,
      triggerSummary: ok ? 'Sleep-Time Memory Consolidation' : 'Consolidation incomplete (' + waitRes.state + ')',
      promptSent: prompt,
      promptSections: parsePromptSections(prompt),
      thinking: transcript.thinkingSteps,
      toolCalls: transcript.toolCalls,
      sentMessages: [],
      actualInputTokens: transcript.found ? transcript.totals?.inputTokens : null,
      actualCacheReadTokens: transcript.found ? transcript.totals?.cacheReadTokens : null,
      actualOutputTokens: transcript.found ? transcript.totals?.outputTokens : null,
      estPromptTokens: tokensEst + this.toolSchemaTokensEst,
      estCachedTokens: 0,
      latencyMs,
      tsMs: Date.now(),
    });

    this.memory.recordTelemetry({
      chatKey,
      kind: 'consolidate',
      episodeId: ep.id,
      turnIndex: 1,
      model: transcript.model || model,
      promptTokensEst: transcript.found && transcript.totals?.inputTokens
        ? transcript.totals.inputTokens
        : tokensEst + this.toolSchemaTokensEst,
      deltaTokensEst: tokensEst,
      cachedPrefixTokensEst: transcript.found ? (transcript.totals?.cacheReadTokens || 0) : 0,
      toolSchemaTokensEst: this.toolSchemaTokensEst,
      latencyMs,
      tsMs: Date.now(),
    });

    return {
      ok, confirmedMutations: transcript.confirmedMutations || 0, pendingMutations: transcript.pendingMutations || 0,
      conversationId: created.conversationId, usedProfile: created.usedProfile, waitRes,
    };
  }

  async runStickerAuditTurn({ prompt, tokensEst = 420, appDataDir }) {
    const startMs = Date.now();
    const deadline = startMs + 75_000;
    const model = this.config.runtime.model || 'gemini-helium-low';
    const created = await this._createConversation({
      prompt,
      model,
      title: 'QQ Sticker Audit',
      deadline,
      profile: this.config.runtime.responderProfile || 'qq-responder',
    });
    const ep = this.memory.createEpisode({
      chatKey: 'consolidate:sticker_audit',
      conversationId: created.conversationId,
      frozenCoreHash: 'sticker_audit',
      promptTokensEst: tokensEst,
    });
    let waitRes;
    let transcript;
    try {
      waitRes = await this.waitForIdle(created.conversationId, {
        timeoutMs: Math.max(0, deadline - Date.now()),
        turnIndex: 1,
        appDataDir,
      });
      transcript = extractTurnTranscript(created.conversationId, 1, { appDataDir });
    } finally {
      const archive = this._retire(ep);
      const remaining = Math.min(1800, deadline - Date.now());
      if (remaining > 0) await withDeadline(archive, remaining).catch(() => {});
    }
    const idleOk = waitRes?.state === 'RUN_STATE_IDLE' || waitRes?.state === 'RUN_STATE_IDLE_TRANSCRIPT';
    const ok = Boolean(waitRes?.completed && idleOk && !transcript?.terminalError);
    return {
      ok,
      assistantText: String(transcript?.assistantText || '').trim(),
      conversationId: created.conversationId,
      latencyMs: Date.now() - startMs,
    };
  }
}
