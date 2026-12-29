# Windows 原生部署指南（零 Docker · 原生桌面托盘控台 · UIAutomation 桌面操控）

> 将本仓库放到 Windows 的任意固定目录（例如 `D:\Projects\antigravity-qq-bot-win`），在 **Antigravity App** 中打开该目录作为工作区，或直接在 PowerShell 一键执行部署脚本即可。

---

## Windows 端核心特性

1. **零外部 SDK 原生 Windows 多架构桌面控台 (`dist\AntigravityQQAgent.exe`)**
   - 直接调用 Windows 10/11 系统自带 `.NET Framework 4.x csc.exe` + 原生 **WPF 动态皮肤引擎** + **系统托盘 (`NotifyIcon`)** 编译生成单文件 `.exe`（无需安装 Visual Studio、无需 .NET SDK、无需 Electron 臃肿运行时）。
   - 内置 **4 大截然不同的视觉架构皮肤**（`✦ 现代极简毛玻璃` / `☀ 现代极简云白`、`🌸 二次元清新圆润手账`、`⚡ 赛博机甲极客终端`、`👾 16-Bit 像素星港舞台`）与 **一键「简洁模式 / 详细模式」切换**，桌面端与浏览器 WebUI 100% 同步。
   - 支持 **运行总览、QQ 扫码与两级群发言勾选、人设与性格工作室（热生效 + 历史回滚）、常用设置（含原生 QQ 语音条 TTS 试听与 GPT-SoVITS 接入）、四层认知记忆管理、Gemini 真实思考过程 (CoT) 透视、0-Token 沙盒调试**。
   - 关闭窗口自动最小化驻留右下角系统托盘，右键托盘可一键全局静音 30 分钟、开关桌面操控 (CUA)、开关防息屏保活、刷新登录二维码。
2. **原生 Windows UI Automation 桌面操控插件 (`WinCuaHelper.exe`)**
   - 与 macOS 版 `MacCuaHelper` 协议 100% 对齐：基于 Windows 原生 `UIAutomationClient` 控件树 (`cua_ax_tree` / `cua_act`)、DPI 感知窗口/屏幕截图 (`cua_screenshot`)、Win32 `SendInput` 键鼠与中英文剪贴板无损输入 (`cua_mouse` / `cua_keyboard`)。
   - 内置密码管理器窗口硬屏蔽（1Password / Bitwarden / KeePass / KeePassXC / Windows 凭据与 UAC）、**物理 `Esc` 键全局紧急制动钩子 (`WH_KEYBOARD_LL`)**，以及基于 `SetThreadExecutionState` 的**防息屏保活**。
3. **自研无头直连官方 Windows QQNT 内核 + 自研反向 WS（免第三方框架 · 免云端签名服 · 零 Docker）**
   - 自动从注册表识别本机已安装的官方 **Windows 版 QQ (`QQNT`)**，通过纯 Node.js PE64 导入表映射垫片（不修改原 QQ 目录任何文件）直接在 `node.exe` 中无头加载 `wrapper.node` (`win-ntqq`)，并通过手写零依赖 RFC 6455 反向 WebSocket (`src/qq/onebot-reverse-ws.mjs`) 直连通信！
   - **100% 腾讯本地原生签名、不依赖任何第三方协议端或云端签名服、不弹窗、内存极低**，直接在桌面主控台与 WebUI 内刷出腾讯官方登录二维码、支持缓存快速登录与群历史拉取。
4. **纯 Node 零依赖文档解析与安全防护**
   - 内置纯 Node `node:zlib` ZIP/XML 与 PDF 内容流提取器，**即使 Windows 未安装 Python / pypdf** 也能原生解析群文件 `.xlsx`、`.docx`、`.odt`、`.pdf`、`.csv`、`.txt`（自动识别 GB18030 / UTF-8 中文编码）。
   - 直连 Antigravity `language_server.exe agentapi`（`shell: false`，彻底杜绝 Windows `cmd.exe` `.bat` 换行截断与命令注入）。

---

## 一键自动部署步骤

### Step 1：运行 Windows 一键初始化与编译脚本
在 PowerShell 中进入项目目录执行：
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/setup-windows.ps1
```

该脚本会自动完成：
1. 校验 Node.js (`>= 22.5`) 与内置 `node:sqlite` FTS5 全文检索引擎。
2. 生成配对的随机 `AccessToken`，同步写入 `config.json` 与 `lagrange/appsettings.json`。
3. 使用系统自带 `csc.exe` 编译 `plugins\computer-use\bin\WinCuaHelper.exe` 与 `dist\AntigravityQQAgent.exe`。
4. 将 `qq-agent` 与 `computer-use` 插件安装到 `%USERPROFILE%\.gemini\config\plugins\`。
5. 运行全量自动化测试套件 (`npm test`) 验证所有安全、记忆、MCP、CUA 与原生应用自检通过。

### Step 2：在 Antigravity App 中启用插件
1. 打开 Antigravity App 左侧 **Plugins → Installed**。
2. 找到 **QQ Agent (Memory-First)**（如需主人私聊远程操控电脑，可同时启用 **Computer Use**），点击 **Enable**。
3. 核对参数（`ALLOW_GROUPS` 填目标群号，`OWNER_QQ` 填管理员 QQ，`CHAT_MODEL` 推荐 `gemini-helium-high` 或 `gemini-helium-low`）。

### Step 3：启动 Windows 桌面主控台并扫码登录
```powershell
Start-Process .\dist\AntigravityQQAgent.exe
```
- 在 **「🐧 QQ 账号与登录」** 页点击 **「获取 / 刷新二维码」**，用手机 QQ 扫码即可上线；
- 或在 **「⚙️ 模型与系统配置」** 页随时热更新白名单、人设、模型、防息屏保活与桌面操控开关。
