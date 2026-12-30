// Static HTML skeleton of the Starport Nights × BanG Dream! 16-Bit Pixel RPG Live Studio WebUI.
// Features Chihaya Anon (千早爱音) 8-frame pixel mascot & 1-click Simple/Detailed (简洁/详细) mode switch.

import { BAND_COLORS as B, SKIN_CATALOG, TAB_BANDS as T } from './theme.mjs';
import { pxUri } from './pixel-art.mjs';

function pxImg(key, cls = 'px-ico', idAttr = '') {
  return `<img${idAttr ? ` id="${idAttr}"` : ''} class="${cls}" src="${pxUri(key)}" alt="" aria-hidden="true" />`;
}

function dualLabel(simpleText, proText) {
  return `<span class="lbl-simple">${simpleText}</span><span class="lbl-pro">${proText}</span>`;
}

function navBtn(tab, iconKey, simpleLabel, proLabel, active = false, proOnly = false) {
  const cls = `nav-btn${active ? ' active' : ''}${proOnly ? ' pro-only' : ''}`;
  const labelHtml = simpleLabel === proLabel ? `<span>${proLabel}</span>` : dualLabel(simpleLabel, proLabel);
  return `<button class="${cls}" data-tab="${tab}" style="--band:${T[tab]}" onclick="switchTab('${tab}')">${pxImg(iconKey)}${labelHtml}</button>`;
}

function kpi(id, simpleLabel, proLabel, band, proOnly = false) {
  const cls = `kpi${proOnly ? ' pro-only' : ''}`;
  const lbl = simpleLabel === proLabel ? proLabel : dualLabel(simpleLabel, proLabel);
  return `<div class="${cls}" style="--band:${band}"><div class="v" id="${id}">-</div><div class="l">${lbl}</div><div class="mini-gauge"></div></div>`;
}

function sw(id, label, extra = '', wrapCls = '') {
  return `<label class="switch${wrapCls ? ' ' + wrapCls : ''}"><input type="checkbox" id="${id}" ${extra}/> <span>${label}</span></label>`;
}

function range(id, label, min, max, step) {
  return `<div style="flex:1;min-width:200px"><label class="muted">${label}</label>`
    + `<div class="range-row mt8"><input id="${id}" type="range" min="${min}" max="${max}" step="${step}" value="${min}" oninput="syncRange('${id}')" /><output id="${id}Out">-</output></div></div>`;
}

export function renderBody(safeDefault) {
  return `
<div class="shell">
  <aside class="sidebar">
    <div class="brand">
      <div class="brand-top">
        <div class="logo"><div class="logo-star"></div></div>
        <div style="min-width:0">
          <div class="brand-title">ANTIGRAVITY <span class="bang">QQ</span></div>
          <div class="brand-sub">Starport × MyGO Studio</div>
        </div>
      </div>
      <div class="brand-meta">
        <span class="brand-sub">★ KIRA-KIRA STAGE</span>
        <span class="lv-plate" title="LIVE LV.999"></span>
      </div>
    </div>
    <div class="penlights" aria-hidden="true">
      <i style="--c:${B.popipa}"></i><i style="--c:${B.hhw}"></i><i style="--c:${B.pasupare}"></i><i style="--c:${B.morfonica}"></i><i style="--c:${B.roselia}"></i>
    </div>
    ${navBtn('overview', 'overview', '运行总览', '总览与实时事件', true)}
    ${navBtn('qqlogin', 'qqlogin', 'QQ 扫码与群开关', 'QQ 账号与登录')}
    ${navBtn('traces', 'traces', '思考过程与上下文', '思考过程与上下文', false, true)}
    ${navBtn('memory', 'memory', '记忆与好感度', '四层记忆管理')}
    ${navBtn('persona', 'persona', '人设与性格', '人格设定工作室')}
    ${navBtn('settings', 'settings', '常用设置', 'QQ 与系统配置')}
    ${navBtn('simulator', 'simulator', '上下文沙盒调试', '上下文沙盒调试', false, true)}

    <div class="side-footer">
      <div class="mascot-stage" onclick="pokeAnon()" title="千早爱音 (Chihaya Anon) · 点击互动 ♪">
        <div class="mascot-caption">
          <span class="anon-plate"></span>
          <b>千早爱音 · Gt.</b>
          <span>MyGO!!!!! · 点我互动</span>
        </div>
        <div class="chibi-sprite" aria-hidden="true"></div>
      </div>
      <div class="pill"><span class="dot" id="dotQq"></span><span id="lblQq">QQ 检测中...</span></div>
      <div class="pill"><span class="dot" id="dotOneBot"></span><span id="lblOneBot">连接检查中...</span></div>
      <div class="pill pro-only"><span class="dot ok" id="dotModel"></span><span id="lblModel">gemini-helium-low</span></div>
      <div class="pill pro-only"><span class="dot ok"></span><span id="lblTransport">mode: auto</span></div>
    </div>
  </aside>

  <main class="main">
    <div class="stage-strip" aria-hidden="true"></div>
    <header class="topbar">
      <div class="topbar-left">
        <span class="muted" style="font-family:var(--pixel-font);font-weight:800">${dualLabel('当前会话', 'SESSION')}</span>
        <input id="chatKey" list="knownChats" value="${safeDefault}" style="width:200px;font-family:var(--pixel-font)" onchange="refreshAll()" />
        <datalist id="knownChats"></datalist>
        <button class="btn sec" onclick="refreshAll()">${pxImg('refresh', 'px-ico sm')} 刷新</button>
        <button class="btn sec" onclick="runSelfCheckNow()">${pxImg('shield', 'px-ico sm')} ${dualLabel('体检修复', '一键自检')}</button>
        <button class="btn sec" title="一键归档收起左侧边栏已完成或闲置的 QQ 后台会话（完整保留记忆与思考记录）" onclick="sweepEpisodesNow()">${pxImg('star', 'px-ico sm')} ${dualLabel('清理对话', '归档会话')}</button>
        <button class="btn sec" id="btnMute" onclick="toggleGlobalMute()">${pxImg('mute', 'px-ico sm')} 静音 30 分钟</button>
      </div>
      <div class="row">
        <button class="btn mode-btn" id="btnUiMode" title="一键切换简洁模式（适合日常使用）与详细模式（完整开发者参数与调试）" onclick="toggleUiMode()">${pxImg('modeSimple', 'px-ico sm', 'icoUiMode')} <span id="lblUiMode">简洁模式</span></button>
        <button class="btn sec pro-only" onclick="runConsolidate()">${pxImg('moon', 'px-ico sm')} 睡眠整理记忆</button>
        <select id="skinSelect" class="skin-select" title="切换界面主题皮肤" onchange="applySkin(this.value)">
          ${SKIN_CATALOG.map((s) => `<option value="${s.id}">🎨 ${s.label}</option>`).join('')}
        </select>
        <button class="btn" onclick="switchTab('persona')">${pxImg('pen', 'px-ico sm')} ${dualLabel('修改人设', '编辑人格')}</button>
      </div>
    </header>

    <div class="content">
      <!-- TAB: OVERVIEW -->
      <section class="tab active" id="tab-overview" style="--band:${T.overview}">
        <div class="page-title"><h2>${pxImg('overview')} ${dualLabel('运行总览与最近聊天', '总览与实时事件')}</h2><span class="sub">STAGE MONITOR · LV.999</span></div>

        <div class="card pink-frame simple-only" style="--band:${B.popipa}">
          <h3>
            <span>新手三步轻松上手（当前为「简洁模式」，右上角可随时一键切换「详细模式」）</span>
            <span class="row">
              <button class="btn sm" onclick="switchTab('qqlogin')">${pxImg('qqlogin', 'px-ico sm')} 去扫码 / 选群</button>
              <button class="btn sec sm" onclick="switchTab('settings')">${pxImg('settings', 'px-ico sm')} 设管理员与说话频率</button>
            </span>
          </h3>
          <div class="guide-grid">
            <div class="guide-step" style="--c:${B.popipa}">
              <b>① 手机 QQ 扫码上线</b>
              <div class="muted">在左侧「QQ 扫码与群开关」用手机扫一扫登录你的机器人小号。</div>
            </div>
            <div class="guide-step" style="--c:${B.pasupare}">
              <b>② 勾选要聊天的 QQ 群</b>
              <div class="muted">登录后右侧会自动列出已加的群，点一下「+ 加入白名单」即可在该群生效。</div>
            </div>
            <div class="guide-step" style="--c:${B.mygo}">
              <b>③ 改性格 &amp; 开始聊天</b>
              <div class="muted">在「人设与性格」用大白话写她的性格，群里 @她 或私聊发文字/图片/语音都能回 ♪</div>
            </div>
          </div>
        </div>

        <div class="kpi-grid">
          ${kpi('kTurns', '累计回复次数', '累计模型回合', B.popipa)}
          ${kpi('kAvgTok', '平均新增输入 Token', '平均新增输入 Token', B.hhw, true)}
          ${kpi('kCachePct', '前缀缓存命中率', '前缀缓存命中率', B.pasupare, true)}
          ${kpi('kMsgs', '归档消息 / 待整理', '归档消息 / 待整理', B.morfonica, true)}
          ${kpi('kFacts', '记住的长期记忆', '有效事实 / 历史替代', B.roselia)}
          ${kpi('kMembers', '认识的群友数', '群友画像 / 已见成员', B.afterglow)}
        </div>

        <div class="card" style="--band:${B.hhw}">
          <h3>
            <span>${dualLabel('白名单群聊 · 发言选择开关（即使群聊在白名单，也需勾选才会在群里说话）', '白名单群聊双层发言控制 (allow.groups 旁听归档 / allow.speakGroups 勾选允许发言)')}</span>
            <span class="row">
              <button class="btn sec sm" onclick="setAllGroupsSpeak(true)">全选发言</button>
              <button class="btn sec sm" onclick="setAllGroupsSpeak(false)">全部仅旁听(禁言)</button>
              <button class="btn sec sm" onclick="switchTab('qqlogin')">管理白名单群</button>
            </span>
          </h3>
          <div id="overviewSpeakBox"><div class="muted">正在读取白名单群聊发言状态...</div></div>
        </div>

        <div class="card" style="--band:${B.pasupare}">
          <h3>
            <span>${dualLabel('机器人健康状态（每分钟自动巡检，掉线自动尝试恢复）', '全链路主动自检与自动自愈 (每 60 秒巡检 · 0 Token)')}</span>
            <button class="btn peri sm" onclick="runSelfCheckNow()">${pxImg('shield', 'px-ico sm')} ${dualLabel('立即体检并修复', '立即自检并自动修复')}</button>
          </h3>
          <div id="selfCheckBox"><div class="muted">正在执行首次全链路巡检...</div></div>
        </div>

        <div class="grid2">
          <div class="card pink-frame" style="--band:${B.popipa}">
            <h3><span>${dualLabel('最近消息与回复动态', '实时事件流 (SSE Live Feed)')}</span><button class="btn sec sm" onclick="clearFeed()">清空</button></h3>
            <div id="liveFeed" class="feed"><div class="feed-item"><span class="muted">等待实时事件...</span></div></div>
          </div>
          <div class="card pro-only" style="--band:${B.morfonica}">
            <h3><span>连接与运行态诊断 (/api/status)</span></h3>
            <div class="diag-chips" id="diagChips"></div>
            <details class="raw"><summary>▶ 展开原始 JSON 运行快照</summary><pre class="code" id="statusJson" style="max-height:300px">加载中...</pre></details>
          </div>
        </div>
      </section>

      <!-- TAB: QQ LOGIN -->
      <section class="tab" id="tab-qqlogin" style="--band:${T.qqlogin}">
        <div class="page-title"><h2>${pxImg('qqlogin')} ${dualLabel('QQ 扫码登录与群聊开关', 'QQ 账号与登录')}</h2><span class="sub">BACKSTAGE PASS</span></div>
        <div class="grid2">
          <div class="card pink-frame" style="text-align:center;--band:${B.popipa}">
            <h3><span>${dualLabel('手机 QQ 扫码登录', '自研无头 NTQQ 扫码登录')}</span><span class="tag teal" id="ntqqStateTag">检测中...</span></h3>
            <div class="muted" id="ntqqStateText">用手机 QQ 扫码即可上线 · 直连本机官方 QQNT 内核 (win-ntqq)</div>
            <div class="qr-stage" id="ntqqQrFrame"><div class="muted" style="color:#4A3A5E;padding:12px;font-weight:700">点击下方「获取 / 刷新二维码」即可生成登录码</div></div>
            <div class="muted" id="ntqqQrMeta" style="min-height:18px"></div>
            <div class="row" style="justify-content:center;margin-top:12px">
              <button class="btn" onclick="ntqqGetQr()">${pxImg('refresh', 'px-ico sm')} 获取 / 刷新二维码</button>
              <button class="btn sec" data-act="ntqq" data-path="/api/ntqq/restart">${dualLabel('重新连接', '重启内核')}</button>
              <button class="btn danger pro-only" data-act="ntqq" data-path="/api/ntqq/stop" data-confirm="确定要停止无头 QQ 内核吗？机器人将暂停收发消息。">停止内核</button>
              <button class="btn danger" data-act="ntqq" data-path="/api/ntqq/logout" data-confirm="确定退出当前 QQ 并清除登录态吗？之后需要重新扫码。">${dualLabel('退出换号', '退出登录')}</button>
            </div>
            <div id="ntqqQuickList" class="row" style="justify-content:center;margin-top:14px"></div>
          </div>

          <div class="card" style="--band:${B.hhw}">
            <h3><span>${dualLabel('已加入的 QQ 群（先加白名单，再勾选「允许说话」才在群里发言）', '运行态 & 已加入群双层白名单/发言开关')}</span><span class="row"><button class="btn sec sm" onclick="setAllGroupsSpeak(true)">全选发言</button><button class="btn sec sm" onclick="setAllGroupsSpeak(false)">全部禁言</button><button class="btn sec sm" onclick="ntqqRefreshGroups()">刷新群列表</button><button class="btn sec sm pro-only" onclick="ntqqRefresh()">刷新状态</button></span></h3>
            <div id="ntqqProfileBox" class="diag-chips pro-only">尚未登录</div>
            <div class="speak-box" style="margin-top:0;margin-bottom:10px">
              <div class="muted" style="font-weight:800;margin-bottom:6px;color:var(--primary)">白名单群聊 · 发言勾选区（未勾选的群仅静默旁听，不在群里说话）：</div>
              <div id="ntqqWhitelistSpeakBox"><div class="muted">正在读取白名单群...</div></div>
            </div>
            <div id="ntqqGroupsBox" style="max-height:320px;overflow:auto;margin-bottom:12px">
              <div class="muted">扫码上线后自动拉取已加入 QQ 群列表，可一键开启群白名单。</div>
            </div>
            <h3 class="t pro-only" style="margin-top:12px">NTQQ 内核实时日志</h3>
            <pre class="code pro-only" id="ntqqLogsBox" style="max-height:200px">等待日志...</pre>
          </div>
        </div>
      </section>

      <!-- TAB: TRACES (Pro Only) -->
      <section class="tab" id="tab-traces" style="--band:${T.traces}">
        <div class="page-title"><h2>${pxImg('traces')} 思考过程与上下文</h2><span class="sub">BACKSTAGE TRACES</span></div>
        <div class="row" style="margin-bottom:12px">
          <select id="traceKindFilter" style="width:185px" onchange="loadTraces()">
            <option value="">全部回合 (聊天+整理)</option>
            <option value="reply">仅群聊回复回合</option>
            <option value="consolidate">仅睡眠记忆整理</option>
          </select>
          ${sw('traceAllChats', '显示全部会话', 'checked onchange="loadTraces()"')}
          <button class="btn sec" onclick="loadTraces()">${pxImg('refresh', 'px-ico sm')} 刷新轨迹</button>
          <span class="muted">展示每轮真实发送给模型的上下文分区、思考过程 (CoT) 与工具调用链。</span>
        </div>
        <div class="trace-layout">
          <div class="trace-list" id="traceList"><div class="trace-item muted">暂无回合记录</div></div>
          <div class="card" style="margin:0;overflow:auto;max-height:calc(100vh - 175px);--band:${B.roselia}" id="traceDetail">
            <div class="muted">在左侧点击任意一次回合，即可查看完整「思考过程」、「发送上下文」和「Token 构成」。</div>
          </div>
        </div>
      </section>

      <!-- TAB: MEMORY -->
      <section class="tab" id="tab-memory" style="--band:${T.memory}">
        <div class="page-title"><h2>${pxImg('memory')} ${dualLabel('记忆与群友好感度', '四层记忆管理')}</h2><span class="sub">MEMORY CARTRIDGE</span></div>
        <div class="subtabs" id="memSubtabs" style="--band:${T.memory}">
          <button class="subtab active" data-mem="core" onclick="memSubTab('core')">★ ${dualLabel('群印象笔记', '核心记忆')}</button>
          <button class="subtab" data-mem="facts" onclick="memSubTab('facts')">◆ ${dualLabel('记住的事', '双时态事实')}</button>
          <button class="subtab" data-mem="members" onclick="memSubTab('members')">♪ ${dualLabel('认识的群友', '群友画像')}</button>
          <button class="subtab" data-mem="affinity" onclick="memSubTab('affinity')">♥ 好感度</button>
          <button class="subtab" data-mem="slang" onclick="memSubTab('slang')">◈ 群黑话</button>
          <button class="subtab pro-only" data-mem="recall" onclick="memSubTab('recall')">▶ 召回调试</button>
        </div>

        <div class="mem-pane active" id="mem-core">
          <div class="muted simple-only" style="margin-bottom:10px">提示：机器人平时会自动记住聊天内容；你也可以在这里直接用中文写下希望她一直记住的群背景或近期备忘。</div>
          <div class="grid2">
            <div class="card" style="--band:${B.pasupare}">
              <h3><span>${dualLabel('长期群背景印象（希望她一直记住的群设定）', 'Tier 1A · group_core (群核心记忆 · 硬上限)')}</span></h3>
              <div class="muted" id="groupCoreCap" style="font-family:var(--pixel-font)">0 / 1200 字符</div>
              <div class="bar"><div id="groupCoreBar" style="width:0%"></div></div>
              <textarea id="groupCoreInput" style="min-height:160px" placeholder="例如：这是一个乐队与日常闲聊群，大家平时喜欢聊动画、吉他和周末约饭..."></textarea>
              <div class="row mt8"><button class="btn" onclick="saveCore('group_core')">${dualLabel('保存群背景印象', '保存 group_core')}</button></div>
            </div>
            <div class="card" style="--band:${B.morfonica}">
              <h3><span>${dualLabel('近期小备忘（临时记事，随时更新）', 'Tier 1B · working_notes (短期工作备忘)')}</span></h3>
              <div class="muted" id="notesCap" style="font-family:var(--pixel-font)">0 / 500 字符</div>
              <div class="bar"><div id="notesBar" style="width:0%"></div></div>
              <textarea id="notesInput" style="min-height:160px" placeholder="例如：本周六晚上大家约好一起看新番直播..."></textarea>
              <div class="row mt8"><button class="btn peri" onclick="saveCore('working_notes')">${dualLabel('保存近期备忘', '保存 working_notes')}</button></div>
            </div>
          </div>
        </div>

        <div class="mem-pane" id="mem-facts">
          <div class="card" style="--band:${B.roselia}">
            <h3>
              <span>${dualLabel('机器人记住的事情（写错了可点右侧「遗忘」删掉）', 'Tier 2 · 双时态原子事实库 (Mem0 + Graphiti)')}</span>
              <span class="row">${sw('showHistFacts', '显示已替代历史', 'checked onchange="loadMemoryTab()"', 'pro-only')}<button class="btn sec sm" onclick="toggleAddFact()">+ ${dualLabel('添加一条记忆', '手动新增事实')}</button></span>
            </h3>
            <div id="addFactBox" class="inline-form" style="display:none">
              <div class="row pro-only" style="margin-bottom:8px">
                <input id="newFactEntity" placeholder="entity_id (如 user:12345 或 group:123456789)" style="flex:1;min-width:200px" />
                <select id="newFactKind" style="width:140px">
                  <option value="fact">fact</option><option value="preference">preference</option><option value="event">event</option>
                  <option value="impression">impression</option><option value="relationship">relationship</option><option value="episode">episode</option>
                </select>
                <input id="newFactSalience" type="number" step="0.1" min="0.1" max="1" value="0.8" style="width:90px" title="权重 salience" />
                <input id="newFactSupersede" placeholder="可选: 替代旧事实 ID" style="width:170px" />
              </div>
              <div class="row">
                <input id="newFactContent" placeholder="写下一句想让机器人记住的事（例如：阿伟最喜欢吃香菜火锅）..." style="flex:1" />
                <button class="btn" onclick="submitNewFact()">${dualLabel('添加记忆', '写入事实')}</button>
              </div>
            </div>
            <div id="factsContainer" style="max-height:520px;overflow:auto"></div>
          </div>
        </div>

        <div class="mem-pane" id="mem-members">
          <div class="card" style="--band:${B.morfonica}">
            <h3><span>${dualLabel('认识的群友印象卡（记录每位群友的特点与称呼）', '群友画像卡 (仅对当前活跃发言者按需注入，节省 Token)')}</span></h3>
            <div id="membersGrid" class="grid2"></div>
          </div>
        </div>

        <div class="mem-pane" id="mem-affinity">
          <div class="card pink-frame" style="--band:${B.popipa}">
            <h3><span>好感度与关系状态 (0 ~ 100)</span><span class="muted">聊天时会自动变化，也可点 -5 / +5 手动调整</span></h3>
            <div class="inline-form row">
              <input id="affUserId" placeholder="群友 QQ 号" style="width:130px" />
              <input id="affDisplayName" placeholder="昵称(可选)" style="width:120px" />
              <input id="affRelation" placeholder="关系(如挚友/损友)" style="width:160px" />
              <input id="affMood" placeholder="心情(如开心)" style="width:130px" />
              <input id="affScore" type="number" min="0" max="100" placeholder="好感分" style="width:90px" />
              <button class="btn" onclick="saveAffinityForm()">保存设定</button>
            </div>
            <div id="affinityGrid" class="grid2"></div>
          </div>
        </div>

        <div class="mem-pane" id="mem-slang">
          <div class="card" style="--band:${B.hhw}">
            <h3><span>群黑话与圈内梗词典 (Group Slang)</span><span class="muted">${dualLabel('教她听懂群里的专属简称和内部梗', '按文本命中自动按需注入，不占用常驻 Token')}</span></h3>
            <div class="inline-form row">
              <input id="slangTerm" placeholder="黑话 / 简称（如：开黑、GO一把）" style="width:220px" />
              <input id="slangMeaning" placeholder="代表什么意思..." style="flex:1;min-width:200px" />
              <button class="btn" onclick="submitSlang()">+ 新增黑话</button>
            </div>
            <div id="slangContainer" class="grid2"></div>
          </div>
        </div>

        <div class="mem-pane" id="mem-recall">
          <div class="card" style="--band:${B.ras}">
            <h3><span>混合认知召回调试 (CJK FTS5 + 语义向量 + 时间衰减)</span></h3>
            <div class="row">
              <input id="recallQ" placeholder="输入中文关键词或问题（如：火锅、电子工程、猫、某位群友）" style="flex:1;min-width:240px" />
              ${sw('recallRaw', '含原始聊天', 'checked')}
              ${sw('recallHist', '含历史替代')}
              <button class="btn peri" onclick="doRecall()">立即召回</button>
            </div>
            <pre class="code mt12" id="recallResult" style="max-height:420px">输入查询词测试混合召回...</pre>
          </div>
        </div>
      </section>

      <!-- TAB: PERSONA -->
      <section class="tab" id="tab-persona" style="--band:${T.persona}">
        <div class="page-title"><h2>${pxImg('persona')} ${dualLabel('人设与说话性格', '人格设定工作室')}</h2><span class="sub">CHARACTER SHEET</span></div>
        <div class="preset-bar simple-only" style="margin-top:0;margin-bottom:14px">
          <span class="muted" style="font-weight:800">不知道怎么写？一键套用性格模板再改改名字即可：</span>
          <button class="btn sec sm" onclick="applyPersonaPreset('anon')">♪ 元气女高吉他手 (爱音风)</button>
          <button class="btn sec sm" onclick="applyPersonaPreset('warm')">★ 温柔日常群友</button>
          <button class="btn sec sm" onclick="applyPersonaPreset('witty')">◈ 傲娇吐槽役</button>
        </div>
        <div class="grid2 persona-grid" style="grid-template-columns:2fr 1fr">
          <div class="card pink-frame" style="--band:${B.afterglow}">
            <h3><span>${dualLabel('机器人性格与背景描述（直接写中文大白话，保存立即生效）', '人格设定编辑器 (persona.md · 保存即热生效)')}</span><span class="tag pink pro-only" id="personaMetrics">0 字符 · ~0 tokens</span></h3>
            <textarea id="personaEditor" style="min-height:460px" oninput="updatePersonaMetrics()"></textarea>
            <div class="row mt12">
              <button class="btn" onclick="savePersona()">${dualLabel('保存人设（下一句立即生效）', '保存并热加载人格')}</button>
              <button class="btn sec" onclick="loadPersonaTab()">重新读取磁盘</button>
              <span class="muted">${dualLabel('已自动为你备份每次修改历史（切到「详细模式」可随时回滚旧版）。', '每次保存都会自动备份历史版本，支持一键回滚；注释块不会消耗 Token。')}</span>
            </div>
          </div>
          <div class="card pro-only" style="--band:${B.mujica}">
            <h3><span>历史版本备份 (一键回滚)</span></h3>
            <div id="personaHistoryList" style="max-height:520px;overflow:auto"></div>
          </div>
        </div>
      </section>

      <!-- TAB: SETTINGS -->
      <section class="tab" id="tab-settings" style="--band:${T.settings}">
        <div class="page-title"><h2>${pxImg('settings')} ${dualLabel('常用设置（皮肤、管理员、群名单与说话频率）', 'QQ 与系统配置')}</h2><span class="sub">MIXING CONSOLE</span></div>
        <div class="card" style="--band:${B.mujica}">
          <h3><span>🎨 界面视觉皮肤切换（4 大独立 UI 风格：圆角毛玻璃 / 二次元手账 / 赛博终端 / 像素舞台）</span></h3>
          <div class="skin-bar" id="skinSwatchBar">
            ${SKIN_CATALOG.map((s) => `<button type="button" class="skin-pill" data-skin-id="${s.id}" onclick="applySkin('${s.id}')" style="flex-direction:column;align-items:flex-start;gap:3px;padding:8px 13px"><span class="row" style="gap:7px"><span class="skin-dot" style="background:${s.swatch}"></span><strong>${s.label}</strong></span><span class="muted" style="font-size:11px">${s.summary}</span></button>`).join('')}
          </div>
        </div>
        <div class="card pro-only" style="--band:${B.morfonica}">
          <h3><span>原生 NTQQ 协议引擎 &amp; 桌面操控 (Computer Use) 实时自检</span><button class="btn sec sm" onclick="refreshCuaHealth()">${pxImg('refresh', 'px-ico sm')} 重新自检</button></h3>
          <div class="grid2">
            <div>
              <div class="row">
                <div style="flex:1;min-width:220px">
                  <label class="muted">自研反向 WS 传输模式</label>
                  <select id="cfgTransport" class="mt8">
                    <option value="reverse-ws">reverse-ws（推荐 · 内置自研无头 NTQQ 引擎）</option>
                    <option value="auto">auto（默认 · 自动启用自研反向 WS 直连）</option>
                    <option value="forward-ws">forward-ws（外部正向 WS+HTTP 兼容模式）</option>
                    <option value="both">both（同时启用）</option>
                  </select>
                </div>
                <div style="width:120px"><label class="muted">反向 WS 端口</label><input id="cfgReverseWsPort" type="number" min="1024" max="65535" class="mt8" /></div>
              </div>
              <div class="mt12"><label class="muted">反向 WS 路径</label><input id="cfgReverseWsPath" class="mt8" placeholder="/onebot/v11/ws" /></div>
              <div class="row mt12">
                <button class="btn sec" onclick="switchTab('qqlogin')">${pxImg('qqlogin', 'px-ico sm')} 前往「QQ 扫码登录」面板</button>
                <button class="btn sec" data-act="ntqq" data-path="/api/ntqq/restart">重启 NTQQ 内核</button>
              </div>
            </div>
            <div>
              <div class="muted" style="margin-bottom:8px;font-weight:800">桌面操控权限 &amp; 息屏防休眠状态</div>
              <div class="row">
                <span class="tag" id="tagCuaAx">辅助功能: 检测中...</span>
                <span class="tag" id="tagCuaScreen">录屏权限: 检测中...</span>
                <span class="tag" id="tagKeepAwake">防息屏保活: 未启用</span>
                <span class="tag" id="tagScreenLock">锁屏状态: 未知</span>
              </div>
              <div class="muted mt12" id="cuaHealthHint" style="line-height:1.65">内置原生 NTQQ 引擎直连本机反向 WS，无需第三方签名服或 Docker。开启防息屏保活后，物理屏幕亮度调至 0 也可保持会话活跃以执行桌面操控。</div>
            </div>
          </div>
        </div>

        <div class="grid2">
          <div class="card pink-frame" style="--band:${B.popipa}">
            <h3><span>${dualLabel('基础资料、群白名单与黑名单', 'QQ 白名单、称呼与安全限流')}</span></h3>
            <div class="row">
              <div style="flex:1;min-width:160px"><label class="muted">${dualLabel('主人 / 管理员 QQ 号', '管理员 QQ (ownerQQ)')}</label><input id="cfgOwnerQQ" class="mt8" placeholder="填你自己的 QQ 号，随时可私聊她" /></div>
              <div style="flex:1;min-width:160px"><label class="muted">${dualLabel('机器人的名字（被叫名字会触发回复）', '机器人称呼关键词（逗号分隔）')}</label><input id="cfgBotNames" class="mt8" placeholder="例如: 爱音, 爱音酱（逗号隔开）" /></div>
            </div>
            <label class="muted mt12" style="display:block">${dualLabel('白名单 QQ 群号（多个群用逗号隔开；加进白名单后还需在下方勾选才会说话）', '允许群白名单 allow.groups（英文逗号分隔，留空拒绝所有群）')}</label>
            <input id="cfgAllowGroups" class="mt8" placeholder="例如: 123456789, 987654321" oninput="renderSettingsSpeakCheckboxes()" />
            <div class="speak-box">
              <div class="speak-head">
                <span style="font-weight:800;font-size:12px;color:var(--primary)">白名单群聊发言勾选（勾选才允许在群里说话，未勾选仅静默旁听）：</span>
                <span class="row">
                  <button type="button" class="btn sec sm" onclick="draftSelectAllSpeak(true)">全选</button>
                  <button type="button" class="btn sec sm" onclick="draftSelectAllSpeak(false)">全不选</button>
                </span>
              </div>
              <div id="cfgSpeakGroupsBox" class="speak-grid"><span class="muted">先填写白名单群号后在此勾选允许说话的群</span></div>
            </div>
            <label class="muted mt12" style="display:block">${dualLabel('允许私聊的好友 QQ 号（留空则只有管理员能私聊）', '允许私聊白名单（英文逗号分隔）')}</label>
            <input id="cfgAllowPrivate" class="mt8" placeholder="留空则仅允许管理员私聊" />
            <label class="muted mt12" style="display:block">${dualLabel('不理睬的群友黑名单（填不想让她搭理的 QQ 号）', '群友黑名单（不回复指定 QQ 号消息，即使群内 @ 也不理会）')}</label>
            <input id="cfgDenyUsers" class="mt8" placeholder="例如: 111111111, 222222222" />
            <div class="row mt12 pro-only">
              <div style="flex:1;min-width:140px"><label class="muted">每小时最大唤醒次数</label><input id="cfgMaxWakesHr" type="number" min="1" max="1000" class="mt8" /></div>
              <div style="flex:1;min-width:140px"><label class="muted">每分钟最大发送条数</label><input id="cfgMaxSendsMin" type="number" min="1" max="120" class="mt8" /></div>
            </div>
            <div class="preset-bar">
              <span class="muted" style="font-weight:800">群里说话频率一键预设：</span>
              <button type="button" class="btn sec sm" onclick="setTalkPreset('quiet')">安静高冷 (仅被@才回)</button>
              <button type="button" class="btn sec sm" onclick="setTalkPreset('balanced')">自然适中 (推荐)</button>
              <button type="button" class="btn sec sm" onclick="setTalkPreset('lively')">元气话痨 (爱接话)</button>
            </div>
            <div class="row mt12">
              ${range('cfgActiveProb', '大家聊嗨时的接话积极度 (0~1)', 0, 1, 0.05)}
              ${range('cfgAmbientProb', '平时随便插话概率 (0 = 仅被叫才回)', 0, 1, 0.05)}
            </div>
            <div class="row mt12">
              ${sw('cfgPersonaDriven', '按人设性格自动调节群内活跃度')}
              ${sw('cfgProactive', '群里冷场较久时允许主动找话题')}
            </div>
          </div>

          <div class="card" style="--band:${B.roselia}">
            <h3><span>${dualLabel('回复速度与实用能力开关', '模型与思考强度')}</span></h3>
            <label class="muted">${dualLabel('回复模型档位（日常推荐默认第一项，速度最快）', '聊天主模型 (推荐 gemini-helium-low：极速回复 · 也可按需调高思考强度)')}</label>
            <select id="cfgChatModel" class="mt8">
              <option value="gemini-helium-low">极速秒回 · gemini-helium-low（推荐日常群聊）</option>
              <option value="gemini-helium-medium">均衡思考 · gemini-helium-medium（兼顾速度与细腻度）</option>
              <option value="gemini-helium-high">深度思考 · gemini-helium-high（更聪明、回复稍慢）</option>
              <option value="gemini-helium-xhigh">极限推理 · gemini-helium-xhigh（耗时与配额更高）</option>
              <option value="gemini-4-carbon-high">gemini-4-carbon-high</option>
              <option value="gemini-4-neon-high">gemini-4-neon-high</option>
              <option value="flash">flash（轻量别名）</option>
            </select>
            <div class="pro-only">
              <label class="muted mt12" style="display:block">睡眠记忆整理模型 (推荐 gemini-helium-medium：提炼精准且省配额)</label>
              <select id="cfgConsModel" class="mt8">
                <option value="gemini-helium-medium">gemini-helium-medium（推荐 · 精准低幻觉）</option>
                <option value="gemini-helium-high">gemini-helium-high（最高准确度）</option>
                <option value="gemini-helium-low">gemini-helium-low（轻量省配额）</option>
                <option value="flash_lite">flash_lite（超低成本）</option>
              </select>
              <div class="mt12" style="max-width:220px"><label class="muted">单 Episode 最大复用轮数</label><input id="cfgMaxEpTurns" type="number" min="1" max="20" class="mt8" /></div>
            </div>
            <div class="mt12" style="display:flex;flex-direction:column;gap:4px">
              ${sw('cfgAllowWebSearch', '允许上网查资料（问新闻、百科、天气时可联网搜索）')}
              ${sw('cfgAllowBrowser', '允许打开群友发的网页链接看内容')}
              ${sw('cfgKeepDisplayAwake', '挂机防休眠（防止电脑自动睡眠锁屏导致机器人断线）')}
              ${sw('cfgArchiveRetiredEpisodes', '聊完后自动归档收起后台会话（保持左侧对话列表干净清爽）')}
              ${sw('cfgAllowComputerUse', '允许桌面无障碍操控 (Computer Use · 高级管理员功能)', '', 'pro-only')}
              ${sw('cfgCuaOwnerGroupAt', '允许管理员群内 @机器人 触发桌面操控', '', 'pro-only')}
            </div>
            <div class="muted mt8 pro-only">桌面操控仅对管理员私聊（及可选群内管理员 @机器人）生效（Windows 原生基于 WinCuaHelper.exe UIAutomation，免额外配置）。</div>
            <div class="muted mt12 simple-only" style="line-height:1.65">提示：机器人已原生支持「看群聊图片/表情包」、「听 QQ 语音条 / MP3」与「发 QQ 语音条」♪</div>
          </div>
        </div>

        <div class="card pink-frame" style="--band:${B.pasupare}">
          <h3>
            <span>${dualLabel('QQ 语音条发送与少女音色（对她说「发个语音 / 说句话听听」即可触发）', 'TTS 原生 QQ 语音条引擎 (微软神经网络少女音 + GPT-SoVITS 爱音原声克隆接口)')}</span>
            <span>${sw('cfgTtsEnabled', '启用发送 QQ 语音条')}</span>
          </h3>
          <div class="grid2">
            <div>
              <div class="row">
                <div style="flex:1;min-width:210px">
                  <label class="muted">什么时候发语音条</label>
                  <select id="cfgTtsTrigger" class="mt8">
                    <option value="on-demand">仅按需触发（说「发个语音 / 说句话听听 / 唱一句」才发）</option>
                    <option value="auto">智能混合（被要求必发 + 平时短句也可发语音）</option>
                  </select>
                </div>
                <div style="flex:1;min-width:210px">
                  <label class="muted">语音合成引擎</label>
                  <select id="cfgTtsProvider" class="mt8" onchange="syncTtsProviderUi()">
                    <option value="edge-neural">内置微软神经网络少女音（免配置开箱即用）</option>
                    <option value="gpt-sovits">GPT-SoVITS 原声克隆（接入千早爱音语音模型）</option>
                    <option value="windows-sapi">本地系统离线语音 (Windows SAPI)</option>
                  </select>
                </div>
              </div>
              <div id="boxTtsEdge" class="mt12">
                <label class="muted">微软少女音色选择</label>
                <select id="cfgTtsEdgeVoice" class="mt8">
                  <option value="zh-CN-XiaoyiNeural">晓伊 · 元气活泼少女音（推荐 · 高中女生感）</option>
                  <option value="zh-CN-XiaoxiaoNeural">晓晓 · 清亮自然少女音</option>
                  <option value="zh-CN-XiaoshuangNeural">晓双 · 灵动甜美萌系音</option>
                  <option value="ja-JP-NanamiNeural">七海 · 日系动漫少女音（适合日语台词）</option>
                </select>
                <div class="row mt12 pro-only">
                  <div style="flex:1"><label class="muted">语速微调 (如 +4%)</label><input id="cfgTtsRate" class="mt8" placeholder="+4%" /></div>
                  <div style="flex:1"><label class="muted">音调微调 (如 +5Hz)</label><input id="cfgTtsPitch" class="mt8" placeholder="+5Hz" /></div>
                </div>
              </div>
              <div id="boxTtsSovits" class="mt12" style="display:none">
                <div class="row">
                  <div style="flex:2;min-width:200px"><label class="muted">GPT-SoVITS 服务地址</label><input id="cfgSovitsUrl" class="mt8" placeholder="http://127.0.0.1:9880" /></div>
                  <div style="flex:1;min-width:100px"><label class="muted">合成语种</label>
                    <select id="cfgSovitsLang" class="mt8"><option value="zh">中文 (zh)</option><option value="ja">日语 (ja)</option><option value="auto">自动 (auto)</option></select>
                  </div>
                </div>
                <label class="muted mt12" style="display:block">参考音频路径 (.wav，可选，填爱音 3~10 秒干声路径即可零样本克隆)</label>
                <input id="cfgSovitsRef" class="mt8" placeholder="例如: D:\VoiceModels\anon_ref.wav（若服务端已设默认角色可留空）" />
                <label class="muted mt12" style="display:block">参考音频对应台词 (可选)</label>
                <input id="cfgSovitsPrompt" class="mt8" placeholder="参考音频里爱音说的那句话" />
                <div class="mt8 pro-only">${sw('cfgTtsFallback', 'GPT-SoVITS 未启动时自动回退微软少女音（防止发不出消息）')}</div>
              </div>
            </div>

            <div>
              <label class="muted">快速试听 &amp; 一键发测试语音条</label>
              <input id="ttsPreviewText" class="mt8" value="你好呀！我是千早爱音，今天也要一起开心聊天哦！" placeholder="输入一句想让她读出来的台词..." />
              <div class="row mt12">
                <button type="button" class="btn peri" onclick="previewTtsAudio(false)">▶ 本机试听音色</button>
                <button type="button" class="btn sec" onclick="previewTtsAudio(true)">★ 发测试语音到管理员 QQ</button>
              </div>
              <div class="muted mt12" id="ttsPreviewStatus" style="line-height:1.65">提示：在群里或私聊对她说「发个语音」「说句话听听」「唱一句」，她就会用真实 QQ 语音条回复你（不是传音频文件，是点开直接听的原生声波语音条 ♪）。</div>
            </div>
          </div>
        </div>

        <div class="row">
          <button class="btn" onclick="saveSettings()">保存设置并立即生效</button>
          <span class="muted">${dualLabel('点击保存后无需重启，立即生效 ★', '白名单、管理员 QQ、模型、称呼、限流与防息屏保活立即热生效；修改反向 WS 端口或路径后需重启网关与 NTQQ 内核。')}</span>
        </div>
      </section>

      <!-- TAB: SIMULATOR (Pro Only) -->
      <section class="tab" id="tab-simulator" style="--band:${T.simulator}">
        <div class="page-title"><h2>${pxImg('simulator')} 上下文沙盒调试</h2><span class="sub">REHEARSAL ROOM</span></div>
        <div class="card" style="--band:${B.mygo}">
          <h3><span>上下文装配预览 &amp; 记忆沙盒（0 Token 预览真实发给模型的 Prompt）</span></h3>
          <div class="row">
            <input id="simUserId" value="10001" placeholder="模拟发言者 QQ" style="width:140px" />
            <input id="simSender" value="测试群友" placeholder="发言者昵称" style="width:150px" />
            <input id="simText" placeholder="输入一句模拟群消息，例如：@你 你觉得电子工程和音乐有什么共同点？" style="flex:1;min-width:240px" />
          </div>
          <div class="row mt8">
            <button class="btn sec" onclick="simPreview(false)">仅预览上下文 (0 Token)</button>
            <button class="btn peri" onclick="simPreview(true)">写入归档并预览</button>
          </div>
          <div id="simOut" class="mt12"></div>
        </div>
      </section>
    </div>
  </main>
</div>

<div class="modal-back" id="bdModal" role="dialog" aria-modal="true">
  <div class="modal">
    <h4 id="bdModalTitle">确认操作</h4>
    <p id="bdModalMsg"></p>
    <div class="row">
      <button class="btn sec" id="bdModalCancel">再想想</button>
      <button class="btn" id="bdModalOk">确定</button>
    </div>
  </div>
</div>
<div class="toast" id="toast"></div>
`;
}
