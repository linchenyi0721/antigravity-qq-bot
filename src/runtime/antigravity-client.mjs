// Antigravity's public agentapi commands, bounded waits and archival.
// No QQ memory or delivery state belongs to the conversation client.
import { execFile } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { promisify } from 'node:util';
import {
  inspectTurnCompletionFromTranscript,
  inspectTurnSubagentState,
} from './transcript-reader.mjs';

const execFileAsync = promisify(execFile);

export async function withDeadline(operation, timeoutMs) {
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

export class AntigravityClient {
  constructor({
    config,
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
      if (profile) {
        this.profileStats.lastUsedProfile = true;
        this.profileStats.lastRequestedProfile = String(profile);
      }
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
            if (recheck.pendingSubagentIds.length > 0) {
              this.logger(
                `[WARN] [SUBAGENT_IDLE_NO_WAKE] Subagents [${recheck.pendingSubagentIds.join(', ')}] remained IDLE without waking ${conversationId}; ending wait.`
              );
              return {
                completed: true,
                state: 'SUBAGENT_IDLE_NO_WAKE',
                elapsedMs: elapsed(),
                subagentIds: recheck.spawnedIds,
                deadSubagentIds: recheck.pendingSubagentIds,
              };
            }
          }
        }
      }
      await pause(pollMs);
    }
    return { completed: false, state: 'TIMEOUT', elapsedMs: elapsed() };
  }

  async archiveConversation(conversationId, { force = false } = {}) {
    if (!conversationId || (!force && !this.config.runtime.archiveRetiredEpisodes)) {
      return { archived: false, skipped: true };
    }
    if (!this.lsAddress || !this.csrfToken) return { archived: false, reason: 'no_ls_address' };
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
      return { archived: res.ok || res.status === 404, status: res.status };
    } catch (err) {
      return { archived: false, error: err?.message ?? String(err) };
    }
  }

  async sweepStaleBotConversations({ keepIds = new Set(), force = false } = {}) {
    if ((!force && !this.config.runtime.archiveRetiredEpisodes) || !this.lsAddress || !this.csrfToken) {
      return { archivedCount: 0 };
    }
    const BOT_TITLE_RE = /^QQ (?:group:|private:|Memory Consolidate\b|Sticker Audit\b|· |model check\b)/;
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
}
