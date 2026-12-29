import { isChatAllowed, isChatSpeakAllowed, parseChatKey } from './onebot-http.mjs';

const reads = new Set(['memory_recall', 'qq_context']);
const sameChatTools = new Set([...reads, 'memory_mutate', 'qq_sleep_hint', 'qq_send']);

// Outbound DM permission does not grant the right to read that DM.
// Unselected whitelisted groups (allow.speakGroups) remain readable from
// authorized shared-group DMs, while outbound qq_send to them is blocked.
export function allowsChatTool({
  source, target, tool, config, sharedGroups, consolidating = false,
}) {
  if (!sameChatTools.has(tool) || !parseChatKey(source) || !parseChatKey(target)) return false;
  if (config && (!isChatAllowed(config, source) || !isChatAllowed(config, target))) return false;
  if (tool === 'qq_send' && config && !isChatSpeakAllowed(config, target)) return false;
  if (consolidating) return source === target && (reads.has(tool) || tool === 'memory_mutate');
  if (source === target) return true;

  const toDm = target.startsWith('private:');
  const ownerDm = Boolean(config?.ownerQQ) && source === 'private:' + config.ownerQQ;
  if (tool === 'qq_send' && toDm) {
    return Boolean(config && (target === 'private:' + config.ownerQQ || config.allow?.private?.includes(target.slice(8))));
  }
  if (!source.startsWith('private:')) return false;
  if (toDm) {
    return ownerDm && config.runtime?.ownerReadOtherDms === true &&
      config.allow?.private?.includes(target.slice(8)) === true && reads.has(tool);
  }
  if (!Array.isArray(sharedGroups) || !sharedGroups.includes(target)) return false;
  // Owner-initiated group actions retain the existing whitelist boundary.
  return reads.has(tool) || ownerDm;
}
