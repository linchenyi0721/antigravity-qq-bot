// Inline browser client for the BanG Dream! Live Studio WebUI.
// Written as a real function so Node parses it (syntax-checked at import time) and then
// serialised into a single classic <script> block (no ES-module `import`, so the test
// harness `new Function(script)` keeps working). Browser-only globals are fine here
// because this function is never executed on the server.

/* eslint-disable no-undef */
function clientMain() {
  const token = new URLSearchParams(location.search).get('token') || '';
  const NTQQ_DIRECT = 'http://127.0.0.1:3191';
  const TAB_IDS = ['overview', 'qqlogin', 'traces', 'memory', 'collections', 'persona', 'settings', 'simulator'];
  const PALETTE = [BAND.popipa, BAND.roselia, BAND.pasupare, BAND.hhw, BAND.morfonica, BAND.afterglow, BAND.ras, BAND.mujica];
  let activeTraceId = null;
  let ntqqAllowGroups = [];
  let ntqqSpeakGroups = [];
  let ntqqSpeakConfigured = false;
  let draftSpeakGroups = [];
  const knownGroupNames = {};
  let isGlobalMuted = false;
  let autoLoginSwitchDone = false;

  // ---------------- helpers ----------------
  function esc(s) {
    return String(s ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
  }
  function $(id) { return document.getElementById(id); }
  function toast(msg) {
    const el = $('toast');
    el.textContent = msg;
    el.classList.add('show');
    clearTimeout(toast._t);
    toast._t = setTimeout(() => el.classList.remove('show'), 2800);
  }
  async function api(path, opts = {}) {
    try {
      const res = await fetch(path, {
        ...opts,
        headers: { 'content-type': 'application/json', 'x-qq-control-token': token, ...(opts.headers || {}) },
      });
      return await res.json();
    } catch (e) {
      return { ok: false, error: String((e && e.message) || e) };
    }
  }
  async function ntqqApi(path, opts = {}) {
    const init = { ...opts, headers: { 'content-type': 'application/json', 'x-qq-control-token': token, ...(opts.headers || {}) } };
    try {
      const res = await fetch(path, init);
      if (res.status !== 404) return await res.json();
    } catch {}
    try {
      const res2 = await fetch(NTQQ_DIRECT + path, init);
      return await res2.json();
    } catch (e) {
      return { ok: false, error: String((e && e.message) || e) };
    }
  }
  function getChatKey() { return $('chatKey').value.trim(); }
  function fmtTime(ms) { return ms ? new Date(ms).toLocaleString('zh-CN', { hour12: false }) : '-'; }
  function fmtClock(ms) { return new Date(ms || Date.now()).toLocaleTimeString('zh-CN', { hour12: false }); }
  function colorFor(key) {
    const s = String(key || '');
    let h = 0;
    for (let i = 0; i < s.length; i++) h = (h * 31 + s.charCodeAt(i)) >>> 0;
    return PALETTE[h % PALETTE.length];
  }
  function starsHtml(score) {
    const n = Math.max(0, Math.min(5, Math.round(Number(score || 0) / 20)));
    return '<span class="stars">' + '★'.repeat(n) + '<span class="off">' + '★'.repeat(5 - n) + '</span></span>';
  }
  function pct(a, b) { return b > 0 ? Math.min(100, Math.max(0, Math.round((a / b) * 100))) : 0; }

  // ---------------- Multi-Architecture Skin Engine & Simple/Detailed (简洁/详细) UI mode ----------------
  const SKINS = {
    'modern-glass': { label: '✦ 现代极简毛玻璃 (深色纯净)', mode: 'dark', title: 'Antigravity QQ Agent · Modern Studio' },
    'anime-diary': { label: '🌸 软萌猫咪手账 (粉白贴纸)', mode: 'light', title: 'Antigravity QQ Agent · 软萌猫咪手账屋' },
    'cyber-terminal': { label: '⚡ 赛博机甲终端 (战术雷达)', mode: 'dark', title: 'AGY // QQ-NODE :: TACTICAL TERMINAL' },
    'pixel-stage': { label: '🎸 千早爱音 · 像素星港舞台 (MyGO专属)', mode: 'dark', title: 'Antigravity QQ Agent · 千早爱音 Starport Studio' },
    'modern-light': { label: '☀ 现代极简云白 (护眼纯净)', mode: 'light', title: 'Antigravity QQ Agent · Modern Studio' },
  };
  const SKIN_ORDER = Object.keys(SKINS);
  function normalizeSkin(raw) {
    const s = String(raw || '').trim().toLowerCase();
    if (!s || s === 'dark' || s === 'modern') return 'modern-glass';
    if (s === 'anon-starport' || s === 'pixel' || s === 'mygo-rain' || s === 'roselia-abyss') return 'pixel-stage';
    if (s === 'sakura-milk' || s === 'anime') return 'anime-diary';
    if (s === 'ave-mujica' || s === 'cyber') return 'cyber-terminal';
    if (s === 'light' || s === 'haneoka-day' || s === 'auto') return 'modern-light';
    return SKINS[s] ? s : 'modern-glass';
  }
  function applySkin(rawId, silent) {
    const id = normalizeSkin(rawId);
    const meta = SKINS[id];
    document.documentElement.setAttribute('data-skin', id);
    document.documentElement.setAttribute('data-theme', meta.mode);
    document.title = meta.title;
    const modSub = $('brandModernSub');
    if (modSub) modSub.textContent = id === 'modern-light' ? 'Cloud Workspace' : 'Modern Agent Studio';
    const ttsSample = $('ttsPreviewText');
    if (ttsSample) {
      const genericSample = '你好呀！今天也要一起开心聊天哦！';
      const anonSample = '你好呀！我是千早爱音，今天也要一起开心聊天哦！';
      if (id === 'pixel-stage' && ttsSample.value === genericSample) ttsSample.value = anonSample;
      else if (id !== 'pixel-stage' && ttsSample.value === anonSample) ttsSample.value = genericSample;
    }
    const sel = $('skinSelect');
    if (sel) sel.value = id;
    document.querySelectorAll('[data-skin-id]').forEach((el) => el.classList.toggle('active', el.dataset.skinId === id));
    try {
      localStorage.setItem('bdSkin', id);
      localStorage.setItem('bdTheme', meta.mode);
    } catch {}
    if (!silent) toast('🎨 主题已切换为：' + meta.label);
    return id;
  }
  function cycleTheme() {
    const cur = normalizeSkin(document.documentElement.getAttribute('data-skin'));
    const next = SKIN_ORDER[(SKIN_ORDER.indexOf(cur) + 1) % SKIN_ORDER.length];
    applySkin(next, false);
  }
  function initTheme() {
    const qs = new URLSearchParams(location.search);
    const fromUrl = qs.get('skin') || qs.get('theme');
    let saved = 'modern-glass';
    try { saved = localStorage.getItem('bdSkin') || localStorage.getItem('bdTheme') || 'modern-glass'; } catch {}
    applySkin(fromUrl || saved, true);
  }

  function applyUiMode(mode) {
    const m = mode === 'pro' ? 'pro' : 'simple';
    document.documentElement.setAttribute('data-ui-mode', m);
    const lbl = $('lblUiMode');
    const ico = $('icoUiMode');
    const gl = $('icoUiModeGlyph');
    if (lbl) lbl.textContent = m === 'simple' ? '简洁模式' : '详细模式';
    if (ico && typeof PX_MODE_ICONS === 'object') ico.src = m === 'simple' ? PX_MODE_ICONS.simple : PX_MODE_ICONS.pro;
    if (gl) gl.textContent = m === 'simple' ? '✦' : '⚙';
    const btn = $('btnUiMode');
    if (btn) btn.title = m === 'simple'
      ? '当前：简洁模式（仅展示日常核心功能，点击一键切换到详细开发者模式）'
      : '当前：详细模式（已展开全部高级调试与底层参数，点击切回简洁模式）';
    if (m === 'simple') {
      if (isTabActive('traces') || isTabActive('simulator')) switchTab('overview');
      const recallPane = $('mem-recall');
      if (recallPane && recallPane.classList.contains('active')) memSubTab('core');
    }
    try { localStorage.setItem('bdUiMode', m); } catch {}
    return m;
  }
  function toggleUiMode() {
    const cur = document.documentElement.getAttribute('data-ui-mode') || 'simple';
    const next = applyUiMode(cur === 'simple' ? 'pro' : 'simple');
    toast(next === 'simple'
      ? '✦ 已切换为「简洁模式」：隐藏复杂底层参数，日常操作更清爽'
      : '⚙ 已切换为「详细模式」：已展开思考轨迹、沙盒调试与全部高级参数');
  }
  function initUiMode() {
    const fromUrl = new URLSearchParams(location.search).get('uimode');
    let saved = 'simple';
    try { saved = localStorage.getItem('bdUiMode') || 'simple'; } catch {}
    applyUiMode(fromUrl || saved);
  }

  // ---------------- Theme-linked interactive companions ----------------
  const ANON_LINES = [
    '★ ANON TOKYO 运营中！今天也是 MyGO!!!!! 的 C 位吉他手千早爱音 ♪',
    '正在演奏《迷星叫》♪ 我的浅薄荷绿 ESP ULTRATONE Anon 超帅吧 ☆',
    '觉得参数太多看不懂的话，点右上角「简洁模式 / 详细模式」就能一键切换哦 ☆',
    '扫码登录再把群加进白名单，在群里 @我 就能随时聊天、看图、听语音啦 ♪',
    '有什么问题尽管交给爱音酱吧 ♪'
  ];
  const DIARY_LINES = [
    '喵呜～今天的手账页也贴好可爱贴纸啦 ✿',
    '咕噜咕噜…摸摸头好舒服喵 ♡',
    '右上角可以一键切换「简洁模式 / 详细模式」哦 ✿',
    '群里有新消息的时候，团子喵会乖乖帮你盯着哒 ♡'
  ];
  const CYBER_LINES = [
    '[SYS.PING] 本地神经链路延迟 < 1ms · 战术矩阵全绿',
    '[RADAR] 正在监听 OneBot 逆向信道与四层认知记忆库...',
    '[HUD] 右上角可一键切换 SIMPLE / PRO 战术遥测视图',
    '[CORE] 零云端签名依赖 · 本地 NTQQ 内核直连稳定运行中'
  ];
  let anonIdx = 0;
  function pokeCompanion() {
    const skin = normalizeSkin(document.documentElement.getAttribute('data-skin'));
    const pool = skin === 'anime-diary' ? DIARY_LINES : (skin === 'cyber-terminal' ? CYBER_LINES : ANON_LINES);
    toast(pool[anonIdx % pool.length]);
    anonIdx++;
  }
  const pokeAnon = pokeCompanion;

  // ---------------- custom confirm modal ----------------
  function bdConfirm(message, title = '确认操作', okText = '确定') {
    return new Promise((resolve) => {
      const back = $('bdModal');
      $('bdModalTitle').textContent = title;
      $('bdModalMsg').textContent = message;
      $('bdModalOk').textContent = okText;
      back.classList.add('show');
      const done = (v) => {
        back.classList.remove('show');
        $('bdModalOk').onclick = null;
        $('bdModalCancel').onclick = null;
        back.onclick = null;
        resolve(v);
      };
      $('bdModalOk').onclick = () => done(true);
      $('bdModalCancel').onclick = () => done(false);
      back.onclick = (e) => { if (e.target === back) done(false); };
    });
  }

  // ---------------- standalone tasks & collections ----------------
  const taskCenter = installTaskCenter(api, toast, refreshAll);
  const reloadCollections = installCollections(api, esc, token);

  // ---------------- tabs ----------------
  function switchTab(name) {
    if (!TAB_IDS.includes(name)) return;
    document.querySelectorAll('.nav-btn').forEach((b) => b.classList.toggle('active', b.dataset.tab === name));
    document.querySelectorAll('.tab').forEach((t) => t.classList.toggle('active', t.id === 'tab-' + name));
    if (name === 'qqlogin') ntqqRefresh();
    if (name === 'traces') loadTraces();
    if (name === 'memory') loadMemoryTab();
    if (name === 'collections') reloadCollections();
    if (name === 'persona') loadPersonaTab();
    if (name === 'settings') loadSettingsTab();
  }
  function memSubTab(name) {
    document.querySelectorAll('#memSubtabs .subtab').forEach((b) => b.classList.toggle('active', b.dataset.mem === name));
    document.querySelectorAll('.mem-pane').forEach((p) => p.classList.toggle('active', p.id === 'mem-' + name));
  }
  function isTabActive(name) {
    const el = $('tab-' + name);
    return Boolean(el && el.classList.contains('active'));
  }

  // ---------------- QQ / NTQQ ----------------
  const NTQQ_STATE = {
    online: ['teal', '已在线'], qr_ready: ['amber', '待扫码'], qr_scanned: ['amber', '已扫码待确认'],
    qr_expired: ['amber', '二维码过期'], reconnecting: ['amber', '断线重连中'], kicked: ['rose', '登录已失效'],
    logging_in: ['amber', '登录中'], quick_login: ['amber', '快速登录中'], starting: ['amber', '启动中'],
    session_init: ['amber', '初始化会话'], stopped: ['', '已停止'], offline: ['rose', '离线'],
    error: ['rose', '异常'], unavailable: ['rose', '未检测到本地 QQNT'],
  };
  function renderNtqq(st) {
    if (!st || typeof st !== 'object' || !$('ntqqStateTag')) return;
    const pair = NTQQ_STATE[st.state] || ['', st.state || '未知'];
    const tag = $('ntqqStateTag');
    tag.className = 'tag ' + pair[0];
    tag.textContent = pair[1];
    $('ntqqStateText').textContent = st.stateText || '零 Docker · 免云端签名服 · 直连官方 QQNT 内核 (win-ntqq)';

    const online = st.state === 'online' && st.selfUin;
    $('dotQq').className = 'dot ' + (online ? 'ok' : (pair[0] === 'rose' ? 'err' : ''));
    $('lblQq').textContent = online ? ('QQ ' + st.selfUin + (st.selfNick ? ' · ' + st.selfNick : '')) : ('QQ ' + pair[1]);

    const frame = $('ntqqQrFrame');
    const meta = $('ntqqQrMeta');
    if (online) {
      frame.innerHTML = '<div style="color:#3B2443;text-align:center">'
        + (st.avatarUrl ? '<img src="' + esc(st.avatarUrl) + '" style="width:96px;height:96px;border-radius:50%;margin-bottom:8px;border:4px solid ' + BAND.popipa + ';image-rendering:auto" />' : '')
        + '<div style="font-weight:900;font-size:16px">' + esc(st.selfNick || st.selfUin) + '</div>'
        + '<div style="font-size:12px;color:#94728C">QQ ' + esc(st.selfUin) + '</div>'
        + '<div style="margin-top:6px;color:' + BAND.popipa + ';font-weight:900">★ ON STAGE ★</div></div>';
      meta.textContent = st.reverseWsConnected ? '🟢 OneBot 反向 WS 已连接 ' + (st.reverseWsUrl || '') : '⏳ 正在连接反向 WS ' + (st.reverseWsUrl || '');
    } else if (st.qr && st.qr.pngDataUrl) {
      frame.innerHTML = '<img src="' + esc(st.qr.pngDataUrl) + '" alt="QQ Login QR" />';
      const left = Math.max(0, Math.round(((st.qr.expireAtMs || 0) - Date.now()) / 1000));
      meta.textContent = '二维码有效剩余约 ' + left + ' 秒 · 用手机 QQ 扫码后自动连接';
    } else {
      frame.innerHTML = '<div class="muted" style="color:#8a6a80;padding:12px">' + esc(st.stateText || '点击下方按钮生成二维码') + '</div>';
      meta.textContent = st.lastError || '';
    }

    const accts = st.quickLoginAccounts || [];
    $('ntqqQuickList').innerHTML = accts.length === 0 ? '' : '<span class="muted" style="font-weight:800">快速登录：</span>' + accts.map((a) =>
      '<button class="acct-pill" data-act="quick" data-id="' + esc(a.uin) + '">'
      + (a.faceUrl ? '<img class="acct-avatar" src="' + esc(a.faceUrl) + '" />' : '<span class="avatar-chip" style="width:28px;height:28px;background:' + colorFor(a.uin) + '">' + esc(String(a.nickName || a.uin).slice(0, 1)) + '</span>')
      + '<span>' + esc(a.nickName || a.uin) + ' (' + esc(a.uin) + ')</span></button>').join('');

    $('ntqqProfileBox').innerHTML = [
      '<span class="tag blue">engine ' + esc(st.engine || 'win-ntqq') + '</span>',
      '<span class="tag">QQNT ' + esc(st.qqVersion || '-') + '</span>',
      '<span class="tag">PID ' + esc(st.pid || '-') + '</span>',
      '<span class="tag">RSS ' + esc(st.rssMb || 0) + ' MB</span>',
      '<span class="tag ' + (st.reverseWsConnected ? 'teal' : 'amber') + '">反向WS ' + (st.reverseWsConnected ? '已连' : '未连') + '</span>',
    ].join('');

    const groups = st.groups || [];
    groups.forEach((g) => { if (g && g.groupId && g.groupName) knownGroupNames[String(g.groupId)] = String(g.groupName); });
    renderAllSpeakGroupViews();
    $('ntqqGroupsBox').innerHTML = groups.length === 0
      ? '<div class="muted">扫码上线后自动拉取已加入 QQ 群列表，可一键加入白名单并勾选发言群。</div>'
      : groups.map((g) => {
          const gid = String(g.groupId);
          const on = ntqqAllowGroups.includes(gid);
          const speak = on && isGroupSpeakOn(gid);
          return '<div class="grp-row' + (on ? ' on' : '') + '"><div class="row" style="gap:10px;flex-wrap:nowrap;min-width:0">'
            + '<span class="avatar-chip" style="background:' + colorFor(gid) + '">' + esc(String(g.groupName || gid).slice(0, 1)) + '</span>'
            + '<div style="min-width:0"><strong>' + esc(g.groupName || gid) + '</strong><div class="muted">' + esc(gid) + ' · ' + (g.memberCount || 0) + ' 人' + (on ? (speak ? ' · ✓ 允许说话' : ' · 🔇 仅旁听(禁言)') : '') + '</div></div></div>'
            + '<div class="row" style="flex-wrap:nowrap">'
            + (on ? '<label class="speak-pill' + (speak ? ' on' : '') + '" style="padding:3px 9px"><input type="checkbox" ' + (speak ? 'checked' : '') + ' data-act="grp-speak" data-id="' + esc(gid) + '" /><span>' + (speak ? '允许说话' : '仅旁听') + '</span></label>' : '')
            + '<button class="btn sm ' + (on ? 'sec' : '') + '" data-act="grp" data-id="' + esc(gid) + '">' + (on ? '移出白名单' : '+ 加入白名单') + '</button></div></div>';
        }).join('');

    const logs = st.logs || [];
    $('ntqqLogsBox').textContent = logs.slice(-40).map((l) => '[' + fmtClock(l.tsMs) + '] ' + String(l.level || 'info').toUpperCase() + ': ' + l.message).join('\n') || '等待日志...';

    if (!autoLoginSwitchDone) {
      autoLoginSwitchDone = true;
      if (['qr_ready', 'qr_expired', 'kicked', 'stopped', 'offline'].includes(st.state) && isTabActive('overview')) {
        switchTab('qqlogin');
        toast('QQ 尚未登录，已为你切换到扫码页面 ★');
      }
    }
  }
  function syncAllowFromConfig(cfg) {
    const al = (cfg && cfg.allow) || {};
    ntqqAllowGroups = (al.groups || []).map(String);
    if (Array.isArray(al.speakGroups)) {
      ntqqSpeakConfigured = true;
      ntqqSpeakGroups = al.speakGroups.map(String);
    } else {
      ntqqSpeakConfigured = false;
      ntqqSpeakGroups = [...ntqqAllowGroups];
    }
    renderAllSpeakGroupViews();
  }
  function isGroupSpeakOn(gid) {
    const id = String(gid);
    if (!ntqqAllowGroups.includes(id)) return false;
    return ntqqSpeakConfigured ? ntqqSpeakGroups.includes(id) : true;
  }
  function effectiveSpeakGroups() {
    return ntqqAllowGroups.filter((g) => isGroupSpeakOn(g));
  }
  function fmtGroupLabel(gid) {
    const nm = knownGroupNames[String(gid)];
    return nm && nm !== String(gid) ? (nm + ' (' + gid + ')') : ('群 ' + gid);
  }
  function renderSpeakChecklistHtml(ids, checkedList, actName) {
    if (!ids || ids.length === 0) {
      return '<div class="muted">当前白名单还没有 QQ 群（在「QQ 扫码与群开关」点 + 加入白名单或在设置里填群号后，即可在此勾选允许说话的群）。</div>';
    }
    return '<div class="speak-grid">' + ids.map((gid) => {
      const on = checkedList.includes(String(gid));
      return '<label class="speak-pill' + (on ? ' on' : '') + '">'
        + '<input type="checkbox" ' + (on ? 'checked' : '') + ' data-act="' + actName + '" data-id="' + esc(gid) + '" />'
        + '<span>' + esc(fmtGroupLabel(gid)) + (on ? ' · 允许说话' : ' · 仅旁听(禁言)') + '</span></label>';
    }).join('') + '</div>';
  }
  function renderAllSpeakGroupViews() {
    const eff = effectiveSpeakGroups();
    if ($('overviewSpeakBox')) $('overviewSpeakBox').innerHTML = renderSpeakChecklistHtml(ntqqAllowGroups, eff, 'grp-speak');
    if ($('ntqqWhitelistSpeakBox')) $('ntqqWhitelistSpeakBox').innerHTML = renderSpeakChecklistHtml(ntqqAllowGroups, eff, 'grp-speak');
  }
  function renderSettingsSpeakCheckboxes() {
    const box = $('cfgSpeakGroupsBox');
    const inp = $('cfgAllowGroups');
    if (!box || !inp) return;
    const ids = String(inp.value || '').split(/[,;，\s]+/).map((s) => s.trim()).filter((s) => Boolean(s) && s !== '0');
    box.innerHTML = ids.length === 0
      ? '<span class="muted">先在上方填写白名单群号，此处会出现各群的「允许说话」勾选框</span>'
      : ids.map((gid) => {
          const on = draftSpeakGroups.includes(gid);
          return '<label class="speak-pill' + (on ? ' on' : '') + '">'
            + '<input type="checkbox" ' + (on ? 'checked' : '') + ' data-act="draft-speak" data-id="' + esc(gid) + '" />'
            + '<span>' + esc(fmtGroupLabel(gid)) + (on ? ' · 允许说话' : ' · 仅旁听(禁言)') + '</span></label>';
        }).join('');
  }
  function draftSelectAllSpeak(canSpeak) {
    const ids = String(($('cfgAllowGroups') && $('cfgAllowGroups').value) || '').split(/[,;，\s]+/).map((s) => s.trim()).filter((s) => Boolean(s) && s !== '0');
    draftSpeakGroups = canSpeak ? [...ids] : [];
    renderSettingsSpeakCheckboxes();
  }
  async function saveGroupSpeakState(nextGroups, nextSpeak, msg) {
    const r = await api('/api/config', { method: 'POST', body: JSON.stringify({ allow: { groups: nextGroups, speakGroups: nextSpeak } }) });
    if (r && r.ok) {
      syncAllowFromConfig(r.config);
      draftSpeakGroups = effectiveSpeakGroups();
      renderSettingsSpeakCheckboxes();
      toast(msg);
      ntqqRefresh();
      refreshAll();
    } else {
      toast('保存群发言设置失败: ' + ((r && r.error) || ''));
    }
  }
  async function toggleGroupSpeak(groupId) {
    const id = String(groupId);
    if (!ntqqAllowGroups.includes(id)) return;
    const cur = effectiveSpeakGroups();
    const adding = !cur.includes(id);
    const nextSpeak = adding ? [...cur, id] : cur.filter((x) => x !== id);
    await saveGroupSpeakState(ntqqAllowGroups, nextSpeak, adding ? ('✅ 已选中群 ' + id + '：允许在群里说话') : ('🔇 已取消选中群 ' + id + '：保留白名单旁听，不在群里说话'));
  }
  async function setAllGroupsSpeak(canSpeak) {
    if (ntqqAllowGroups.length === 0) return toast('当前白名单还没有群聊 ♪');
    await saveGroupSpeakState(ntqqAllowGroups, canSpeak ? [...ntqqAllowGroups] : [], canSpeak ? '✅ 已勾选全部白名单群允许说话' : '🔇 已将全部白名单群设为仅旁听（禁言）');
  }
  async function ntqqRefresh() {
    const cfgRes = await api('/api/config');
    if (cfgRes && cfgRes.ok) syncAllowFromConfig(cfgRes.config);
    const st = await ntqqApi('/api/ntqq/status');
    if (st && st.ok === false && !st.state) {
      $('ntqqStateText').textContent = '无法连接 127.0.0.1:3191 原生 NTQQ 守护进程';
      return;
    }
    renderNtqq(st);
  }
  async function ntqqGetQr() {
    toast('正在请求腾讯登录二维码...');
    renderNtqq(await ntqqApi('/api/ntqq/qrcode', { method: 'POST' }));
  }
  async function ntqqAction(path) {
    const st = await ntqqApi(path, { method: 'POST' });
    renderNtqq(st);
    toast((st && (st.stateText || st.error)) || '操作已完成');
  }
  async function ntqqRefreshGroups() {
    toast('正在刷新已加入群列表...');
    renderNtqq(await ntqqApi('/api/ntqq/refresh-groups', { method: 'POST' }));
  }
  async function ntqqQuickLogin(uin) {
    toast('正在快速登录 ' + uin);
    renderNtqq(await ntqqApi('/api/ntqq/quick-login', { method: 'POST', body: JSON.stringify({ uin }) }));
  }
  async function ntqqToggleGroup(groupId) {
    const id = String(groupId);
    const curSpeak = effectiveSpeakGroups();
    const adding = !ntqqAllowGroups.includes(id);
    const nextGroups = adding ? [...ntqqAllowGroups, id] : ntqqAllowGroups.filter((x) => x !== id);
    // Newly whitelisted groups default to unchecked (listen-only) until explicitly selected for speaking!
    const nextSpeak = curSpeak.filter((x) => x !== id && nextGroups.includes(x));
    await saveGroupSpeakState(nextGroups, nextSpeak, adding ? ('已加入白名单: ' + id + '（默认仅旁听，勾选「允许说话」后才会在群里发言）') : ('已移出群白名单: ' + id));
  }

  // ---------------- overview ----------------
  async function refreshAll(statusOnly) {
    const ck = getChatKey();
    const st = await api('/api/status?chatKey=' + encodeURIComponent(ck));
    if (!st || st.ok === false) {
      $('dotModel').className = 'dot err';
      $('lblModel').textContent = 'Gateway 未响应';
      return;
    }
    const ob = st.onebot || {};
    const online = Boolean(ob.reverseWsConnected || ob.forwardWsConnected);
    $('dotOneBot').className = 'dot ' + (online ? 'ok' : '');
    $('lblOneBot').textContent = ob.reverseWsConnected ? 'OneBot 反向WS 已连' : (ob.forwardWsConnected ? 'OneBot 正向WS 已连' : 'OneBot 等待连接');
    $('dotModel').className = 'dot ok';
    $('lblModel').textContent = (st.runtime && st.runtime.model) || 'gemini-helium-low';
    $('lblTransport').textContent = 'mode: ' + (ob.transport || 'auto');

    isGlobalMuted = Boolean(st.router && st.router.globalMuted);
    $('btnMute').textContent = isGlobalMuted ? '★ 恢复响应' : '◆ 静音 30 分钟';
    $('btnMute').classList.toggle('danger', isGlobalMuted);

    const knownList = st.knownChats || [];
    $('knownChats').innerHTML = knownList.map((c) => '<option value="' + esc(c) + '"></option>').join('');
    const ckInput = $('chatKey');
    if (ckInput.value === 'group:123456789' && knownList.length > 0 && !knownList.includes('group:123456789')) {
      ckInput.value = st.activeChatKey || knownList[0];
    }

    if (Array.isArray(st.recentEvents) && st.recentEvents.length > 0) {
      const feedEl = $('liveFeed');
      if (feedEl.textContent.includes('等待实时事件')) {
        feedEl.innerHTML = st.recentEvents.slice().reverse().map(feedRowHtml).join('');
      }
    }

    const mem = st.memory || {};
    const t = mem.telemetry || {};
    $('kTurns').textContent = t.turns ?? 0;
    $('kAvgTok').textContent = Math.round(Number(t.avgPromptTokensEst || 0));
    const uncached = Number(t.totalPromptTokensEst || 0);
    const cached = Number(t.totalCachedTokensEst || 0);
    const hit = Number.isFinite(Number(t.cacheHitRatePct)) ? Math.min(100, Math.max(0, Math.round(Number(t.cacheHitRatePct)))) : pct(cached, uncached + cached);
    $('kCachePct').textContent = hit + '%';
    $('kMsgs').textContent = ((mem.messages && mem.messages.total) ?? 0) + ' / ' + ((mem.messages && mem.messages.unconsolidated) ?? 0);
    $('kFacts').textContent = ((mem.memories && mem.memories.valid) ?? 0) + ' / ' + ((mem.memories && mem.memories.historical) ?? 0);
    $('kMembers').textContent = ((mem.members && mem.members.profiled) ?? 0) + ' / ' + ((mem.members && mem.members.seen) ?? 0);

    $('diagChips').innerHTML = [
      '<span class="tag ' + (online ? 'teal' : 'amber') + '">OneBot ' + (online ? '已连接' : '等待') + '</span>',
      '<span class="tag blue">transport ' + esc(ob.transport || 'auto') + '</span>',
      '<span class="tag">model ' + esc((st.runtime && st.runtime.model) || '-') + '</span>',
      '<span class="tag">runtime ' + esc((st.runtime && st.runtime.mode) || 'antigravity') + '</span>',
      '<span class="tag ' + (isGlobalMuted ? 'rose' : 'teal') + '">' + (isGlobalMuted ? '全局静音中' : '正常响应') + '</span>',
    ].join('');
    $('statusJson').textContent = JSON.stringify({ onebot: st.onebot, runtime: st.runtime, router: st.router }, null, 2);
    renderSelfCheckReport(st.selfCheck);
    taskCenter.render(st.runtime && st.runtime.tasks);

    if (!statusOnly) {
      const cfgRes = await api('/api/config');
      if (cfgRes && cfgRes.ok) syncAllowFromConfig(cfgRes.config);
    }
    if (statusOnly === true) return;
    if (isTabActive('memory')) loadMemoryTab();
    if (isTabActive('traces')) loadTraces();
  }

  function renderSelfCheckReport(sc) {
    const el = $('selfCheckBox');
    if (!el) return;
    if (!sc || !Array.isArray(sc.checks)) {
      el.innerHTML = '<div class="muted">等待 60 秒自动巡检或点击「立即自检并自动修复」...</div>';
      return;
    }
    const overallMap = { healthy: ['teal', '全链路正常 HEALTHY'], action_required: ['amber', '需扫码确认 ACTION REQUIRED'], warning: ['amber', '注意事项 WARNING'] };
    const ov = overallMap[sc.overall] || ['rose', '链路异常 ' + String(sc.overall || 'ERROR').toUpperCase()];
    const healed = Array.isArray(sc.healedActions) && sc.healedActions.length > 0
      ? '<div class="muted mt8">✨ 自动修复：' + esc(sc.healedActions.join('；')) + '</div>' : '';
    el.innerHTML = '<div class="sc-head"><span class="tag ' + ov[0] + '">★ ' + ov[1] + '</span><span class="muted">巡检时间 ' + esc(fmtTime(sc.tsMs)) + '</span><span class="muted">' + esc(sc.summary || '') + '</span></div>'
      + '<div class="sc-grid">' + sc.checks.map((c) => {
          const ms = c.latencyMs ?? c.durationMs ?? c.ms;
          return '<div class="sc-item ' + esc(c.status) + '"><div class="t"><span class="lamp"></span>' + esc(c.title || c.id) + (ms != null ? ' <span class="muted">' + esc(ms) + 'ms</span>' : '') + '</div><div class="d">' + esc(c.detail || '') + '</div></div>';
        }).join('') + '</div>' + healed;
  }
  async function runSelfCheckNow() {
    toast('正在执行 5 层全链路自检与自动修复...');
    const sc = await api('/api/selfcheck', { method: 'POST', body: JSON.stringify({ autoHeal: true }) });
    renderSelfCheckReport(sc);
    await refreshAll();
    await ntqqRefresh();
    if (sc && sc.overall === 'action_required') {
      switchTab('qqlogin');
      toast('自检完成：QQ 需重新扫码登录，已切换到二维码页面');
    } else {
      toast(sc && sc.overall === 'healthy' ? '✅ 全链路 5 项自检全部通过！' : ('自检结果: ' + ((sc && (sc.summary || sc.overall || sc.error)) || '未知')));
    }
  }
  async function toggleGlobalMute() {
    const r = await api('/api/router/global-mute', { method: 'POST', body: JSON.stringify({ muteMinutes: isGlobalMuted ? 0 : 30 }) });
    toast(r && r.ok === false ? '切换静音失败: ' + (r.error || '') : (isGlobalMuted ? '已恢复全局聊天响应' : '已开启全局静音 30 分钟'));
    refreshAll();
  }
  async function sweepEpisodesNow() {
    toast('✦ 正在归档清理已完成与闲置的 QQ 后台会话...');
    const r = await api('/api/episodes/sweep', { method: 'POST', body: JSON.stringify({ forceRetireIdle: true }) });
    if (!r || r.ok === false) {
      toast('清理会话失败: ' + ((r && r.error) || '未知错误'));
      return;
    }
    await refreshAll();
    const cnt = Number(r.sweptCount || 0);
    const inf = Number(r.activeInFlightCount || 0);
    if (cnt > 0) toast('✓ 已归档收起 ' + cnt + ' 条闲置/残留会话（记忆与思考记录均已完整保留）');
    else if (inf > 0) toast('✓ 历史残留已清空（当前有 ' + inf + ' 条对话正在回复中，回复完自动收起）');
    else toast('✓ 左侧对话栏已经非常干净啦，没有残留会话 ♪');
  }

  // ---------------- traces ----------------
  async function loadTraces() {
    const ck = getChatKey();
    const kind = $('traceKindFilter').value;
    const q = new URLSearchParams({ limit: '50' });
    if (ck && !$('traceAllChats').checked) q.set('chatKey', ck);
    if (kind) q.set('kind', kind);
    const res = await api('/api/traces?' + q.toString());
    const list = (res && res.traces) || [];
    const box = $('traceList');
    if (list.length === 0) {
      box.innerHTML = '<div class="trace-item muted">当前会话还没有回合轨迹。群聊触发一次回复或运行睡眠整理后会出现在这里。</div>';
      return;
    }
    box.innerHTML = list.map((tr) => {
      const tok = Number(tr.actualInputTokens ?? tr.estPromptTokens ?? 0);
      const cache = Number(tr.actualCacheReadTokens ?? tr.estCachedTokens ?? 0);
      return '<div class="trace-item ' + (tr.id === activeTraceId ? 'active' : '') + '" data-act="trace" data-id="' + esc(tr.id) + '">'
        + '<div class="trace-meta"><span><span class="tag ' + (tr.kind === 'consolidate' ? 'amber' : 'blue') + '">' + esc(tr.kind) + '</span> #' + esc(tr.turnIndex) + (tr.reusedEpisode ? ' · DELTA' : ' · NEW') + '</span><span>' + esc(fmtTime(tr.tsMs)) + '</span></div>'
        + '<div class="trace-title">' + esc(tr.triggerSummary || tr.chatKey) + '</div>'
        + '<div class="trace-meta mt8"><span>' + esc(tr.model) + '</span><span>in:' + tok + ' + cache:' + cache + ' (' + pct(cache, tok + cache) + '%) · ' + esc(tr.thinkingCount || 0) + ' 思考</span></div>'
        + '</div>';
    }).join('');
    if (!activeTraceId && list[0]) openTrace(list[0].id);
  }
  async function openTrace(id) {
    activeTraceId = id;
    document.querySelectorAll('.trace-item').forEach((el) => el.classList.toggle('active', el.dataset.id === id));
    const res = await api('/api/traces/' + encodeURIComponent(id));
    if (!res || !res.ok || !res.trace) return;
    const tr = res.trace;
    const tokIn = Number(tr.actualInputTokens ?? tr.estPromptTokens ?? 0);
    const tokCache = Number(tr.actualCacheReadTokens ?? tr.estCachedTokens ?? 0);
    const tokOut = tr.actualOutputTokens ?? '-';
    const isReal = tr.actualInputTokens != null;
    const sections = tr.promptSections || [];
    const totalSecTok = sections.reduce((a, s) => a + (s.tokensEst || 0), 0) || 1;
    const stripHtml = sections.map((s, idx) => {
      const w = Math.max(3, Math.round(((s.tokensEst || 1) / totalSecTok) * 100));
      return '<div title="' + esc(s.name) + ': ' + s.tokensEst + ' tok" style="width:' + w + '%;background:' + PALETTE[idx % PALETTE.length] + '"></div>';
    }).join('');
    const legendHtml = sections.map((s, idx) => '<span class="tag" style="--c:' + PALETTE[idx % PALETTE.length] + '">' + esc(s.name) + ' · ' + s.tokensEst + '</span>').join('');
    const thinking = tr.thinking || [];
    const thoughtsHtml = thinking.length > 0
      ? thinking.map((th, i) => '<div class="thought-box"><span class="speaker">思考步骤 #' + (i + 1) + ' · ' + esc(th.model || tr.model) + '</span><div class="muted" style="margin-bottom:6px;padding-bottom:5px;border-bottom:1px dashed var(--border);font-family:var(--pixel-font)">in:' + (th.inputTokens || 0) + ' · cache:' + (th.cacheReadTokens || 0) + ' · out:' + (th.outputTokens || 0) + '</div>' + esc(th.thinking) + '</div>').join('')
      : '<div class="muted" style="padding:12px">本轮未从 Antigravity transcript 捕获到思考块（可能是离线模拟或模型未输出 thinking）。</div>';
    const sent = tr.sentMessages || [];
    const sentHtml = sent.length > 0
      ? '<div class="chat">' + sent.map((m) => '<div class="bubble out"><span class="who">★ 已发往 QQ</span>' + esc(typeof m === 'string' ? m : (m.text || m.content || JSON.stringify(m))) + '</div>').join('') + '</div>'
      : '';
    const sectionsHtml = sections.map((s, idx) =>
      '<div class="ctx-section"><div class="ctx-head" data-act="toggle-next"><span><span style="color:' + PALETTE[idx % PALETTE.length] + '">★</span> [' + esc(s.name) + ']</span><span class="muted">' + s.chars + ' 字符 · ~' + s.tokensEst + ' tok</span></div><div class="ctx-body">' + esc(s.content) + '</div></div>').join('');
    const tools = tr.toolCalls || [];
    const toolsHtml = tools.length > 0
      ? tools.map((tc) => '<div class="fact-row"><div><span class="tag blue">' + esc(tc.name) + '</span> <span class="muted">step #' + esc(tc.stepIndex) + '</span></div><pre class="code mt8">' + esc(JSON.stringify(tc.args, null, 2)) + '</pre></div>').join('')
      : '<div class="muted">本轮无记录到的工具调用。</div>';

    $('traceDetail').innerHTML =
      '<div class="row" style="justify-content:space-between;margin-bottom:10px">'
        + '<div class="row"><strong>' + esc(tr.chatKey) + '</strong><span class="tag blue">' + esc(tr.model) + '</span><span class="tag teal">' + (tr.reusedEpisode ? '复用 Episode #' + esc(tr.turnIndex) : '新 Episode #1') + '</span></div>'
        + '<div class="muted">' + esc(fmtTime(tr.tsMs)) + ' · 耗时 ' + esc(tr.latencyMs) + 'ms</div>'
      + '</div>'
      + '<div class="kpi-grid" style="margin-bottom:10px">'
        + '<div class="kpi" style="--band:' + BAND.roselia + '"><div class="stub"></div><div class="v">' + tokIn + '</div><div class="l">' + (isReal ? '新增输入 Token (未缓存)' : '估算新增输入 Token') + '</div></div>'
        + '<div class="kpi" style="--band:' + BAND.pasupare + '"><div class="stub"></div><div class="v">' + tokCache + ' (' + pct(tokCache, tokIn + tokCache) + '%)</div><div class="l">' + (isReal ? '前缀缓存命中' : '估算缓存前缀') + '</div></div>'
        + '<div class="kpi" style="--band:' + BAND.popipa + '"><div class="stub"></div><div class="v">' + esc(tokOut) + '</div><div class="l">输出 Token</div></div>'
        + '<div class="kpi" style="--band:' + BAND.hhw + '"><div class="stub"></div><div class="v">' + esc(tr.conversationId ? tr.conversationId.slice(0, 8) : '-') + '</div><div class="l">Antigravity 会话 ID</div></div>'
      + '</div>'
      + '<div class="tok-strip">' + stripHtml + '</div><div class="tok-legend">' + legendHtml + '</div>'
      + sentHtml
      + '<div class="subtabs" style="--band:' + BAND.roselia + '">'
        + '<button class="subtab active" data-act="trace-pane" data-pane="pane-think">★ 思考过程 (' + thinking.length + ')</button>'
        + '<button class="subtab" data-act="trace-pane" data-pane="pane-ctx">◆ 发送上下文 (' + sections.length + ' 段)</button>'
        + '<button class="subtab" data-act="trace-pane" data-pane="pane-tools">▶ 工具调用 (' + tools.length + ')</button>'
        + '<button class="subtab" data-act="trace-pane" data-pane="pane-raw">◈ 原始 Prompt</button>'
      + '</div>'
      + '<div id="pane-think" class="trace-pane">' + thoughtsHtml + '</div>'
      + '<div id="pane-ctx" class="trace-pane" style="display:none">' + sectionsHtml + '</div>'
      + '<div id="pane-tools" class="trace-pane" style="display:none">' + toolsHtml + '</div>'
      + '<div id="pane-raw" class="trace-pane" style="display:none"><pre class="code" style="max-height:460px">' + esc(tr.promptSent) + '</pre></div>';
  }
  function showTracePane(btn, paneId) {
    btn.parentElement.querySelectorAll('.subtab').forEach((b) => b.classList.toggle('active', b === btn));
    document.querySelectorAll('.trace-pane').forEach((p) => { p.style.display = p.id === paneId ? 'block' : 'none'; });
  }

  // ---------------- memory ----------------
  async function loadMemoryTab() {
    const ck = getChatKey();
    const showHist = $('showHistFacts').checked;
    const data = await api('/api/memory/overview?chatKey=' + encodeURIComponent(ck) + '&includeHistorical=' + (showHist ? '1' : '0'));
    if (!data || data.ok === false) return;
    const gc = (data.coreBlocks && data.coreBlocks.group_core) || { content: '', chars: 0, maxChars: 1200 };
    const wn = (data.coreBlocks && data.coreBlocks.working_notes) || { content: '', chars: 0, maxChars: 500 };
    if (document.activeElement !== $('groupCoreInput')) $('groupCoreInput').value = gc.content || '';
    $('groupCoreCap').textContent = gc.chars + ' / ' + gc.maxChars + ' 字符';
    $('groupCoreBar').style.width = pct(gc.chars, Math.max(1, gc.maxChars)) + '%';
    if (document.activeElement !== $('notesInput')) $('notesInput').value = wn.content || '';
    $('notesCap').textContent = wn.chars + ' / ' + wn.maxChars + ' 字符';
    $('notesBar').style.width = pct(wn.chars, Math.max(1, wn.maxChars)) + '%';

    const facts = data.facts || [];
    $('factsContainer').innerHTML = facts.length === 0
      ? '<div class="muted">暂无长期事实记录。平时多聊几句会自动记住，也可点击右上角「+ 添加一条记忆」。</div>'
      : facts.map((f) =>
          '<div class="fact-row ' + (f.validUntilMs ? 'hist pro-only' : '') + '">'
            + '<div class="row" style="justify-content:space-between">'
              + '<div class="row">'
                + '<span class="tag pink simple-only">★ 记住的事</span>'
                + '<span class="tag blue pro-only">' + esc(f.kind) + '</span><span class="tag teal pro-only">' + esc(f.entityId || 'group') + '</span>'
                + (f.validUntilMs ? '<span class="tag rose">已替代 → ' + esc(f.supersededBy || 'forgotten') + '</span>' : '<span class="tag pro-only">有效</span>')
                + '<span class="muted pro-only">ID: ' + esc(f.id) + ' · 权重 ' + esc(f.salience) + ' · 召回 ' + esc(f.accessCount) + ' 次</span>'
              + '</div>'
              + (f.validUntilMs ? '' : '<button class="btn danger sm" data-act="forget" data-id="' + esc(f.id) + '">遗忘</button>')
            + '</div>'
            + '<div class="mt8">' + esc(f.content) + '</div>'
          + '</div>').join('');

    const affinities = data.affinities || [];
    $('affinityGrid').innerHTML = affinities.length === 0
      ? '<div class="muted">暂无好感度记录。</div>'
      : affinities.map((a) => {
          const sc = Number(a.score ?? 50);
          return '<div class="member-card">'
            + '<div class="row" style="justify-content:space-between;flex-wrap:nowrap">'
              + '<div class="row" style="flex-wrap:nowrap;min-width:0"><span class="avatar-chip" style="background:' + colorFor(a.userId) + '">' + esc(String(a.displayName || '成').slice(0, 1)) + '</span>'
              + '<div style="min-width:0"><strong>' + esc(a.displayName || '成员') + '</strong> <span class="muted">(u' + esc(a.userId) + ')</span><div>' + starsHtml(sc) + '</div></div></div>'
              + '<strong style="font-size:18px;color:var(--primary)">' + Math.round(sc) + '</strong>'
            + '</div>'
            + '<div class="row mt8"><span class="tag">' + esc(a.stage || '亲近') + '</span>' + (a.relationLabel ? '<span class="tag blue">' + esc(a.relationLabel) + '</span>' : '') + '<span class="tag amber">情绪:' + esc(a.mood || '平静') + '</span></div>'
            + '<div class="bar mt8"><div style="width:' + Math.max(0, Math.min(100, sc)) + '%"></div></div>'
            + '<div class="row" style="justify-content:space-between">'
              + '<span class="muted">互动 ' + esc(a.interactionCount || 0) + ' 次' + (a.lastReason ? ' · ' + esc(a.lastReason) : '') + '</span>'
              + '<span class="row"><button class="btn sec sm" data-act="aff" data-id="' + esc(a.userId) + '" data-delta="-5">-5</button><button class="btn sm" data-act="aff" data-id="' + esc(a.userId) + '" data-delta="5">+5</button></span>'
            + '</div></div>';
        }).join('');

    const slangList = data.slang || [];
    $('slangContainer').innerHTML = slangList.length === 0
      ? '<div class="muted">暂无群黑话记录。</div>'
      : slangList.map((s) =>
          '<div class="fact-row"><div class="row" style="justify-content:space-between"><strong>🗣️ ' + esc(s.term) + '</strong>'
          + '<button class="btn danger sm" data-act="slang-del" data-term="' + esc(s.term) + '">删除</button></div>'
          + '<div class="muted mt8">' + esc(s.meaning || '') + '</div></div>').join('');

    const members = data.members || [];
    const editingCard = document.activeElement && String(document.activeElement.id || '').startsWith('card-');
    if (editingCard) return;
    $('membersGrid').innerHTML = members.length === 0
      ? '<div class="muted">暂未观察到群成员。</div>'
      : members.map((m) =>
          '<div class="member-card">'
            + '<div class="row" style="justify-content:space-between"><div class="row"><span class="avatar-chip" style="background:' + colorFor(m.userId) + '">' + esc(String(m.displayName || '群').slice(0, 1)) + '</span>'
            + '<strong>' + esc(m.displayName || '群友') + '</strong><span class="muted">(u' + esc(m.userId) + ')</span></div><span class="tag">消息 ' + esc(m.msgCount) + '</span></div>'
            + '<textarea id="card-' + esc(m.userId) + '" class="mt8" style="min-height:76px" placeholder="编写该群友的紧凑画像卡（<=240字）...">' + esc(m.cardText || '') + '</textarea>'
            + '<div class="row mt8"><button class="btn sec sm" data-act="card-save" data-id="' + esc(m.userId) + '" data-name="' + esc(m.displayName || '') + '">保存画像</button></div>'
          + '</div>').join('');
  }
  async function mutate(payload) {
    return api('/api/memory/mutate', { method: 'POST', body: JSON.stringify({ chat_key: getChatKey(), ...payload }) });
  }
  async function saveCore(blockName) {
    const content = $(blockName === 'group_core' ? 'groupCoreInput' : 'notesInput').value;
    const r = await mutate({ action: 'set_core_block', block_name: blockName, mode: 'replace', content });
    toast(r.ok ? '已保存 ' + blockName : '失败: ' + (r.message || r.error));
    loadMemoryTab();
  }
  function toggleAddFact() {
    const b = $('addFactBox');
    b.style.display = b.style.display === 'none' ? 'block' : 'none';
  }
  async function submitNewFact() {
    const content = $('newFactContent').value.trim();
    if (!content) return toast('请先输入事实内容');
    const r = await mutate({
      action: 'upsert_fact',
      entity_id: $('newFactEntity').value.trim() || getChatKey(),
      kind: $('newFactKind').value,
      salience: Number($('newFactSalience').value) || 0.8,
      supersede_id: $('newFactSupersede').value.trim() || undefined,
      content,
    });
    toast(r.ok ? '已写入事实 (' + (r.action || 'ok') + ')' : '写入失败: ' + r.error);
    if (r.ok) { $('newFactContent').value = ''; loadMemoryTab(); }
  }
  async function forgetFact(id) {
    if (!(await bdConfirm('将事实 ' + id + ' 标记为历史失效？\n（双时态保留，不会物理删除）', '遗忘这条记忆', '遗忘'))) return;
    const r = await mutate({ action: 'forget_fact', memory_id: id });
    toast(r.ok ? '已将事实标记为历史失效' : '操作失败');
    loadMemoryTab();
  }
  async function saveMemberCard(userId, displayName) {
    const r = await mutate({ action: 'set_speaker_card', user_id: userId, display_name: displayName, content: $('card-' + userId).value });
    toast(r.ok ? '已更新群友画像' : '保存失败: ' + (r.message || r.error));
    loadMemoryTab();
  }
  async function adjustAffinity(userId, delta) {
    const r = await mutate({ action: 'set_affinity', user_id: userId, delta, reason: 'WebUI 快捷调整' });
    toast(r.ok ? '已调整好感度 (' + (delta > 0 ? '+' : '') + delta + ')' : '调整失败: ' + (r.error || ''));
    loadMemoryTab();
  }
  async function saveAffinityForm() {
    const userId = $('affUserId').value.trim();
    if (!userId) return toast('请先输入 QQ 号');
    const scoreRaw = $('affScore').value.trim();
    const r = await mutate({
      action: 'set_affinity',
      user_id: userId,
      display_name: $('affDisplayName').value.trim() || undefined,
      relation_label: $('affRelation').value.trim() || undefined,
      mood: $('affMood').value.trim() || undefined,
      set_score: scoreRaw !== '' ? Number(scoreRaw) : undefined,
      reason: 'WebUI 手动设定',
    });
    toast(r.ok ? '已保存好感度设定' : '保存失败: ' + (r.error || ''));
    loadMemoryTab();
  }
  async function submitSlang() {
    const term = $('slangTerm').value.trim();
    const meaning = $('slangMeaning').value.trim();
    if (!term || !meaning) return toast('请填写黑话词条和释义');
    const r = await mutate({ action: 'upsert_slang', term, meaning });
    toast(r.ok ? '已保存黑话: ' + term : '保存失败: ' + (r.error || ''));
    if (r.ok) { $('slangTerm').value = ''; $('slangMeaning').value = ''; loadMemoryTab(); }
  }
  async function deleteSlangItem(term) {
    if (!(await bdConfirm('确定删除黑话「' + term + '」吗？', '删除黑话', '删除'))) return;
    const r = await mutate({ action: 'delete_slang', term });
    toast(r.ok ? '已删除黑话: ' + term : '删除失败');
    loadMemoryTab();
  }
  async function doRecall() {
    const res = await api('/api/memory/recall', {
      method: 'POST',
      body: JSON.stringify({
        chat_key: getChatKey(),
        query: $('recallQ').value.trim(),
        include_raw_messages: $('recallRaw').checked,
        include_historical: $('recallHist').checked,
        limit: 8,
      }),
    });
    $('recallResult').textContent = JSON.stringify(res, null, 2);
  }
  async function runConsolidate() {
    toast('🌙 正在执行睡眠记忆整理...');
    const r = await api('/api/memory/consolidate', { method: 'POST', body: JSON.stringify({ chatKey: getChatKey() }) });
    toast('睡眠整理完成: ' + ((r.runs && r.runs.length) || 0) + ' 个会话已处理');
    refreshAll();
  }

  // ---------------- persona ----------------
  function updatePersonaMetrics() {
    const raw = $('personaEditor').value;
    const clean = raw.replace(/<!-{2}[\s\S]*?-{2}>/g, '').trim();
    $('personaMetrics').textContent = clean.length + ' 有效字符 · ~' + Math.ceil(clean.length * 0.65) + ' tokens';
  }
  async function loadPersonaTab() {
    const res = await api('/api/persona');
    if (!res || !res.ok) return;
    $('personaEditor').value = res.rawContent ?? res.content ?? '';
    updatePersonaMetrics();
    const list = res.backups || [];
    $('personaHistoryList').innerHTML = list.length === 0
      ? '<div class="muted">暂无历史备份（保存修改后自动生成）。</div>'
      : list.map((b) => '<div class="fact-row"><div style="font-size:12px;font-weight:800;word-break:break-all">🎼 ' + esc(b.name) + '</div><div class="row mt8" style="justify-content:space-between"><span class="muted">' + esc(b.size) + ' bytes</span><button class="btn sec sm" data-act="persona-restore" data-name="' + esc(b.name) + '">加载到编辑器</button></div></div>').join('');
  }
  async function savePersona() {
    const r = await api('/api/persona', { method: 'POST', body: JSON.stringify({ content: $('personaEditor').value }) });
    toast(r.ok ? '人格已保存，下一轮自动热加载生效 ★' : '保存失败: ' + r.error);
    loadPersonaTab();
  }
  const PERSONA_TEMPLATES = {
    anon: '# 角色设定：爱音\n- 身份：高中女子乐队的节奏吉他手，活泼开朗、带一点小虚荣又很会照顾群友气氛的元气少女。\n- 说话风格：自然口语化，像真实群友发微信/QQ一样简短（1~3句），偶尔用「♪」「☆」，绝不长篇大论说教或暴露自己是 AI。\n- 兴趣：弹吉他（最爱自己的冲浪绿电吉他）、追潮流穿搭、逛咖啡甜品店、和大家一起聊音乐与日常。',
    warm: '# 角色设定：小星\n- 身份：群里温柔靠谱、记性很好的日常伙伴。\n- 说话风格：亲切自然、简短真诚，会认真倾听群友吐槽，偶尔温和接梗，不刷屏、不用客服腔。\n- 特长：帮大家查资料、总结重点、记住群友的喜好与约定。',
    witty: '# 角色设定：小凛\n- 身份：表面嘴硬傲娇、其实很关心群友的吐槽役损友。\n- 说话风格：犀利幽默、一针见血的短句吐槽，不刻意卖萌，被夸奖时会不好意思地转移话题。'
  };
  async function applyPersonaPreset(kind) {
    const tpl = PERSONA_TEMPLATES[kind];
    if (!tpl) return;
    const cur = ($('personaEditor').value || '').trim();
    if (cur && !(await bdConfirm('编辑器里已有内容，要用该性格模板替换当前编辑框内容吗？\n（替换后需点击「保存」才会正式生效，旧版也会自动备份）', '套用性格模板', '套用模板'))) return;
    $('personaEditor').value = tpl;
    updatePersonaMetrics();
    toast('已填入性格模板，改改名字后点击「保存人设」即可生效 ♪');
  }
  function setTalkPreset(kind) {
    if (kind === 'quiet') {
      $('cfgPersonaDriven').checked = false;
      $('cfgProactive').checked = false;
      $('cfgActiveProb').value = 0.35;
      $('cfgAmbientProb').value = 0;
      $('cfgMaxWakesHr').value = 80;
      $('cfgMaxSendsMin').value = 10;
      toast('已选「安静高冷」预设（点下方保存生效）');
    } else if (kind === 'lively') {
      $('cfgPersonaDriven').checked = false;
      $('cfgProactive').checked = true;
      $('cfgActiveProb').value = 0.95;
      $('cfgAmbientProb').value = 0.60;
      $('cfgMaxWakesHr').value = 180;
      $('cfgMaxSendsMin').value = 16;
      toast('已选「元气话痨」预设（点下方保存生效）');
    } else {
      $('cfgPersonaDriven').checked = true;
      $('cfgProactive').checked = false;
      $('cfgActiveProb').value = 0.80;
      $('cfgAmbientProb').value = 0.25;
      $('cfgMaxWakesHr').value = 120;
      $('cfgMaxSendsMin').value = 12;
      toast('已选「自然适中」推荐预设（点下方保存生效）');
    }
    syncRange('cfgActiveProb');
    syncRange('cfgAmbientProb');
  }

  async function restorePersona(name) {
    const r = await api('/api/persona/backup?name=' + encodeURIComponent(name));
    if (r && r.ok && r.content != null) {
      $('personaEditor').value = r.content;
      updatePersonaMetrics();
      toast('已载入备份内容，点击「保存并热加载人格」生效');
    }
  }

  // ---------------- settings ----------------
  function syncRange(id) {
    const el = $(id);
    const out = $(id + 'Out');
    if (el && out) out.textContent = Number(el.value).toFixed(2);
  }
  function setTag(el, tone, text) { el.className = 'tag ' + tone; el.textContent = text; }
  async function refreshCuaHealth() {
    const axTag = $('tagCuaAx');
    if (!axTag) return;
    const d = await api('/api/cua/status?force=1');
    if (!d || d.ok === false) { setTag(axTag, 'amber', '辅助功能: 自检暂不可用'); return; }
    const hs = d.helperStatus || {};
    const perms = hs.permissions || {};
    const disp = hs.display || {};
    const axOk = perms.accessibility === true;
    const scrOk = perms.screenRecording === true;
    const kaActive = d.keepAwakeActive === true;
    setTag(axTag, axOk ? 'teal' : 'rose', '辅助功能: ' + (axOk ? '已授权' : (d.helperInstalled ? '未授权' : '未安装 Helper')));
    setTag($('tagCuaScreen'), scrOk ? 'teal' : 'rose', '录屏权限: ' + (scrOk ? '已授权' : (d.helperInstalled ? '未授权' : '未安装 Helper')));
    setTag($('tagKeepAwake'), kaActive ? 'teal' : (d.keepDisplayAwake ? 'amber' : ''), '防息屏保活: ' + (kaActive ? ('运行中 PID ' + (d.keepAwakePid || '')) : (d.keepDisplayAwake ? '待启动' : '未启用')));
    setTag($('tagScreenLock'), disp.screenLocked ? 'rose' : (disp.asleep ? 'amber' : 'teal'), '锁屏状态: ' + (disp.screenLocked ? '已锁屏 (CUA 不可用)' : (disp.asleep ? '显示休眠 (将自动唤醒)' : '桌面已解锁')));
    if (hs.error) $('cuaHealthHint').textContent = 'CUA 自检提示: ' + hs.error;
  }
  async function loadSettingsTab() {
    const r = await api('/api/config');
    if (!r || !r.ok) return;
    const c = r.config || {};
    const rt = c.runtime || {};
    const ob = c.onebot || {};
    const so = c.social || {};
    const rl = so.rateLimit || {};
    $('cfgChatModel').value = rt.model || 'gemini-helium-low';
    $('cfgConsModel').value = rt.consolidatorModel || 'gemini-helium-medium';
    $('cfgMaxEpTurns').value = rt.maxEpisodeTurns ?? 6;
    $('cfgAllowWebSearch').checked = rt.allowWebSearch !== false;
    $('cfgAllowBrowser').checked = rt.allowBrowser !== false;
    $('cfgAllowComputerUse').checked = rt.allowComputerUse === true;
    $('cfgCuaOwnerGroupAt').checked = rt.computerUseAllowOwnerGroupAt !== false;
    $('cfgKeepDisplayAwake').checked = rt.keepDisplayAwake === true;
    if ($('cfgArchiveRetiredEpisodes')) $('cfgArchiveRetiredEpisodes').checked = rt.archiveRetiredEpisodes !== false;
    taskCenter.load(rt.tasks);
    $('cfgTransport').value = ob.transport || 'reverse-ws';
    $('cfgReverseWsPort').value = (ob.reverseWs && ob.reverseWs.port) ?? 3021;
    $('cfgReverseWsPath').value = (ob.reverseWs && ob.reverseWs.path) || '/onebot/v11/ws';
    $('cfgAllowGroups').value = ((c.allow && c.allow.groups) || []).join(', ');
    syncAllowFromConfig(c);
    draftSpeakGroups = effectiveSpeakGroups();
    renderSettingsSpeakCheckboxes();
    $('cfgAllowPrivate').value = ((c.allow && c.allow.private) || []).join(', ');
    $('cfgDenyUsers').value = ((c.deny && c.deny.users) || []).join(', ');
    $('cfgOwnerQQ').value = c.ownerQQ || '';
    $('cfgBotNames').value = (c.botNames || []).join(', ');
    $('cfgMaxWakesHr').value = rl.maxWakesPerHour ?? 240;
    $('cfgMaxSendsMin').value = rl.maxSendsPerMinute ?? 32;
    $('cfgActiveProb').value = so.activeReplyProbability ?? 0.85;
    $('cfgAmbientProb').value = so.ambientReplyProbability ?? 0.38;
    syncRange('cfgActiveProb');
    syncRange('cfgAmbientProb');
    $('cfgPersonaDriven').checked = so.personaDrivenEngagement !== false;
    $('cfgProactive').checked = so.proactiveEnabled === true;

    const tts = c.tts || {};
    const gs = tts.gptSovits || {};
    $('cfgTtsEnabled').checked = tts.enabled !== false;
    $('cfgTtsTrigger').value = tts.triggerMode || 'on-demand';
    $('cfgTtsProvider').value = tts.provider || 'edge-neural';
    $('cfgTtsEdgeVoice').value = tts.edgeVoice || 'zh-CN-XiaoyiNeural';
    $('cfgTtsRate').value = tts.rate || '+4%';
    $('cfgTtsPitch').value = tts.pitch || '+5Hz';
    $('cfgTtsFallback').checked = tts.fallbackToEdge !== false;
    $('cfgSovitsUrl').value = gs.endpoint || 'http://127.0.0.1:9880';
    $('cfgSovitsRef').value = gs.refAudioPath || '';
    $('cfgSovitsPrompt').value = gs.promptText || '';
    $('cfgSovitsLang').value = gs.textLang || 'zh';
    syncTtsProviderUi();

    const stk = c.stickers || {};
    if ($('cfgStkEnabled')) {
      $('cfgStkEnabled').checked = stk.enabled !== false;
      if ($('cfgStkAllowFaces')) $('cfgStkAllowFaces').checked = stk.allowSystemFaces !== false;
      $('cfgStkAutoCollect').checked = stk.autoCollect !== false;
      $('cfgStkProb').value = stk.replyProbability ?? 0.28;
      $('cfgStkCooldown').value = stk.cooldownSec ?? 45;
      $('cfgStkSendMode').value = stk.sendMode || 'mixed';
      $('cfgStkMaxLib').value = stk.maxLibrarySize ?? 200;
      syncRange('cfgStkProb');
      syncRange('cfgStkCooldown');
      loadStickerGallery();
    }
    refreshCuaHealth();
  }
  function syncTtsProviderUi() {
    const prov = ($('cfgTtsProvider') && $('cfgTtsProvider').value) || 'edge-neural';
    if ($('boxTtsEdge')) $('boxTtsEdge').style.display = prov === 'edge-neural' ? 'block' : 'none';
    if ($('boxTtsSovits')) $('boxTtsSovits').style.display = prov === 'gpt-sovits' ? 'block' : 'none';
  }
  function collectTtsPatch() {
    return {
      enabled: $('cfgTtsEnabled').checked,
      triggerMode: $('cfgTtsTrigger').value,
      provider: $('cfgTtsProvider').value,
      edgeVoice: $('cfgTtsEdgeVoice').value,
      rate: $('cfgTtsRate').value.trim() || '+4%',
      pitch: $('cfgTtsPitch').value.trim() || '+5Hz',
      fallbackToEdge: $('cfgTtsFallback').checked,
      gptSovits: {
        endpoint: $('cfgSovitsUrl').value.trim() || 'http://127.0.0.1:9880',
        refAudioPath: $('cfgSovitsRef').value.trim(),
        promptText: $('cfgSovitsPrompt').value.trim(),
        promptLang: $('cfgSovitsLang').value,
        textLang: $('cfgSovitsLang').value,
      },
    };
  }
  function collectStickersPatch() {
    if (!$('cfgStkEnabled')) return undefined;
    return {
      enabled: $('cfgStkEnabled').checked,
      allowSystemFaces: $('cfgStkAllowFaces') ? $('cfgStkAllowFaces').checked : true,
      autoCollect: $('cfgStkAutoCollect').checked,
      replyProbability: Number($('cfgStkProb').value),
      cooldownSec: Math.max(0, Number($('cfgStkCooldown').value) || 0),
      sendMode: $('cfgStkSendMode').value || 'mixed',
      maxLibrarySize: Math.max(20, Number($('cfgStkMaxLib').value) || 200),
    };
  }
  async function loadStickerGallery() {
    const box = $('stkGalleryBox');
    if (!box) return;
    const q = ($('stkSearchInput') && $('stkSearchInput').value.trim()) || '';
    const r = await api('/api/stickers?status=approved&limit=120&query=' + encodeURIComponent(q));
    if (!r || !r.ok) return;
    const st = r.stats || {};
    if ($('stkStatsSummary')) {
      $('stkStatsSummary').textContent = '已入库 ' + (st.approved || 0) + ' 张 · 待审 ' + (r.pendingAuditCount || 0) + ' 张 · 已拉黑 ' + (st.blocked || 0) + ' 张';
    }
    const list = r.stickers || [];
    if (list.length === 0) {
      box.innerHTML = '<div class="muted" style="grid-column:1/-1;padding:10px">图库暂时还是空的～开启左侧「AI 自动审图偷表情包」后她在聊天里看到好玩的图会自动收进来，也可以点右上角「+ 上传表情包」直接喂给她 ♪</div>';
      return;
    }
    box.innerHTML = list.map((it) => {
      const imgUrl = '/api/stickers/image?md5=' + encodeURIComponent(it.md5) + '&token=' + encodeURIComponent(token);
      const tagStr = (it.tags || []).join(',');
      const srcLabel = it.sourceChat === 'local_import' ? '本地导入' : 'AI偷图';
      return '<div style="border:1px solid var(--edge,rgba(255,255,255,0.14));border-radius:10px;padding:7px;background:rgba(0,0,0,0.14);display:flex;flex-direction:column;gap:5px">'
        + '<div style="height:92px;display:flex;align-items:center;justify-content:center;background:rgba(255,255,255,0.04);border-radius:7px;overflow:hidden">'
        + '<img src="' + esc(imgUrl) + '" style="max-width:100%;max-height:88px;object-fit:contain" loading="lazy" /></div>'
        + '<div style="font-size:11.5px;font-weight:700;white-space:nowrap;overflow:hidden;text-overflow:ellipsis" title="' + esc(it.caption || it.md5) + '">' + esc(it.caption || ('表情 ' + it.md5.slice(0, 6))) + '</div>'
        + '<input value="' + esc(tagStr) + '" placeholder="标签(逗号隔开)" style="font-size:11px;padding:3px 6px" data-stk-tag="' + esc(it.md5) + '" onchange="saveStickerTagInput(this)" />'
        + '<div class="row" style="justify-content:space-between;font-size:10.5px">'
        + '<span class="muted">' + esc(srcLabel) + ' · 用' + (it.usedCount || 0) + '次</span>'
        + '<span class="row" style="gap:4px">'
        + '<button type="button" class="btn sec sm" style="padding:2px 6px;font-size:10.5px" data-act="stk-test" data-id="' + esc(it.md5) + '">发测试</button>'
        + '<button type="button" class="btn danger sm" style="padding:2px 6px;font-size:10.5px" data-act="stk-del" data-id="' + esc(it.md5) + '">删</button>'
        + '</span></div></div>';
    }).join('');
  }
  async function saveStickerTagInput(inp) {
    const md5 = inp && inp.getAttribute('data-stk-tag');
    if (!md5) return;
    const r = await api('/api/stickers/update', { method: 'POST', body: JSON.stringify({ md5, tags: inp.value }) });
    toast(r && r.ok ? '已更新表情包标签 ★' : '更新标签失败');
  }
  async function deleteStickerItem(md5) {
    const r = await api('/api/stickers/delete', { method: 'POST', body: JSON.stringify({ md5 }) });
    if (r && r.ok) {
      toast('已删除并拉黑该表情包（不会再重复偷入）');
      loadStickerGallery();
    }
  }
  async function testStickerToOwner(md5) {
    const stEl = $('stkStatusHint');
    if (stEl) stEl.textContent = '正在向管理员私聊发送测试 QQ 动画表情...';
    const r = await api('/api/stickers/test', {
      method: 'POST',
      body: JSON.stringify({ md5: md5 || '', stickersOverride: collectStickersPatch() }),
    });
    if (!r || !r.ok) {
      const msg = (r && r.error) || '发送失败';
      if (stEl) stEl.textContent = '⚠️ ' + msg;
      toast('表情包测试失败: ' + msg);
      return;
    }
    if (stEl) stEl.textContent = '✅ 已向管理员私聊 (' + r.sentToChatKey + ') 发送原生无边框 QQ 动画表情！';
    toast('已发送测试表情包到管理员私聊 ★');
    loadStickerGallery();
  }
  async function importStickersByPath() {
    const p = ($('stkImportPath') && $('stkImportPath').value.trim()) || '';
    if (!p) return toast('请先填写本地表情包文件夹或图片路径 ♪');
    const r = await api('/api/stickers/import', { method: 'POST', body: JSON.stringify({ path: p }) });
    if (!r || !r.ok) return toast('导入失败: ' + ((r && r.error) || ''));
    toast('成功导入 ' + (r.importedCount || 1) + ' 张表情包 ★');
    $('stkImportPath').value = '';
    loadStickerGallery();
  }
  async function uploadStickerFiles(inputEl) {
    const files = Array.from((inputEl && inputEl.files) || []);
    if (files.length === 0) return;
    let okCount = 0;
    for (const f of files.slice(0, 40)) {
      const b64 = await new Promise((resolve) => {
        const reader = new FileReader();
        reader.onload = () => resolve(String(reader.result || ''));
        reader.onerror = () => resolve('');
        reader.readAsDataURL(f);
      });
      if (!b64) continue;
      const r = await api('/api/stickers/import', {
        method: 'POST',
        body: JSON.stringify({ base64: b64, fileName: f.name }),
      });
      if (r && r.ok) okCount += 1;
    }
    inputEl.value = '';
    toast('已上传入库 ' + okCount + ' 张表情包 ★');
    loadStickerGallery();
  }
  async function auditAndReloadStickers() {
    await api('/api/stickers/audit-now', { method: 'POST', body: '{}' });
    await loadStickerGallery();
    toast('表情包图库已刷新 ★');
  }
  let activePreviewAudio = null;
  async function previewTtsAudio(sendToOwner) {
    const text = ($('ttsPreviewText').value || '').trim();
    if (!text) return toast('请先输入一句试听台词 ♪');
    const stEl = $('ttsPreviewStatus');
    stEl.textContent = sendToOwner ? '正在合成语音并发送 QQ 语音条到管理员私聊...' : '正在合成试听语音...';
    const r = await api('/api/tts/test', {
      method: 'POST',
      body: JSON.stringify({ text, ttsOverride: collectTtsPatch(), sendToOwner: Boolean(sendToOwner) }),
    });
    if (!r || !r.ok) {
      stEl.textContent = '⚠️ 试听失败：' + ((r && r.error) || '未知错误');
      toast('语音试听失败: ' + ((r && r.error) || ''));
      return;
    }
    if (sendToOwner) {
      stEl.textContent = '✅ 已向管理员私聊 (' + r.sentToChatKey + ') 发送原生 QQ 语音条！打开手机 QQ 即可点击收听 ♪';
      toast('已发送测试 QQ 语音条到管理员私聊 ★');
      return;
    }
    try {
      if (activePreviewAudio) { try { activePreviewAudio.pause(); } catch {} }
      activePreviewAudio = new Audio('data:' + (r.mimeType || 'audio/mpeg') + ';base64,' + r.audioBase64);
      await activePreviewAudio.play();
      stEl.textContent = '♪ 正在播放试听（引擎：' + r.providerUsed + ' · 台词：「' + r.spokenText + '」）';
      toast('正在播放语音试听 ♪');
    } catch (e) {
      stEl.textContent = '已生成音频，但浏览器拦截了自动播放: ' + (e.message || e);
    }
  }
  async function saveSettings() {
    const splitIds = (v) => String(v || '').split(/[,;，\s]+/).map((s) => s.trim()).filter(Boolean);
    const splitQqIds = (v) => splitIds(v).filter((s) => s !== '0');
    const nextGroups = splitQqIds($('cfgAllowGroups').value);
    const nextSpeak = nextGroups.filter((g) => draftSpeakGroups.includes(g));
    const patch = {
      ownerQQ: $('cfgOwnerQQ').value.trim(),
      botNames: splitIds($('cfgBotNames').value),
      allow: { groups: nextGroups, speakGroups: nextSpeak, private: splitQqIds($('cfgAllowPrivate').value) },
      deny: { users: splitQqIds($('cfgDenyUsers').value) },
      onebot: {
        transport: $('cfgTransport').value,
        reverseWs: { port: Number($('cfgReverseWsPort').value) || 3021, path: $('cfgReverseWsPath').value.trim() || '/onebot/v11/ws' },
      },
      runtime: {
        model: $('cfgChatModel').value,
        consolidatorModel: $('cfgConsModel').value,
        maxEpisodeTurns: Number($('cfgMaxEpTurns').value) || 6,
        allowWebSearch: $('cfgAllowWebSearch').checked,
        allowBrowser: $('cfgAllowBrowser').checked,
        allowComputerUse: $('cfgAllowComputerUse').checked,
        computerUseAllowOwnerGroupAt: $('cfgCuaOwnerGroupAt').checked,
        keepDisplayAwake: $('cfgKeepDisplayAwake').checked,
        archiveRetiredEpisodes: $('cfgArchiveRetiredEpisodes') ? $('cfgArchiveRetiredEpisodes').checked : true,
        tasks: taskCenter.patch(),
      },
      social: {
        personaDrivenEngagement: $('cfgPersonaDriven').checked,
        proactiveEnabled: $('cfgProactive').checked,
        activeReplyProbability: Number($('cfgActiveProb').value),
        ambientReplyProbability: Number($('cfgAmbientProb').value),
        rateLimit: {
          maxWakesPerHour: Number($('cfgMaxWakesHr').value) || 240,
          maxSendsPerMinute: Number($('cfgMaxSendsMin').value) || 32,
        },
      },
      tts: collectTtsPatch(),
      stickers: collectStickersPatch(),
    };
    const r = await api('/api/config', { method: 'POST', body: JSON.stringify(patch) });
    toast(r.ok ? '配置已保存并热生效 ★' : '保存失败: ' + r.error);
    loadSettingsTab();
    refreshAll();
  }

  // ---------------- simulator ----------------
  async function simPreview(persist) {
    const sender = $('simSender').value.trim() || '测试群友';
    const content = $('simText').value.trim();
    if (!content) return toast('先输入一句模拟群消息吧 ♪');
    const atSelf = $('simAt') ? $('simAt').checked : true;
    const r = await api('/api/simulator/preview', {
      method: 'POST',
      body: JSON.stringify({ chatKey: getChatKey(), userId: $('simUserId').value.trim() || '10001', senderName: sender, content, persist, atSelf }),
    });
    if (!r || !r.ok) { toast('失败: ' + ((r && r.error) || '')); return; }
    const taskLine = r.task ? (' · 任务分流：' + esc(taskCenter.desc(r.task))) : '';
    $('simOut').innerHTML =
      '<div class="chat"><div class="bubble in"><span class="who">' + esc(sender) + '</span>' + esc(content) + '</div>'
      + '<div class="bubble out"><span class="who">★ Agent 将看到</span>总估算 ' + esc(r.frame && r.frame.tokensEst) + ' tokens (+ ~' + esc(r.toolSchemaTokensEst) + ' 工具 Schema) · 自动预召回 ' + ((r.autoRecalls && r.autoRecalls.length) || 0) + ' 条' + taskLine + '</div></div>'
      + (r.sections || []).map((s, idx) =>
          '<div class="ctx-section"><div class="ctx-head" data-act="toggle-next"><span><span style="color:' + PALETTE[idx % PALETTE.length] + '">★</span> [' + esc(s.name) + ']</span><span class="muted">' + s.chars + ' 字符 · ~' + s.tokensEst + ' tok</span></div><div class="ctx-body">' + esc(s.content) + '</div></div>').join('');
    if (persist) refreshAll();
  }

  // ---------------- live feed / SSE ----------------
  const EVT_COLOR = {
    message_in: BAND.popipa, message_out: BAND.pasupare, send: BAND.pasupare, turn_start: BAND.morfonica,
    turn_done: BAND.pasupare, consolidate_done: BAND.hhw, sticker_collected: BAND.hhw, task_review: BAND.hhw, episodes_swept: BAND.morfonica, selfcheck: BAND.ras, error: BAND.afterglow, warn: BAND.hhw,
  };
  function feedRowHtml(ev) {
    const c = EVT_COLOR[ev.type] || (String(ev.type || '').includes('error') ? BAND.afterglow : BAND.roselia);
    return '<div class="feed-item"><span class="time">' + esc(fmtClock(ev.tsMs)) + '</span><span class="tag" style="--c:' + c + '">' + esc(ev.type) + '</span><span>' + esc(ev.summary || JSON.stringify(ev.data || {})) + '</span></div>';
  }
  function appendFeed(evt) {
    const box = $('liveFeed');
    if (box.textContent.includes('等待实时事件')) box.innerHTML = '';
    box.insertAdjacentHTML('afterbegin', feedRowHtml(evt));
    while (box.children.length > 80) box.lastElementChild.remove();
  }
  function clearFeed() { $('liveFeed').innerHTML = '<div class="feed-item"><span class="muted">等待实时事件...</span></div>'; }
  function connectSse() {
    try {
      const es = new EventSource('/api/events?token=' + encodeURIComponent(token));
      es.onmessage = (e) => {
        try {
          const evt = JSON.parse(e.data);
          appendFeed(evt);
          if (evt.type === 'turn_done' || evt.type === 'message_in' || evt.type === 'task_review') refreshAll();
          if (evt.type === 'sticker_collected' && isTabActive('settings')) loadStickerGallery();
        } catch {}
      };
    } catch {}
  }
  function connectNtqqSse(direct) {
    try {
      const es = new EventSource((direct ? NTQQ_DIRECT : '') + '/api/ntqq/events?token=' + encodeURIComponent(token));
      es.addEventListener('status', (e) => { try { renderNtqq(JSON.parse(e.data)); } catch {} });
      es.addEventListener('log', () => { if (isTabActive('qqlogin')) ntqqRefresh(); });
      es.onerror = () => { es.close(); if (!direct) setTimeout(() => connectNtqqSse(true), 1200); };
    } catch {}
  }

  // ---------------- delegated actions ----------------
  document.addEventListener('click', async (e) => {
    const el = e.target.closest('[data-act]');
    if (!el) return;
    const act = el.dataset.act;
    if (act === 'ntqq') {
      if (el.dataset.confirm && !(await bdConfirm(el.dataset.confirm, '确认内核操作'))) return;
      ntqqAction(el.dataset.path);
    } else if (act === 'quick') ntqqQuickLogin(el.dataset.id);
    else if (act === 'grp') ntqqToggleGroup(el.dataset.id);
    else if (act === 'grp-speak') toggleGroupSpeak(el.dataset.id);
    else if (act === 'draft-speak') {
      const gid = String(el.dataset.id);
      draftSpeakGroups = el.checked ? [...new Set([...draftSpeakGroups, gid])] : draftSpeakGroups.filter((x) => x !== gid);
      renderSettingsSpeakCheckboxes();
    }
    else if (act === 'trace') openTrace(el.dataset.id);
    else if (act === 'trace-pane') showTracePane(el, el.dataset.pane);
    else if (act === 'toggle-next') { const n = el.nextElementSibling; if (n) n.style.display = n.style.display === 'none' ? 'block' : 'none'; }
    else if (act === 'forget') forgetFact(el.dataset.id);
    else if (act === 'aff') adjustAffinity(el.dataset.id, Number(el.dataset.delta));
    else if (act === 'slang-del') deleteSlangItem(el.dataset.term);
    else if (act === 'stk-del') deleteStickerItem(el.dataset.id);
    else if (act === 'stk-test') testStickerToOwner(el.dataset.id);
    else if (act === 'card-save') saveMemberCard(el.dataset.id, el.dataset.name);
    else if (act === 'persona-restore') restorePersona(el.dataset.name);
  });
  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape' && $('bdModal').classList.contains('show')) $('bdModalCancel').click();
  });

  // expose handlers used by inline attributes
  Object.assign(window, {
    switchTab, memSubTab, applySkin, cycleTheme, toggleUiMode, pokeCompanion, pokeAnon, applyPersonaPreset, setTalkPreset,
    refreshAll, runSelfCheckNow, sweepEpisodesNow, toggleGlobalMute, runConsolidate, clearFeed,
    ntqqGetQr, ntqqRefresh, ntqqRefreshGroups, setAllGroupsSpeak, renderSettingsSpeakCheckboxes, draftSelectAllSpeak,
    loadTraces, loadMemoryTab, saveCore, toggleAddFact, submitNewFact,
    saveAffinityForm, submitSlang, doRecall, updatePersonaMetrics, loadPersonaTab, savePersona, refreshCuaHealth,
    saveSettings, syncRange, syncTtsProviderUi, previewTtsAudio,
    loadStickerGallery, saveStickerTagInput, importStickersByPath, uploadStickerFiles, auditAndReloadStickers, testStickerToOwner,
    simPreview,
  });

  initTheme();
  initUiMode();
  refreshAll();
  ntqqRefresh();
  connectSse();
  connectNtqqSse(false);
  setInterval(() => { if (!document.hidden) refreshAll(true); }, 15000);
}

import { pxUri } from './pixel-art.mjs';
import { installCollections } from '../collections-ui.mjs';
import { installTaskCenter } from '../tasks-ui.mjs';

export function renderClientScript(bandColors) {
  const src = clientMain.toString();
  const body = src.slice(src.indexOf('{') + 1, src.lastIndexOf('}'));
  const modeIcons = { simple: pxUri('modeSimple'), pro: pxUri('modePro') };
  return `const BAND = ${JSON.stringify(bandColors)};\nconst PX_MODE_ICONS = ${JSON.stringify(modeIcons)};\n${installTaskCenter.toString()}\n${installCollections.toString()}\n${body}`;
}
