// BanG Dream! "Kira Kira Doki Doki" Live Studio — Antigravity QQ-Agent Management WebUI.
// Zero build step, zero npm deps, zero CDN: server-side ESM assembles one self-contained
// HTML page from src/gateway/webui/{theme,markup,client}.mjs.

import { BAND_COLORS, renderStyles } from './webui/theme.mjs';
import { renderBody } from './webui/markup.mjs';
import { renderClientScript } from './webui/client.mjs';

function resolveDefaultChatKey(input) {
  if (input && typeof input === 'object') return String(input.defaultChatKey || 'group:123456789');
  return String(input || 'group:123456789');
}

export function renderManagementWebUi(defaultChatKey = 'group:123456789') {
  const safeDefault = resolveDefaultChatKey(defaultChatKey).replace(/[<>"'&]/g, '');
  return `<!doctype html>
<html lang="zh-CN" data-theme="dark" data-ui-mode="simple">
<head>
<meta charset="utf-8" />
<meta name="viewport" content="width=device-width, initial-scale=1" />
<meta name="color-scheme" content="light dark" />
<title>Antigravity QQ Agent · Live Studio</title>
<style>${renderStyles()}</style>
</head>
<body>
${renderBody(safeDefault)}
<script>
${renderClientScript(BAND_COLORS)}
</script>
</body>
</html>`;
}
