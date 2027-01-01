# Antigravity QQ-Agent (Memory-First · Gemini Helium · Native Windows & macOS)

原生运行在 **Google Antigravity App** 中的跨平台（**Windows + macOS**）QQ 机器人系统：
- **原生双平台桌面控台与零 Docker 架构**：
  - **Windows 原生版**：内置零外部 SDK 编译的 **WPF 多架构双端主控台 + 系统托盘 (`dist\AntigravityQQAgent.exe`)**（支持 **现代极简毛玻璃 / 云白（默认纯净无小人）**、**软萌猫咪手账（动态糯米团子喵）**、**赛博机甲终端（动态 AEGIS-09 战术雷达）** 与 **千早爱音 · 像素星港舞台（8 帧像素小人 + MyGO 舞台）** 五套整套联动切换的主题架构，以及 **一键简洁/详细模式**）、自研纯 Node **PE64 导入表垫片直连官方 Windows QQNT `wrapper.node` (`win-ntqq` · 免第三方框架 · 免云端签名服)**、自研零依赖 **RFC 6455 反向 WebSocket 协议网关**、**5 层全链路自检与自动修复**，以及原生 **Windows UI Automation 桌面操控助手 (`WinCuaHelper.exe`)**。
  - **macOS 原生版**：内置 SwiftUI Aurora 菜单栏控台 (`Antigravity QQ Agent.app`)、无头 `QQ.app wrapper.node` 直连与 `MacCuaHelper` 辅助功能操控。
- **全模态音视频理解、合并转发拆包与原生 QQ 语音收发（识图 · 看视频听原声 · 拆合并转发/分享卡片 · 听语音 · 发原生语音条）**：原生支持群聊/私聊图片多模态识图、**短视频与视频文件多模态看画面+听原声**（桌面 NTQQ `NodeIKernelRichMediaService.getVideoPlayUrlV2` 签名直链秒级拉流 + `PreToolUse` `video-inspect` 单次轻量沙盒）、**3 层嵌套合并转发聊天记录跨重启回捞解包与小红书/B站/QQ音乐 Ark JSON 卡片解析**、SILK v3 / MP3 语音收听，以及 **QQ 原生声波语音条发送 (`NodePttElement` `\x02#!SILK_V3`)**（内置零 Key 微软 Edge 神经网络少女音 + `GPT-SoVITS` 角色音色克隆接口 + Windows SAPI 离线兜底）。
- **原生 QQ 动画表情包斗图 + AI 自动审图偷图 + 系统小黄豆独立开关**：支持发送无白边原生 QQ `[动画表情]`（`picSubType=1`，完整保留 `.gif` 动图帧）与空闲时 **AI 视觉安全自动偷表情包**（自动过滤涉黄/血腥/引战/二维码广告/真人隐私照/长截图并打上情绪标签）、**MD5 零 Token 视觉语义缓存**（已知表情包免重复调工具看图）、**110+ 官方 QQ 自带小黄豆表情双向映射与独立「允许发送 QQ 自带表情」出站开关**，以及双端可视化缩略图画廊、概率/冷却/纯图或图文混发滑块与一键删除永久拉黑。
- **两级群聊白名单与发言开关 + 对话接续与群黑话接梗引擎**：白名单群聊支持独立勾选「允许在群内发言」（未勾选时仅静默旁听归档记忆、绝不插嘴）；内置跨会话接话导航（`本轮接#seq`、防抖窗口内群友互回 `addressedToPeer` 防抢答、深夜作息防复读、33 项高频虚词记忆降噪）、全角/边界安全复合黑话切词召回，以及防刷屏保底限流（自动为直接对话预留唤醒配额，主人私聊与 `@提及` 豁免上限）。
- **4 层 SQLite 认知记忆引擎**：融合 **Hermes Agent**（硬上限核心记忆 + 冻结前缀缓存 + SQLite FTS5）、**Letta**（异步睡眠时间整理）、**Mem0**（原地冲突合并）与 **Zep/Graphiti**（双时态事实替代链），彻底告别把记忆堆在聊天记录里的低效模式。
- **零外部 npm 依赖 & 纯 Node 文档解析**：直接基于 Node.js 22.5+/24+ 内置 `node:sqlite` (FTS5)、`node:zlib`（纯 Node 免 Python 解析 `.xlsx`/`.docx`/`.odt`/`.pdf` + GB18030 自动识别）、原生 `WebSocket` 与 `node:http`。
- **全功能双端同步控台（桌面 EXE + 浏览器 WebUI）**：运行总览、扫码与群发言一键勾选、人设与性格工作室（热生效 + 历史版本一键回滚）、常用设置（含 TTS 试听与多架构换肤）、每轮真实思考过程 (CoT) + 发送上下文分段透视、四层记忆增删改查与混合召回测试，以及 0-Token 上下文沙盒调试器。

## 快速开始

### Windows 原生一键部署（桌面托盘控台 + 自研无头 NTQQ 内核 `win-ntqq`）
详见完整指南：[WINDOWS_DEPLOY.md](WINDOWS_DEPLOY.md)，或在 PowerShell 一键执行：
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/setup-windows.ps1
Start-Process .\dist\AntigravityQQAgent.exe
```

### MacBook 原生部署（零 Docker）
详见完整指南：[MACBOOK_DEPLOY.md](MACBOOK_DEPLOY.md)，或一键执行：
```bash
bash scripts/setup-macos.sh
```

## 常用命令
- 运行全部自动化测试（跨平台）：`npm test`
- 一键本地 5 层健康度与配额快照（不锁库、零隐私输出）：`npm run diagnose`（实时主动探活：`npm run diagnose -- --probe`）
- 核验/修复旧版个人事实归属（默认只读预检，加 `--apply` 自动在线备份后事务修复）：`node scripts/repair-memory.mjs`
- 编译 Windows 原生桌面控台 (`dist\AntigravityQQAgent.exe`)：`npm run build:app:win`
- 初始化/同步 Lagrange 反向 WS 令牌：`npm run init-lagrange`
- 安装/同步 Antigravity 全局插件：`npm run install-plugin`
- 运行 Token 效率基准对比：`npm run benchmark`
- 打包洁净便携部署包（`.zip` + `.tar.gz`）：`npm run bundle`
- 查看运行与记忆状态：`node src/gateway/cli.mjs status`
