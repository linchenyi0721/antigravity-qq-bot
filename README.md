# Antigravity QQ-Agent (Memory-First · Gemini Helium · Native Windows & macOS)

原生运行在 **Google Antigravity App** 中的跨平台（**Windows + macOS**）QQ 机器人系统：
- **原生双平台桌面控台与零 Docker 架构**：
  - **Windows 原生版**：内置零外部 SDK 编译的 **WPF Aurora 暗色桌面主控台 + 系统托盘 (`dist\AntigravityQQAgent.exe`)**、纯 Node 原生无头直连官方 **Windows QQNT `wrapper.node` (`win-ntqq` · 免云端签名服)**、以及原生 **Windows UI Automation 桌面操控助手 (`WinCuaHelper.exe`)**（同时兼容 **NapCat / LLOneBot / SnowLuma / Lagrange**）。
  - **macOS 原生版**：内置 SwiftUI Aurora 菜单栏控台 (`Antigravity QQ Agent.app`)、无头 `QQ.app wrapper.node` 直连与 `MacCuaHelper` 辅助功能操控。
- **4 层 SQLite 认知记忆引擎**：融合 **Hermes Agent**（硬上限核心记忆 + 冻结前缀缓存 + SQLite FTS5）、**Letta**（异步睡眠时间整理）、**Mem0**（原地冲突合并）与 **Zep/Graphiti**（双时态事实替代链），彻底告别把记忆堆在聊天记录里的低效模式。
- **零外部 npm 依赖 & 纯 Node 文档解析**：直接基于 Node.js 22.5+/24+ 内置 `node:sqlite` (FTS5)、`node:zlib`（纯 Node 免 Python 解析 `.xlsx`/`.docx`/`.odt`/`.pdf` + GB18030 自动识别）、原生 `WebSocket` 与 `node:http`。
- **7 标签页全功能管理 WebUI (`http://127.0.0.1:3190/?token=...`)**：扫码登录、实时事件流、**每轮真实思考过程 (CoT) + 发送上下文分段透视**、四层记忆增删改查与混合召回测试、人格工作室（热生效 + 历史版本一键回滚）、可视化模型/白名单/CUA 配置中心、以及 0-Token 上下文沙盒调试器。

## 快速开始

### Windows 原生一键部署（桌面托盘控台 + 无头 Lagrange / NapCat / SnowLuma）
详见完整指南：[WINDOWS_DEPLOY.md](WINDOWS_DEPLOY.md)，或在 PowerShell 一键执行：
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/setup-windows.ps1 -DownloadLagrange
Start-Process .\dist\AntigravityQQAgent.exe
```

### MacBook 原生部署（零 Docker）
详见完整指南：[MACBOOK_DEPLOY.md](MACBOOK_DEPLOY.md)，或一键执行：
```bash
bash scripts/setup-macos.sh
```

## 常用命令
- 运行全部自动化测试（跨平台）：`npm test`
- 编译 Windows 原生桌面控台 (`dist\AntigravityQQAgent.exe`)：`npm run build:app:win`
- 初始化/同步 Lagrange 反向 WS 令牌：`npm run init-lagrange`
- 安装/同步 Antigravity 全局插件：`npm run install-plugin`
- 运行 Token 效率基准对比：`npm run benchmark`
- 打包洁净便携部署包（`.zip` + `.tar.gz`）：`npm run bundle`
- 查看运行与记忆状态：`node src/gateway/cli.mjs status`
