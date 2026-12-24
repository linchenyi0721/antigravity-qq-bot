import { execFileSync } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
export const DEFAULT_SHIM_SOURCE = path.join(__dirname, 'qq_magic_shim.c');
export const PROJECT_ROOT = path.resolve(__dirname, '..', '..', '..');

export function ensureMagicShimDylib(outDir = __dirname, { sourcePath = DEFAULT_SHIM_SOURCE } = {}) {
  fs.mkdirSync(outDir, { recursive: true });
  const dylibPath = path.join(outDir, 'libqq_magic.dylib');

  let needsBuild = !fs.existsSync(dylibPath);
  if (!needsBuild && fs.existsSync(sourcePath)) {
    const srcMtime = fs.statSync(sourcePath).mtimeMs;
    const dstMtime = fs.statSync(dylibPath).mtimeMs;
    if (srcMtime > dstMtime) needsBuild = true;
  }

  if (needsBuild) {
    const arch = process.arch === 'x64' ? 'x86_64' : 'arm64';
    execFileSync('/usr/bin/clang', [
      '-dynamiclib',
      '-arch',
      arch,
      '-O2',
      sourcePath,
      '-o',
      dylibPath,
    ], { stdio: 'pipe' });
  }

  return dylibPath;
}

export function detectInstalledMacQQ(qqAppPath = '/Applications/QQ.app') {
  const appDir = path.join(qqAppPath, 'Contents', 'Resources', 'app');
  const wrapperPath = path.join(appDir, 'wrapper.node');
  const majorPath = path.join(appDir, 'major.node');
  const pkgPath = path.join(appDir, 'package.json');
  const sharpLibDir = path.join(appDir, 'sharp-lib');

  if (!fs.existsSync(wrapperPath)) {
    return {
      available: false,
      platform: 'darwin',
      qqAppPath,
      appDir,
      wrapperPath,
      error: `未找到 ${wrapperPath}，请先安装 macOS 版 QQ.app。`,
    };
  }

  let version = '6.9.71-34958';
  let buildVersion = '34958';
  try {
    const pkg = JSON.parse(fs.readFileSync(pkgPath, 'utf8'));
    if (pkg.version) version = String(pkg.version);
    if (pkg.buildVersion) buildVersion = String(pkg.buildVersion);
    else if (version.includes('-')) buildVersion = version.split('-').pop();
  } catch {}

  let qua = `V1_MAC_NQ_${version.replace(/-/g, '_')}_GW_B`;
  let appid = '537290767';

  if (fs.existsSync(majorPath)) {
    try {
      const buf = fs.readFileSync(majorPath);
      const latin = buf.toString('latin1');
      const quaMatch = /V1_MAC_NQ_[A-Za-z0-9._-]+/.exec(latin);
      if (quaMatch) qua = quaMatch[0];

      const subIds = latin.match(/(?:^|[\x00-\x1f])(537\d{6})(?=[\x00-\x1f]|$)/g) || [];
      if (subIds.length > 0) {
        const numeric = [...new Set(subIds.map((s) => s.replace(/[^\d]/g, '')))]
          .map((s) => Number(s))
          .filter((n) => Number.isFinite(n));
        if (numeric.length > 0) {
          numeric.sort((a, b) => b - a);
          appid = String(numeric[0]);
        }
      }
    } catch {}
  }

  return {
    available: true,
    platform: 'darwin',
    qqAppPath,
    appDir,
    wrapperPath,
    majorPath,
    sharpLibDir,
    version,
    buildVersion,
    qua,
    appid,
  };
}

function queryWindowsQqRegistryRoots() {
  if (process.platform !== 'win32') return [];
  const found = [];
  const keys = [
    'HKLM\\SOFTWARE\\WOW6432Node\\Tencent\\QQNT',
    'HKCU\\Software\\Tencent\\QQNT',
    'HKLM\\SOFTWARE\\Tencent\\QQNT',
  ];
  for (const key of keys) {
    try {
      const out = execFileSync('reg.exe', ['query', key, '/v', 'Install'], {
        encoding: 'utf8',
        timeout: 2500,
        windowsHide: true,
        stdio: ['ignore', 'pipe', 'ignore'],
      });
      const m = /Install\s+REG_SZ\s+([^\r\n]+)/i.exec(out);
      if (m && m[1].trim()) {
        found.push(m[1].trim());
      }
    } catch {}
  }
  return found;
}

export function detectInstalledWinQQ(explicitRoot = '') {
  const regRoots = queryWindowsQqRegistryRoots();
  const roots = [
    explicitRoot,
    process.env.QQ_BOT_WIN_QQNT_DIR || '',
    ...regRoots,
    'C:\\Program Files\\Tencent\\QQNT',
    'C:\\Program Files (x86)\\Tencent\\QQNT',
    'D:\\Program Files\\Tencent\\QQNT',
    'D:\\Tencent\\QQNT',
    'D:\\QQNT',
    'D:\\',
    path.join(process.env.LOCALAPPDATA || '', 'Programs', 'Tencent', 'QQNT'),
    path.join(process.env.LOCALAPPDATA || '', 'Tencent', 'QQNT'),
  ].filter(Boolean);

  const seen = new Set();
  for (const rawRoot of roots) {
    const root = path.resolve(rawRoot);
    const normKey = root.toLowerCase();
    if (seen.has(normKey) || !fs.existsSync(root)) continue;
    seen.add(normKey);

    // Layout A (Modern Windows QQNT 9.9.20+): <root>\versions\<ver>\resources\app\wrapper.node
    const topVersionsDir = path.join(root, 'versions');
    if (fs.existsSync(topVersionsDir)) {
      try {
        const vers = fs.readdirSync(topVersionsDir, { withFileTypes: true })
          .filter((d) => d.isDirectory() && /^\d+\./.test(d.name))
          .map((d) => d.name)
          .sort((a, b) => b.localeCompare(a, undefined, { numeric: true }));
        for (const verName of vers) {
          const verRootDir = path.join(topVersionsDir, verName);
          const appDir = path.join(verRootDir, 'resources', 'app');
          const wrapperPath = path.join(appDir, 'wrapper.node');
          if (fs.existsSync(wrapperPath)) {
            return buildWinQqMetadata({ root, verRootDir, appDir, wrapperPath, fallbackVersion: verName });
          }
        }
      } catch {}
    }

    // Layout B (Older Windows QQNT): <root>\resources\app\versions\<ver>\wrapper.node or <root>\resources\app\wrapper.node
    const appBase = path.join(root, 'resources', 'app');
    const nestedVersDir = path.join(appBase, 'versions');
    if (fs.existsSync(nestedVersDir)) {
      try {
        const vers = fs.readdirSync(nestedVersDir, { withFileTypes: true })
          .filter((d) => d.isDirectory() && /^\d+\./.test(d.name))
          .map((d) => d.name)
          .sort((a, b) => b.localeCompare(a, undefined, { numeric: true }));
        for (const verName of vers) {
          const appDir = path.join(nestedVersDir, verName);
          const wrapperPath = path.join(appDir, 'wrapper.node');
          if (fs.existsSync(wrapperPath)) {
            return buildWinQqMetadata({ root, verRootDir: root, appDir, wrapperPath, fallbackVersion: verName });
          }
        }
      } catch {}
    }
    const directWrapper = path.join(appBase, 'wrapper.node');
    if (fs.existsSync(directWrapper)) {
      return buildWinQqMetadata({ root, verRootDir: root, appDir: appBase, wrapperPath: directWrapper, fallbackVersion: '9.9.15-24000' });
    }
  }

  return {
    available: false,
    platform: 'win32',
    engine: 'win-ntqq',
    error: '未检测到 Windows 版 QQ (QQNT)。请先从 https://im.qq.com 安装官方 Windows 版 QQ，或使用 NapCat / SnowLuma 连接反向 WS。',
  };
}

function buildWinQqMetadata({ root, verRootDir, appDir, wrapperPath, fallbackVersion }) {
  const majorPath = path.join(appDir, 'major.node');
  const pkgPath = path.join(appDir, 'package.json');

  let version = String(fallbackVersion || '9.9.37-54395');
  let buildVersion = version.includes('-') ? version.split('-').pop() : version.split('.').pop();
  try {
    if (fs.existsSync(pkgPath)) {
      const pkg = JSON.parse(fs.readFileSync(pkgPath, 'utf8'));
      if (pkg.version) version = String(pkg.version);
      if (pkg.buildVersion) buildVersion = String(pkg.buildVersion);
      else if (version.includes('-')) buildVersion = version.split('-').pop();
    }
  } catch {}

  let qua = `V1_WIN_NQ_${version.replace(/-/g, '_')}_GW_B`;
  let appid = '537403723';

  if (fs.existsSync(majorPath)) {
    try {
      const buf = fs.readFileSync(majorPath);
      const latin = buf.toString('latin1');
      const quaMatch = /V1_WIN_NQ_[A-Za-z0-9._-]+/.exec(latin);
      if (quaMatch) qua = quaMatch[0];

      const subIds = latin.match(/(?:^|[\x00-\x1f])(537\d{6})(?=[\x00-\x1f]|$)/g) || [];
      if (subIds.length > 0) {
        const numeric = [...new Set(subIds.map((s) => s.replace(/[^\d]/g, '')))]
          .map((s) => Number(s))
          .filter((n) => Number.isFinite(n));
        if (numeric.length > 0) {
          numeric.sort((a, b) => b - a);
          appid = String(numeric[0]);
        }
      }
    } catch {}
  }

  const dllDirs = [...new Set([verRootDir, appDir, root].filter((d) => d && fs.existsSync(d)))];
  return {
    available: true,
    platform: 'win32',
    engine: 'win-ntqq',
    qqAppPath: root,
    verRootDir,
    appDir,
    dllDirs,
    wrapperPath,
    majorPath,
    version,
    buildVersion,
    qua,
    appid,
  };
}

/**
 * Pure-Node Windows PE64 Import Table adapter for official Windows QQNT `wrapper.node`.
 * Creates a cached local copy `<outDir>/wrapper-win-<ver>.node` (never modifying the
 * user's installed QQ directory!) whose PE import descriptor binds `QQNT.dll` N-API/libuv
 * imports directly to the running `node.exe` binary (`qq_magic_napi_register` -> `napi_module_register`).
 */
export function ensureWindowsWrapperShim(qqInfo, outDir) {
  if (!qqInfo?.wrapperPath || !fs.existsSync(qqInfo.wrapperPath)) {
    throw new Error(`Windows QQNT wrapper.node not found: ${qqInfo?.wrapperPath || '(empty)'}`);
  }
  fs.mkdirSync(outDir, { recursive: true });
  const hostExeName = path.basename(process.execPath || 'node.exe');
  if (Buffer.byteLength(hostExeName, 'ascii') > 8) {
    throw new Error(`Node binary name '${hostExeName}' exceeds 8-byte PE import slot ('QQNT.dll')`);
  }

  const safeVer = String(qqInfo.version || 'win').replace(/[^A-Za-z0-9._-]/g, '_');
  const cachedPath = path.join(outDir, `wrapper-win-${safeVer}.node`);
  const srcStat = fs.statSync(qqInfo.wrapperPath);

  if (fs.existsSync(cachedPath)) {
    const dstStat = fs.statSync(cachedPath);
    if (dstStat.size === srcStat.size && dstStat.mtimeMs >= srcStat.mtimeMs) {
      return cachedPath;
    }
  }

  const buf = Buffer.from(fs.readFileSync(qqInfo.wrapperPath));
  const pe = buf.readUInt32LE(0x3c);
  const numSec = buf.readUInt16LE(pe + 6);
  const opt = pe + 24;
  const impRva = buf.readUInt32LE(opt + 120);
  const secBase = opt + buf.readUInt16LE(pe + 20);

  const secs = [];
  for (let i = 0; i < numSec; i += 1) {
    const o = secBase + i * 40;
    secs.push({
      vsize: buf.readUInt32LE(o + 8),
      va: buf.readUInt32LE(o + 12),
      rawSize: buf.readUInt32LE(o + 16),
      rawPtr: buf.readUInt32LE(o + 20),
    });
  }
  const rvaToOff = (rva) => {
    for (const s of secs) {
      if (rva >= s.va && rva < s.va + Math.max(s.vsize, s.rawSize)) {
        return s.rawPtr + (rva - s.va);
      }
    }
    return -1;
  };
  const readCStr = (off) => {
    let e = off;
    while (e < buf.length && buf[e] !== 0) e += 1;
    return buf.subarray(off, e).toString('ascii');
  };

  const symbolRemaps = {
    qq_magic_napi_register: 'napi_module_register',
    '?IsEnvironmentStopping@node@@YA_NPEAVIsolate@v8@@@Z': '?IsDead@Isolate@v8@@QEAA_NXZ',
  };

  let p = rvaToOff(impRva);
  while (p >= 0 && p + 20 <= buf.length) {
    const intRva = buf.readUInt32LE(p);
    const nameRva = buf.readUInt32LE(p + 12);
    if (!nameRva) break;
    const nameOff = rvaToOff(nameRva);
    const dll = readCStr(nameOff);
    if (dll.toLowerCase() === 'qqnt.dll') {
      buf.fill(0, nameOff, nameOff + dll.length);
      Buffer.from(hostExeName, 'ascii').copy(buf, nameOff);

      for (const tableRva of [intRva, buf.readUInt32LE(p + 16)]) {
        if (!tableRva) continue;
        let tp = rvaToOff(tableRva);
        while (tp >= 0 && tp + 8 <= buf.length) {
          const lo = buf.readUInt32LE(tp);
          const hi = buf.readUInt32LE(tp + 4);
          if (lo === 0 && hi === 0) break;
          if ((hi & 0x80000000) === 0) {
            const symOff = rvaToOff(lo) + 2;
            const sym = readCStr(symOff);
            const targetSym = symbolRemaps[sym];
            if (targetSym && targetSym.length <= sym.length) {
              buf.fill(0, symOff, symOff + sym.length);
              Buffer.from(targetSym, 'ascii').copy(buf, symOff);
            }
          }
          tp += 8;
        }
      }
    }
    p += 20;
  }

  // Clear PE CheckSum & Authenticode Security Directory on local cached copy
  buf.writeUInt32LE(0, opt + 64);
  buf.writeUInt32LE(0, opt + 144);
  buf.writeUInt32LE(0, opt + 148);

  const tmpFile = `${cachedPath}.${process.pid}.tmp`;
  fs.writeFileSync(tmpFile, buf);
  fs.renameSync(tmpFile, cachedPath);
  return cachedPath;
}

export function detectWindowsLagrange(projectRoot = PROJECT_ROOT) {
  const lagrangeDir = path.join(projectRoot, 'lagrange');
  const candidates = [
    process.env.QQ_BOT_LAGRANGE_BIN || '',
    path.join(lagrangeDir, 'Lagrange.OneBot.exe'),
    path.join(lagrangeDir, 'Lagrange.OneBot', 'Lagrange.OneBot.exe'),
    path.join(lagrangeDir, 'Lagrange.OneBot', 'bin', 'Release', 'net9.0', 'win-x64', 'publish', 'Lagrange.OneBot.exe'),
    path.join(os.homedir(), 'Lagrange.OneBot', 'Lagrange.OneBot.exe'),
  ].filter(Boolean);

  for (const binPath of candidates) {
    if (fs.existsSync(binPath) && fs.statSync(binPath).isFile()) {
      const workDir = path.dirname(binPath);
      return {
        available: true,
        engine: 'lagrange-win',
        binPath,
        workDir,
        appSettingsPath: path.join(workDir, 'appsettings.json'),
        qrPath: path.join(workDir, 'qr-0.png'),
        version: 'Lagrange.OneBot (Windows Native)',
        appid: 'Lagrange.Core',
      };
    }
  }

  return {
    available: false,
    engine: 'lagrange-win',
    binPath: path.join(lagrangeDir, 'Lagrange.OneBot.exe'),
    workDir: lagrangeDir,
    appSettingsPath: path.join(lagrangeDir, 'appsettings.json'),
    qrPath: path.join(lagrangeDir, 'qr-0.png'),
    error: '未检测到 Windows 版 QQ (QQNT) 或 Lagrange.OneBot.exe。推荐从 https://im.qq.com 安装官方 Windows 版 QQ（免云端签名服直连）。',
  };
}
