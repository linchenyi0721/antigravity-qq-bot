// Starport Nights × BanG Dream! Live Stage — 16-Bit Pixel RPG Design System for WebUI.
// Faithful to Antigravity-Starport.css:
//   - Crisp 0px border-radius + 12x12 9-slice SVG pixel RPG frames (panel / dialog / code / popover)
//   - Tactile 3D pixel keycap buttons (inset highlight/shadow + hard pixel drop shadow)
//   - Bayer 4x4 pixel dither dividers & crisp 8-bit square scrollbars
//   - 20-segment RPG Live Voltage energy gauges (cyan -> periwinkle -> starlight pink)
//   - Panoramic pixel-art Live House & Starport Harbor night skyline + twinkling stage lights
//   - 8-frame animated chibi pink-haired guitarist & floating Star-Beat sprites

import { pxCssUrl } from './pixel-art.mjs';
import { collectionStyles } from '../collections-ui.mjs';

export const BAND_COLORS = Object.freeze({
  popipa: '#FF6B9E',     // Poppin'Party Starlight Pink
  afterglow: '#FF5A7A',  // Afterglow Crimson
  pasupare: '#83E9BD',   // Pastel*Palettes Mint
  roselia: '#90A5FF',    // Roselia Starport Periwinkle
  hhw: '#FFD65C',        // Hello, Happy World! Star Gold
  morfonica: '#65F8EE',  // Morfonica Hologram Cyan
  ras: '#38E8DF',        // RAISE A SUILEN Neon Aqua
  mygo: '#68B5F8',       // MyGO!!!!! Rain-Sky Blue
  mujica: '#C96DD8',     // Ave Mujica Masquerade Violet
});

export const TAB_BANDS = Object.freeze({
  overview: BAND_COLORS.hhw,
  qqlogin: BAND_COLORS.popipa,
  traces: BAND_COLORS.roselia,
  memory: BAND_COLORS.pasupare,
  collections: BAND_COLORS.pasupare,
  persona: BAND_COLORS.afterglow,
  settings: BAND_COLORS.morfonica,
  simulator: BAND_COLORS.mygo,
});

// 12x12 crispEdges 9-slice RPG frames directly modeled after Antigravity-Starport.css
function make9SliceFrame({ ink, rim, cornerGem, hiTop, fill, loSide, loBot }) {
  const enc = (c) => c.replace('#', '%23');
  const svg = `<svg xmlns='http://www.w3.org/2000/svg' width='12' height='12' viewBox='0 0 12 12' shape-rendering='crispEdges'>`
    + `<rect x='2' y='0' width='8' height='1' fill='${enc(ink)}'/>`
    + `<rect x='1' y='1' width='1' height='1' fill='${enc(ink)}'/><rect x='2' y='1' width='8' height='1' fill='${enc(rim)}'/><rect x='10' y='1' width='1' height='1' fill='${enc(ink)}'/>`
    + `<rect x='0' y='2' width='1' height='1' fill='${enc(ink)}'/><rect x='1' y='2' width='1' height='1' fill='${enc(rim)}'/><rect x='2' y='2' width='1' height='1' fill='${enc(cornerGem)}'/><rect x='3' y='2' width='6' height='1' fill='${enc(hiTop)}'/><rect x='9' y='2' width='1' height='1' fill='${enc(cornerGem)}'/><rect x='10' y='2' width='1' height='1' fill='${enc(rim)}'/><rect x='11' y='2' width='1' height='1' fill='${enc(ink)}'/>`
    + `<rect x='0' y='3' width='1' height='6' fill='${enc(ink)}'/><rect x='1' y='3' width='1' height='6' fill='${enc(rim)}'/><rect x='2' y='3' width='1' height='6' fill='${enc(hiTop)}'/><rect x='3' y='3' width='6' height='6' fill='${enc(fill)}'/><rect x='9' y='3' width='1' height='6' fill='${enc(loSide)}'/><rect x='10' y='3' width='1' height='6' fill='${enc(rim)}'/><rect x='11' y='3' width='1' height='6' fill='${enc(ink)}'/>`
    + `<rect x='0' y='9' width='1' height='1' fill='${enc(ink)}'/><rect x='1' y='9' width='1' height='1' fill='${enc(rim)}'/><rect x='2' y='9' width='8' height='1' fill='${enc(loSide)}'/><rect x='10' y='9' width='1' height='1' fill='${enc(rim)}'/><rect x='11' y='9' width='1' height='1' fill='${enc(ink)}'/>`
    + `<rect x='1' y='10' width='1' height='1' fill='${enc(ink)}'/><rect x='2' y='10' width='8' height='1' fill='${enc(loBot)}'/><rect x='10' y='10' width='1' height='1' fill='${enc(ink)}'/>`
    + `<rect x='2' y='11' width='8' height='1' fill='${enc(ink)}'/>`
    + `</svg>`;
  return `url("data:image/svg+xml,${svg}")`;
}

function makeStarfield(isDark, c1Hex, c2Hex, c3Hex, c4Hex) {
  const enc = (h) => String(h).replace('#', '%23');
  const c1 = enc(c1Hex || (isDark ? '#90A5FF' : '#6677D6'));
  const c2 = enc(c2Hex || (isDark ? '#65F8EE' : '#2485C8'));
  const c3 = enc(c3Hex || (isDark ? '#FF89B3' : '#E0568B'));
  const c4 = enc(c4Hex || (isDark ? '#FFD65C' : '#D99B16'));
  return `url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='120' height='120' viewBox='0 0 120 120' shape-rendering='crispEdges'%3E`
    + `%3Crect x='18' y='16' width='2' height='2' fill='${c1}' fill-opacity='0.22'/%3E%3Crect x='16' y='18' width='6' height='2' fill='${c1}' fill-opacity='0.13'/%3E%3Crect x='18' y='20' width='2' height='2' fill='${c1}' fill-opacity='0.22'/%3E`
    + `%3Crect x='84' y='32' width='2' height='2' fill='${c2}' fill-opacity='0.22'/%3E%3Crect x='42' y='74' width='2' height='2' fill='${c3}' fill-opacity='0.20'/%3E`
    + `%3Crect x='98' y='92' width='2' height='2' fill='${c4}' fill-opacity='0.22'/%3E%3Crect x='96' y='94' width='6' height='2' fill='${c4}' fill-opacity='0.12'/%3E%3Crect x='98' y='96' width='2' height='2' fill='${c4}' fill-opacity='0.22'/%3E`
    + `%3Crect x='14' y='102' width='2' height='2' fill='${c2}' fill-opacity='0.16'/%3E%3Crect x='64' y='12' width='2' height='2' fill='${c3}' fill-opacity='0.16'/%3E%3C/svg%3E")`;
}

export const SKIN_CATALOG = Object.freeze([
  { id: 'modern-glass', label: '✦ 现代极简毛玻璃 (深色纯净)', summary: '大圆角暗色卡片 · 柔和阴影 · 纯净无二次元小人', isDark: true, swatch: '#4F7CFF' },
  { id: 'anime-diary', label: '🌸 软萌猫咪手账 (粉白贴纸)', summary: '波点手账底纸 · 胶囊糖果按钮 · 软萌团子喵挂件', isDark: false, swatch: '#FF639B' },
  { id: 'cyber-terminal', label: '⚡ 赛博机甲终端 (战术雷达)', summary: '战术准星切角框 · 蓝图扫描网格 · 动态战术雷达核心', isDark: true, swatch: '#00F0FF' },
  { id: 'pixel-stage', label: '🎸 千早爱音 · 像素星港舞台 (MyGO专属)', summary: '千早爱音8帧像素小人 · 星港舞台天际线 · 复古RPG宝石框', isDark: true, swatch: '#FF6B9E' },
  { id: 'modern-light', label: '☀ 现代极简云白 (护眼纯净)', summary: '清爽纯白圆角卡片 · 现代桌面质感 · 纯净无小人', isDark: false, swatch: '#3B66F5' },
]);

const PIXEL_STAGE_VARS = [
  '--bg:#11132A', '--bg2:#161936', '--sidebar:#15162E', '--sidebar2:#191C36',
  '--card:#1D203E', '--card2:#242747', '--well:#0F1227', '--popover:#262948',
  '--input:#131630', '--border:#41466B', '--card-edge:#6E79B3', '--ink:#090B1B',
  '--text:#F1F1FF', '--muted:#AEB4D5',
  '--primary:#FF6B9E', '--primary2:#90A5FF', '--on-primary:#0D1026',
  '--primary-hi:#FFC4DA', '--primary-lo:#9E2B5B',
  '--peri-bg:#90A5FF', '--peri-hi:#D4DFFF', '--peri-lo:#4C5BA4',
  '--key-bg:#262948', '--key-hi:#464C7A', '--key-lo:#15172C',
  '--star:#FFD65C', '--good:#83E9BD', '--warn:#FFD65C', '--bad:#FF7096', '--info:#65F8EE',
  '--pixel-shadow:rgba(6, 6, 15, 0.82)',
  '--bar-track:#0D0F21', '--bar-gap:rgba(13, 15, 33, 0.92)', '--pip-empty:rgba(144, 165, 255, 0.14)',
  '--dialog-hdr:rgba(144, 165, 255, 0.15)', '--dialog-div:rgba(144, 165, 255, 0.40)',
  '--code:#0F1227', '--code-text:#E6ECFF', '--roselia-text:#9FB0FF',
  `--starfield:${makeStarfield(true)}`,
  `--frame-panel:${make9SliceFrame({ ink: '#090B1B', rim: '#7D8EE8', cornerGem: '#65F8EE', hiTop: '#363A63', fill: '#1D203E', loSide: '#13152B', loBot: '#464C7D' })}`,
  `--frame-pink:${make9SliceFrame({ ink: '#090B1B', rim: '#FF7AA8', cornerGem: '#FFD65C', hiTop: '#4A3154', fill: '#1D203E', loSide: '#151229', loBot: '#7A385D' })}`,
  `--frame-dialog:${make9SliceFrame({ ink: '#090B1B', rim: '#90A5FF', cornerGem: '#FF89B3', hiTop: '#3E3C66', fill: '#242747', loSide: '#17162B', loBot: '#595591' })}`,
  `--frame-code:${make9SliceFrame({ ink: '#090B1B', rim: '#484E7A', cornerGem: '#65F8EE', hiTop: '#25294A', fill: '#0F1227', loSide: '#0A0C1C', loBot: '#313559' })}`,
  '--scene-opacity:0.92',
  'color-scheme:dark',
].join(';');

const MODERN_GLASS_VARS = [
  '--bg:#0B0F17', '--bg2:#101622', '--sidebar:#0F141F', '--sidebar2:#161D2B',
  '--card:#151C28', '--card2:#1B2433', '--well:#0E131D', '--popover:#1F293A',
  '--input:#0F1520', '--border:#263246', '--card-edge:#33435E', '--ink:#263246',
  '--text:#F1F5F9', '--muted:#94A3B8',
  '--primary:#4F7CFF', '--primary2:#8B5CF6', '--on-primary:#FFFFFF',
  '--primary-hi:transparent', '--primary-lo:transparent',
  '--peri-bg:#6366F1', '--peri-hi:transparent', '--peri-lo:transparent',
  '--key-bg:#1E2838', '--key-hi:transparent', '--key-lo:transparent',
  '--star:#FBBF24', '--good:#34D399', '--warn:#FBBF24', '--bad:#F87171', '--info:#38BDF8',
  '--pixel-shadow:rgba(2, 6, 16, 0.36)',
  '--bar-track:#0D121B', '--bar-gap:transparent', '--pip-empty:rgba(148, 163, 184, 0.14)',
  '--dialog-hdr:rgba(79, 124, 255, 0.12)', '--dialog-div:rgba(148, 163, 184, 0.22)',
  '--code:#0A0E15', '--code-text:#E2E8F0', '--roselia-text:#818CF8',
  '--starfield:radial-gradient(circle at 85% 8%, rgba(79, 124, 255, 0.14), transparent 45%), radial-gradient(circle at 12% 88%, rgba(139, 92, 246, 0.10), transparent 40%)',
  '--scene-opacity:0',
  'color-scheme:dark',
].join(';');

const MODERN_LIGHT_VARS = [
  '--bg:#F3F6FB', '--bg2:#ECF0F7', '--sidebar:#FAFBFD', '--sidebar2:#EFF3F9',
  '--card:#FFFFFF', '--card2:#F7F9FC', '--well:#EFF3F8', '--popover:#FFFFFF',
  '--input:#FFFFFF', '--border:#E2E8F0', '--card-edge:#CBD5E1', '--ink:#CBD5E1',
  '--text:#0F172A', '--muted:#64748B',
  '--primary:#3B66F5', '--primary2:#7C3AED', '--on-primary:#FFFFFF',
  '--primary-hi:transparent', '--primary-lo:transparent',
  '--peri-bg:#4F46E5', '--peri-hi:transparent', '--peri-lo:transparent',
  '--key-bg:#F1F5F9', '--key-hi:transparent', '--key-lo:transparent',
  '--star:#D97706', '--good:#059669', '--warn:#D97706', '--bad:#DC2626', '--info:#0284C7',
  '--pixel-shadow:rgba(15, 23, 42, 0.08)',
  '--bar-track:#E9EEF5', '--bar-gap:transparent', '--pip-empty:rgba(100, 116, 139, 0.15)',
  '--dialog-hdr:rgba(59, 102, 245, 0.08)', '--dialog-div:rgba(100, 116, 139, 0.22)',
  '--code:#F8FAFC', '--code-text:#1E293B', '--roselia-text:#4F46E5',
  '--starfield:radial-gradient(circle at 85% 8%, rgba(59, 102, 245, 0.08), transparent 45%)',
  '--scene-opacity:0',
  'color-scheme:light',
].join(';');

const ANIME_DIARY_VARS = [
  '--bg:#FFF5F8', '--bg2:#FFEBF2', '--sidebar:#FFFBFD', '--sidebar2:#FFF0F5',
  '--card:#FFFFFF', '--card2:#FFF8FA', '--well:#FFF0F6', '--popover:#FFFFFF',
  '--input:#FFFCFD', '--border:#F9C6D9', '--card-edge:#F4A4C2', '--ink:#F2A0BF',
  '--text:#472436', '--muted:#9B6B82',
  '--primary:#FF639B', '--primary2:#73A8FF', '--on-primary:#FFFFFF',
  '--primary-hi:transparent', '--primary-lo:transparent',
  '--peri-bg:#73A8FF', '--peri-hi:transparent', '--peri-lo:transparent',
  '--key-bg:#FFF0F6', '--key-hi:transparent', '--key-lo:transparent',
  '--star:#F59E0B', '--good:#14B88A', '--warn:#F59E0B', '--bad:#F43F6E', '--info:#3B9EFF',
  '--pixel-shadow:rgba(236, 95, 148, 0.16)',
  '--bar-track:#FDE2EC', '--bar-gap:transparent', '--pip-empty:rgba(255, 99, 155, 0.15)',
  '--dialog-hdr:rgba(255, 99, 155, 0.10)', '--dialog-div:rgba(255, 99, 155, 0.30)',
  '--code:#FFF9FB', '--code-text:#592A41', '--roselia-text:#7C5CE6',
  '--starfield:radial-gradient(rgba(255, 99, 155, 0.22) 1.5px, transparent 1.5px), radial-gradient(rgba(115, 168, 255, 0.20) 1.5px, transparent 1.5px)',
  '--scene-opacity:0',
  'color-scheme:light',
].join(';');

const CYBER_TERMINAL_VARS = [
  '--bg:#04080D', '--bg2:#071018', '--sidebar:#050B11', '--sidebar2:#091520',
  '--card:#08121B', '--card2:#0B1926', '--well:#040A10', '--popover:#0E2030',
  '--input:#050C13', '--border:#133B4D', '--card-edge:#00B8D4', '--ink:#00F0FF',
  '--text:#D8F8FF', '--muted:#5E95A8',
  '--primary:#00F0FF', '--primary2:#00FF9D', '--on-primary:#031017',
  '--primary-hi:transparent', '--primary-lo:transparent',
  '--peri-bg:#00FF9D', '--peri-hi:transparent', '--peri-lo:transparent',
  '--key-bg:#0A1A26', '--key-hi:transparent', '--key-lo:transparent',
  '--star:#FCEE0A', '--good:#00FF9D', '--warn:#FCEE0A', '--bad:#FF2A6D', '--info:#00F0FF',
  '--pixel-shadow:rgba(0, 240, 255, 0.15)',
  '--bar-track:#040A0F', '--bar-gap:rgba(4, 10, 15, 0.92)', '--pip-empty:rgba(0, 240, 255, 0.14)',
  '--dialog-hdr:rgba(0, 240, 255, 0.12)', '--dialog-div:rgba(0, 240, 255, 0.35)',
  '--code:#03070B', '--code-text:#7AF8FF', '--roselia-text:#00F0FF',
  '--starfield:linear-gradient(rgba(0, 240, 255, 0.065) 1px, transparent 1px), linear-gradient(90deg, rgba(0, 240, 255, 0.065) 1px, transparent 1px)',
  '--scene-opacity:0',
  'color-scheme:dark',
].join(';');

export function renderStyles() {
  const B = BAND_COLORS;
  return `
  :root, :root[data-skin="modern-glass"] { ${MODERN_GLASS_VARS}; }
  :root[data-skin="modern-light"] { ${MODERN_LIGHT_VARS}; }
  :root[data-skin="anime-diary"] { ${ANIME_DIARY_VARS}; }
  :root[data-skin="cyber-terminal"] { ${CYBER_TERMINAL_VARS}; }
  :root[data-skin="pixel-stage"] { ${PIXEL_STAGE_VARS}; }
  :root {
    --panel: var(--card2);
    --accent: var(--primary);
    --teal: var(--good);
    --rose: var(--bad);
    --px-crest: ${pxCssUrl('crest')};
    --px-lv999: ${pxCssUrl('badgeLv999')};
    --px-stage-badge: ${pxCssUrl('badgeStage')};
    --px-anon-badge: ${pxCssUrl('badgeAnon')};
    --px-chibi: ${pxCssUrl('chibiSheet')};
    --px-starbeat: ${pxCssUrl('starBeatSheet')};
    --px-scene: ${pxCssUrl('stageScene')};
    --px-lights: ${pxCssUrl('stageLights')};
    --px-tail: ${pxCssUrl('tail')};
    --px-heart: ${pxCssUrl('heart')};
    --px-star: ${pxCssUrl('star')};
    --band-strip: repeating-linear-gradient(90deg,
      ${B.popipa} 0 18px, ${B.hhw} 18px 36px, ${B.pasupare} 36px 54px,
      ${B.morfonica} 54px 72px, ${B.roselia} 72px 90px, ${B.mujica} 90px 108px);
    --dither-line:
      linear-gradient(45deg, rgba(144, 165, 255, 0.42) 25%, transparent 25%),
      linear-gradient(-45deg, rgba(144, 165, 255, 0.42) 25%, transparent 25%),
      linear-gradient(45deg, transparent 75%, rgba(101, 248, 238, 0.30) 75%),
      linear-gradient(-45deg, transparent 75%, rgba(255, 137, 179, 0.30) 75%);
    --font: "Microsoft YaHei UI", "PingFang SC", "Segoe UI", sans-serif;
    --pixel-font: "Cascadia Mono", Consolas, "DejaVu Sans Mono", "Microsoft YaHei UI", monospace;
  }
  * { box-sizing: border-box; }
  html, body { height: 100%; margin: 0; }
  body {
    color: var(--text); font-family: var(--font); font-size: 13px; line-height: 1.5;
    background-color: var(--bg);
    background-image: var(--starfield);
    background-repeat: repeat;
  }
  ::selection { background: rgba(144, 165, 255, 0.42); color: inherit; }
  a { color: var(--info); }

  /* ---------- Crisp 8-Bit Scrollbars (from Antigravity-Starport.css) ---------- */
  ::-webkit-scrollbar { width: 10px; height: 10px; }
  ::-webkit-scrollbar-track { background: transparent; }
  ::-webkit-scrollbar-thumb { background: var(--card-edge); border-radius: 0 !important; border: 2px solid var(--bg); }
  ::-webkit-scrollbar-thumb:hover { background: var(--primary2); }

  /* ---------- Pixel Icons vs Non-Pixel Skin Vector Glyphs ---------- */
  .px-ico {
    display: inline-block; width: 16px; height: 16px; flex-shrink: 0;
    image-rendering: pixelated; image-rendering: crisp-edges;
    background-repeat: no-repeat; background-position: center; background-size: contain;
    vertical-align: -3px;
  }
  .px-ico.sm { width: 14px; height: 14px; vertical-align: -2px; }
  .ui-glyph { display: inline-block; font-style: normal; font-weight: 800; line-height: 1; flex-shrink: 0; }
  :root[data-skin="pixel-stage"] .ui-glyph { display: none !important; }
  :root:not([data-skin="pixel-stage"]) .px-ico { display: none !important; }
  :root:not([data-skin="pixel-stage"]) .only-pixel { display: none !important; }
  :root:not([data-skin="anime-diary"]) .only-anime { display: none !important; }
  :root:not([data-skin="cyber-terminal"]) .only-cyber { display: none !important; }
  :root:not([data-skin="modern-glass"]):not([data-skin="modern-light"]) .only-modern { display: none !important; }

  /* ---------- Shell & Pixel Starport Sidebar ---------- */
  .shell { display: grid; grid-template-columns: 256px 1fr; height: 100vh; overflow: hidden; }
  .sidebar {
    position: relative; display: flex; flex-direction: column; gap: 5px; padding: 14px 12px 12px;
    background-color: var(--sidebar); background-image: var(--starfield);
    border-right: 2px solid var(--border); box-shadow: 2px 0 0 var(--ink); overflow-y: auto; z-index: 3;
  }
  .brand { position: relative; padding: 4px 4px 14px; margin-bottom: 6px; }
  .brand-top { display: flex; align-items: center; gap: 10px; }
  .logo {
    width: 38px; height: 38px; flex-shrink: 0; display: grid; place-items: center;
    background-color: var(--sidebar2); border: 2px solid var(--ink);
    box-shadow: inset 2px 2px var(--key-hi), inset -2px -2px var(--key-lo), 2px 2px 0 var(--pixel-shadow);
  }
  .logo-star {
    width: 26px; height: 26px; background: var(--px-crest) center/contain no-repeat;
    image-rendering: pixelated; filter: drop-shadow(0 0 5px rgba(255, 137, 179, 0.55));
  }
  .brand-title { font-family: var(--pixel-font); font-weight: 800; font-size: 14px; line-height: 1.2; letter-spacing: .02em; text-shadow: 2px 2px 0 var(--pixel-shadow); }
  .brand-title .bang { color: var(--primary); }
  .brand-meta { display: flex; align-items: center; justify-content: space-between; margin-top: 8px; gap: 6px; }
  .brand-sub { font-family: var(--pixel-font); font-size: 10.5px; color: var(--muted); letter-spacing: .04em; text-transform: uppercase; }
  .lv-plate { width: 86px; height: 15px; background: var(--px-lv999) right center/contain no-repeat; image-rendering: pixelated; flex-shrink: 0; }
  /* Bayer 4x4 pixel dither divider below brand header */
  .brand::after, .dither-hr {
    content: ""; display: block; height: 4px; width: 100%;
    background-image: var(--dither-line);
    background-size: 4px 4px; background-position: 0 0, 0 2px, 2px -2px, -2px 0;
  }
  .brand::after { position: absolute; left: 0; right: 0; bottom: 0; }
  .dither-hr { margin: 10px 0; border: 0; }

  /* Segmented 5-band pixel penlight gauge strip */
  .penlights { display: grid; grid-template-columns: repeat(5, 1fr); gap: 4px; padding: 0 2px 8px; }
  .penlights i {
    height: 6px; background: var(--c); border: 1px solid var(--ink);
    box-shadow: inset 0 2px 0 rgba(255,255,255,.55), 1px 1px 0 var(--pixel-shadow);
    animation: pip-pulse 2.6s steps(4) infinite;
  }
  .penlights i:nth-child(2) { animation-delay: .3s; } .penlights i:nth-child(3) { animation-delay: .6s; }
  .penlights i:nth-child(4) { animation-delay: .9s; } .penlights i:nth-child(5) { animation-delay: 1.2s; }

  /* Tactile Pixel RPG Navigation Rows */
  .nav-btn {
    --band: var(--primary2); position: relative; display: flex; align-items: center; gap: 10px; width: 100%;
    border-radius: 0 !important; background-color: var(--sidebar2); color: var(--text);
    border: 1px solid var(--border);
    box-shadow: inset 3px 0 0 var(--band), 2px 2px 0 var(--pixel-shadow);
    padding: 8px 10px 8px 12px; cursor: pointer; text-align: left; font: inherit; font-size: 12.5px; font-weight: 700;
  }
  .nav-btn:hover { background-color: var(--popover); border-color: var(--card-edge); filter: brightness(1.1); }
  .nav-btn:active { translate: 0 1px; }
  .nav-btn.active {
    background-color: var(--popover); color: #FFFFFF;
    border-color: var(--card-edge);
    box-shadow: inset 4px 0 0 var(--band), 0 -1px 0 var(--card-edge), 0 1px 0 var(--card-edge), 3px 3px 0 var(--pixel-shadow);
  }
  [data-theme="light"] .nav-btn.active { color: var(--text); background-color: #DCD7F2; }
  .nav-btn.active::after {
    content: "▶"; margin-left: auto; font-family: var(--pixel-font); font-size: 10px; color: var(--band);
  }

  /* Sidebar Footer + Animated Chibi Stage Corner */
  .side-footer { margin-top: auto; padding-top: 12px; position: relative; display: flex; flex-direction: column; gap: 6px; }
  .side-footer::before {
    content: ""; position: absolute; left: 0; right: 0; top: 0; height: 4px;
    background-image: var(--dither-line); background-size: 4px 4px; background-position: 0 0, 0 2px, 2px -2px, -2px 0;
  }
  .mascot-stage {
    display: flex; align-items: flex-end; justify-content: space-between;
    padding: 4px 4px 2px; min-height: 68px; position: relative; cursor: pointer;
  }
  .mascot-stage:hover .chibi-sprite { filter: drop-shadow(0 0 6px rgba(255, 136, 164, 0.65)) drop-shadow(2px 3px 0 var(--pixel-shadow)); }
  .chibi-sprite {
    width: 64px; height: 64px; flex-shrink: 0; image-rendering: pixelated; image-rendering: crisp-edges;
    background: var(--px-chibi) 0 0 / 512px 64px no-repeat;
    filter: drop-shadow(2px 3px 0 var(--pixel-shadow));
    animation: chibi-sheet 1.36s steps(8) infinite;
  }
  .starbeat-sprite {
    width: 34px; height: 34px; flex-shrink: 0; image-rendering: pixelated; image-rendering: crisp-edges;
    background: var(--px-starbeat) 0 0 / 272px 34px no-repeat;
    animation: starbeat-sheet 1.28s steps(8) infinite, bob-slow 2.8s ease-in-out infinite;
  }
  .mascot-caption {
    font-family: var(--pixel-font); font-size: 10px; color: var(--muted); line-height: 1.35; min-width: 0;
  }
  .mascot-caption b { color: var(--primary); display: block; font-size: 11px; margin-top: 3px; font-family: var(--font); }
  .anon-plate {
    display: block; width: 82px; height: 14px;
    background: var(--px-anon-badge) left center/contain no-repeat; image-rendering: pixelated;
  }

  .pill {
    display: flex; align-items: center; gap: 8px; font-family: var(--pixel-font); font-size: 11px; font-weight: 700;
    padding: 5px 9px; border-radius: 0 !important; background: var(--bar-track); color: var(--text);
    box-shadow: 0 -1px 0 var(--card-edge), 0 1px 0 var(--card-edge), -1px 0 0 var(--card-edge), 1px 0 0 var(--card-edge), 2px 2px 0 var(--pixel-shadow);
    overflow: hidden; white-space: nowrap; text-overflow: ellipsis;
  }
  .dot { width: 8px; height: 8px; border-radius: 0 !important; background: var(--warn); flex-shrink: 0; box-shadow: 0 0 0 1px var(--ink); }
  .dot.ok { background: var(--good); box-shadow: 0 0 0 1px var(--ink), 0 0 8px var(--good); }
  .dot.err { background: var(--bad); box-shadow: 0 0 0 1px var(--ink); }

  /* ---------- Main Stage Viewport + Panoramic Pixel Harbor Skyline ---------- */
  .main { display: flex; flex-direction: column; overflow: hidden; position: relative; isolation: isolate; }
  .main::before, .main::after {
    content: ""; position: absolute; left: 0; right: 0; bottom: 0; height: 176px;
    pointer-events: none; z-index: -1; image-rendering: pixelated; image-rendering: crisp-edges;
    background-repeat: repeat-x; background-position: center bottom; background-size: 768px 176px;
    opacity: var(--scene-opacity);
  }
  .main::before { background-image: var(--px-scene); }
  .main::after { background-image: var(--px-lights); animation: port-twinkle 4.8s steps(4) infinite; }

  .stage-strip { height: 4px; background: var(--band-strip); border-bottom: 1px solid var(--ink); flex-shrink: 0; }
  .topbar {
    display: flex; align-items: center; justify-content: space-between; gap: 10px; flex-wrap: wrap;
    padding: 9px 18px; border-bottom: 2px solid var(--border); box-shadow: 0 2px 0 var(--ink);
    background-color: var(--sidebar); z-index: 2;
  }
  .topbar-left, .row { display: flex; gap: 8px; align-items: center; flex-wrap: wrap; }
  .content { flex: 1; overflow-y: auto; padding: 18px 22px 64px; position: relative; z-index: 1; }
  .tab { display: none; }
  .tab.active { display: block; }

  .page-title {
    display: flex; align-items: center; gap: 10px; margin: 0 0 14px;
    padding-bottom: 8px; position: relative;
  }
  .page-title::after {
    content: ""; position: absolute; left: 0; right: 0; bottom: 0; height: 4px;
    background-image: var(--dither-line); background-size: 4px 4px; background-position: 0 0, 0 2px, 2px -2px, -2px 0;
  }
  .page-title h2 {
    margin: 0; font-size: 17px; font-weight: 900; letter-spacing: .03em;
    text-shadow: 2px 2px 0 var(--pixel-shadow); display: inline-flex; align-items: center; gap: 8px;
  }
  .page-title .sub {
    font-family: var(--pixel-font); font-size: 11px; font-weight: 800; letter-spacing: .1em;
    padding: 2px 8px; background: var(--bar-track); color: var(--info);
    box-shadow: 0 -1px 0 var(--card-edge), 0 1px 0 var(--card-edge), -1px 0 0 var(--card-edge), 1px 0 0 var(--card-edge);
  }

  /* ---------- 9-Slice Pixel RPG Panels & KPI Gauges ---------- */
  .grid2 { display: grid; grid-template-columns: repeat(auto-fit, minmax(320px, 1fr)); gap: 16px; }
  .kpi-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(172px, 1fr)); gap: 12px; margin-bottom: 16px; }
  .kpi {
    --band: var(--primary2); position: relative; padding: 10px 12px 10px 14px;
    border-radius: 0 !important; background-color: var(--card); background-clip: padding-box;
    border: 8px solid transparent; border-image: var(--frame-panel) 4 stretch;
    box-shadow: 4px 5px 0 var(--pixel-shadow);
  }
  .kpi::before {
    content: ""; position: absolute; left: 0; top: 0; bottom: 0; width: 4px; background: var(--band);
  }
  .kpi .v { font-family: var(--pixel-font); font-size: 21px; font-weight: 900; font-variant-numeric: tabular-nums; color: var(--text); text-shadow: 2px 2px 0 var(--pixel-shadow); }
  .kpi .l { font-size: 11.5px; color: var(--muted); margin-top: 3px; font-weight: 700; display: flex; align-items: center; gap: 5px; }
  .kpi .l::before { content: ""; width: 8px; height: 8px; background: var(--px-star) center/contain no-repeat; image-rendering: pixelated; }
  .kpi .mini-gauge {
    margin-top: 7px; height: 5px; background: var(--bar-track); border: 1px solid var(--border);
    background-image:
      repeating-linear-gradient(90deg, transparent 0 6px, var(--bar-gap) 6px 8px),
      linear-gradient(90deg, var(--band), var(--primary));
  }

  .card {
    --band: var(--primary2); position: relative; border-radius: 0 !important;
    background-color: var(--card); background-clip: padding-box;
    border: 8px solid transparent; border-image: var(--frame-panel) 4 stretch;
    padding: 14px 16px; margin-bottom: 16px; box-shadow: 4px 5px 0 var(--pixel-shadow);
  }
  .card.pink-frame { border-image-source: var(--frame-pink); }
  .card h3 {
    margin: 0 0 12px; padding-bottom: 8px; border-bottom: 2px dashed var(--border);
    font-size: 13.5px; font-weight: 800; color: var(--text);
    display: flex; align-items: center; justify-content: space-between; gap: 8px; flex-wrap: wrap;
  }
  .card h3 > span:first-child, .card h3.t { display: inline-flex; align-items: center; gap: 8px; }
  .card h3 > span:first-child::before, .card h3.t::before {
    content: ""; width: 12px; height: 12px; background: var(--px-star) center/contain no-repeat;
    image-rendering: pixelated; flex-shrink: 0;
  }

  /* ---------- Tactile Pixel Inputs, Sliders & Switches ---------- */
  input, textarea, select {
    width: 100%; border-radius: 0 !important; background: var(--input); color: var(--text);
    border: 2px solid var(--border); box-shadow: inset 2px 2px rgba(0, 0, 0, 0.28), 0 0 0 1px var(--ink);
    padding: 7px 10px; font-family: inherit; font-size: 12.5px; outline: none;
  }
  input:focus, textarea:focus, select:focus { border-color: var(--info); box-shadow: inset 2px 2px rgba(0,0,0,.28), 0 0 0 2px var(--info); }
  textarea { font-family: var(--pixel-font); line-height: 1.55; resize: vertical; }
  label.muted { font-weight: 700; }

  input[type="range"] { -webkit-appearance: none; appearance: none; padding: 0; height: 22px; border: 0; background: transparent; box-shadow: none; }
  input[type="range"]::-webkit-slider-runnable-track {
    height: 10px; border-radius: 0; background: var(--bar-track); border: 2px solid var(--card-edge);
    background-image: repeating-linear-gradient(90deg, #65F8EE 0 6px, var(--bar-gap) 6px 8px);
  }
  input[type="range"]::-webkit-slider-thumb {
    -webkit-appearance: none; width: 16px; height: 20px; margin-top: -7px; border-radius: 0;
    background: var(--primary); border: 2px solid var(--ink);
    box-shadow: inset 2px 2px var(--primary-hi), inset -2px -2px var(--primary-lo); cursor: pointer;
  }
  .range-row { display: flex; align-items: center; gap: 10px; }
  .range-row output {
    min-width: 48px; text-align: center; font-family: var(--pixel-font); font-weight: 800;
    color: var(--info); background: var(--bar-track); padding: 2px 6px;
    box-shadow: 0 -1px 0 var(--card-edge), 0 1px 0 var(--card-edge), -1px 0 0 var(--card-edge), 1px 0 0 var(--card-edge);
  }

  .switch { display: inline-flex; align-items: center; gap: 10px; font-size: 12.5px; font-weight: 700; cursor: pointer; user-select: none; padding: 4px 0; }
  .switch input {
    -webkit-appearance: none; appearance: none; width: 40px; height: 20px; padding: 0; border-radius: 0 !important;
    flex-shrink: 0; background: var(--bar-track); border: 2px solid var(--card-edge); box-shadow: 0 0 0 1px var(--ink);
    position: relative; cursor: pointer;
  }
  .switch input::after {
    content: ""; position: absolute; top: 2px; left: 2px; width: 12px; height: 12px;
    background: var(--muted); box-shadow: inset 1px 1px rgba(255,255,255,.45); transition: transform .12s steps(3);
  }
  .switch input:checked { background: #262044; border-color: var(--primary); }
  .switch input:checked::after { transform: translateX(20px); background: var(--primary); box-shadow: inset 2px 2px var(--primary-hi); }

  /* ---------- Tactile 3D Pixel Keycap Buttons (from Antigravity-Starport.css) ---------- */
  .btn, button.btn, a.btn {
    display: inline-flex; align-items: center; justify-content: center; gap: 6px; white-space: nowrap; text-decoration: none;
    border-radius: 0 !important; background-color: var(--primary); color: var(--on-primary);
    border: 2px solid var(--ink);
    box-shadow: inset 2px 2px var(--primary-hi), inset -3px -3px var(--primary-lo), 2px 3px 0 var(--pixel-shadow);
    padding: 6px 13px; cursor: pointer; font-family: inherit; font-weight: 800; font-size: 12px;
  }
  .btn:hover { filter: brightness(1.14); }
  .btn:active { translate: 0 2px; box-shadow: inset 2px 2px var(--primary-hi), inset -1px -1px var(--primary-lo), 0 1px 0 var(--pixel-shadow); }
  .btn.peri {
    background-color: var(--peri-bg); color: #0D1230;
    box-shadow: inset 2px 2px var(--peri-hi), inset -3px -3px var(--peri-lo), 2px 3px 0 var(--pixel-shadow);
  }
  .btn.sec {
    background-color: var(--key-bg); color: var(--text); border: 1px solid var(--ink);
    box-shadow: inset 2px 2px var(--key-hi), inset -2px -2px var(--key-lo), 2px 2px 0 var(--pixel-shadow);
  }
  .btn.danger {
    background-color: #3A1D36; color: #FF89B3; border: 1px solid var(--ink);
    box-shadow: inset 2px 2px #7A355D, inset -2px -2px #1F0D1E, 2px 2px 0 var(--pixel-shadow);
  }
  [data-theme="light"] .btn.danger { background-color: #FCE8F0; color: #C92358; box-shadow: inset 2px 2px #FFF, inset -2px -2px #E6B2C8, 2px 2px 0 var(--pixel-shadow); }
  .btn.sm { padding: 4px 10px; font-size: 11.5px; }
  .btn.mode-btn {
    background-color: #1F3D3A; color: #83E9BD; border: 2px solid var(--ink);
    box-shadow: inset 2px 2px #457D73, inset -2px -2px #102422, 2px 3px 0 var(--pixel-shadow);
  }
  [data-theme="light"] .btn.mode-btn {
    background-color: #DFF7EE; color: #0F7A58;
    box-shadow: inset 2px 2px #FFFFFF, inset -2px -2px #9FDAC5, 2px 3px 0 var(--pixel-shadow);
  }
  :root[data-ui-mode="pro"] .btn.mode-btn {
    background-color: #282B54; color: #9FB0FF;
    box-shadow: inset 2px 2px #565E9E, inset -2px -2px #151733, 2px 3px 0 var(--pixel-shadow);
  }
  [data-theme="light"][data-ui-mode="pro"] .btn.mode-btn {
    background-color: #E3E6FA; color: #3D4CB8;
    box-shadow: inset 2px 2px #FFFFFF, inset -2px -2px #B4BCEB, 2px 3px 0 var(--pixel-shadow);
  }

  /* ---------- Simple vs Detailed (简洁 / 详细) One-Click Mode Rules ---------- */
  :root[data-ui-mode="simple"] .pro-only,
  :root[data-ui-mode="simple"] .lbl-pro { display: none !important; }
  :root[data-ui-mode="pro"] .simple-only,
  :root[data-ui-mode="pro"] .lbl-simple { display: none !important; }
  :root[data-ui-mode="simple"] .persona-grid { grid-template-columns: 1fr !important; }
  :root[data-ui-mode="simple"] .sc-grid .sc-item.ok { display: none !important; }
  :root[data-ui-mode="simple"] .sc-grid:not(:has(.sc-item:not(.ok))) { display: none !important; }

  .guide-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 12px; margin-top: 10px; }
  .guide-step {
    padding: 10px 12px; background: var(--card2); border: 2px solid var(--border);
    box-shadow: inset 4px 0 0 var(--c, var(--primary)), 2px 2px 0 var(--pixel-shadow);
  }
  .guide-step b { display: block; font-size: 13px; margin-bottom: 4px; color: var(--text); }
  .preset-bar {
    display: flex; align-items: center; gap: 8px; flex-wrap: wrap;
    padding: 9px 11px; margin-top: 10px; background: var(--well); border: 2px dashed var(--card-edge);
  }
  .skin-select {
    width: auto; min-width: 158px; padding: 5px 9px; font-size: 12px; font-weight: 800;
    background: var(--key-bg); color: var(--text); border: 2px solid var(--ink); cursor: pointer;
    box-shadow: inset 2px 2px var(--key-hi), inset -2px -2px var(--key-lo), 2px 2px 0 var(--pixel-shadow);
  }
  .skin-bar { display: flex; flex-wrap: wrap; gap: 8px; margin-top: 8px; }
  .skin-pill {
    display: inline-flex; align-items: center; gap: 7px; padding: 6px 11px; cursor: pointer;
    background: var(--card2); color: var(--text); border: 2px solid var(--border); font-size: 12px; font-weight: 800;
    box-shadow: 2px 2px 0 var(--pixel-shadow);
  }
  .skin-pill:hover { border-color: var(--primary); filter: brightness(1.08); }
  .skin-pill.active { border-color: var(--primary); background: var(--popover); box-shadow: inset 0 0 0 1px var(--primary), 2px 3px 0 var(--pixel-shadow); }
  .skin-dot { width: 10px; height: 10px; border: 1px solid var(--ink); flex-shrink: 0; }
  .speak-box {
    margin-top: 10px; padding: 10px 12px; background: var(--well); border: 2px solid var(--card-edge);
    box-shadow: inset 2px 2px rgba(0,0,0,.18);
  }
  .speak-head { display: flex; align-items: center; justify-content: space-between; gap: 8px; flex-wrap: wrap; margin-bottom: 8px; }
  .speak-grid { display: flex; flex-wrap: wrap; gap: 8px; }
  .speak-pill {
    display: inline-flex; align-items: center; gap: 8px; padding: 6px 11px; cursor: pointer; user-select: none;
    background: var(--card2); border: 2px solid var(--border); font-size: 12px; font-weight: 800;
    box-shadow: 2px 2px 0 var(--pixel-shadow);
  }
  .speak-pill.on { border-color: var(--good); background: var(--popover); }
  .speak-pill input { width: 16px; height: 16px; margin: 0; accent-color: var(--primary); box-shadow: none; cursor: pointer; }

  /* =========================================================================
     4 DISTINCT ARCHITECTURAL SKIN OVERRIDES (Geometry, Radii, Materials, Chrome)
     ========================================================================= */

  /* 1. Modern Fluent Glass (modern-glass & modern-light) — 100% pure & character-free */
  :root[data-skin="modern-glass"] body, :root[data-skin="modern-light"] body { background-repeat: no-repeat; background-attachment: fixed; }
  :root[data-skin="modern-glass"] .stage-strip, :root[data-skin="modern-light"] .stage-strip,
  :root[data-skin="modern-glass"] .penlights, :root[data-skin="modern-light"] .penlights,
  :root[data-skin="modern-glass"] .brand-meta, :root[data-skin="modern-light"] .brand-meta,
  :root[data-skin="modern-glass"] .mascot-stage, :root[data-skin="modern-light"] .mascot-stage,
  :root[data-skin="modern-glass"] .anon-plate, :root[data-skin="modern-light"] .anon-plate,
  :root[data-skin="modern-glass"] .page-title .sub, :root[data-skin="modern-light"] .page-title .sub,
  :root[data-skin="modern-glass"] .main::before, :root[data-skin="modern-light"] .main::before,
  :root[data-skin="modern-glass"] .main::after, :root[data-skin="modern-light"] .main::after,
  :root[data-skin="modern-glass"] .bubble.out::after, :root[data-skin="modern-light"] .bubble.out::after { display: none !important; }
  :root:not([data-skin="pixel-stage"]) .thought-box::after { display: none !important; }
  :root:not([data-skin="pixel-stage"]) .speaker,
  :root:not([data-skin="pixel-stage"]) .bubble .who {
    background-image: none !important; padding: 0 12px !important; border-bottom: 1px solid var(--border) !important;
  }
  :root:not([data-skin="pixel-stage"]) .toast::before {
    background: var(--primary) !important; width: 8px; height: 8px; border-radius: 50%;
  }
  :root:not([data-skin="pixel-stage"]) .thought-box,
  :root:not([data-skin="pixel-stage"]) .trace-list,
  :root:not([data-skin="pixel-stage"]) .feed,
  :root:not([data-skin="pixel-stage"]) .qr-stage {
    border-image: none !important; border: 1.5px solid var(--border) !important;
  }
  :root[data-skin="modern-glass"] .thought-box, :root[data-skin="modern-light"] .thought-box,
  :root[data-skin="modern-glass"] .trace-list, :root[data-skin="modern-light"] .trace-list,
  :root[data-skin="modern-glass"] .feed, :root[data-skin="modern-light"] .feed,
  :root[data-skin="modern-glass"] .qr-stage, :root[data-skin="modern-light"] .qr-stage {
    border-radius: 14px !important; box-shadow: 0 6px 20px var(--pixel-shadow) !important;
  }
  :root[data-skin="anime-diary"] .thought-box, :root[data-skin="anime-diary"] .trace-list,
  :root[data-skin="anime-diary"] .feed, :root[data-skin="anime-diary"] .qr-stage {
    border-radius: 18px !important; box-shadow: 0 6px 16px var(--pixel-shadow) !important;
  }
  :root[data-skin="modern-glass"] .sidebar, :root[data-skin="modern-light"] .sidebar { background-image: none; border-right: 1px solid var(--border); box-shadow: none; }
  :root[data-skin="modern-glass"] .topbar, :root[data-skin="modern-light"] .topbar { border-bottom: 1px solid var(--border); box-shadow: none; }
  :root[data-skin="modern-glass"] .logo, :root[data-skin="modern-light"] .logo { border-radius: 10px !important; border: 0; background: linear-gradient(135deg, var(--primary), var(--primary2)); box-shadow: 0 4px 12px var(--pixel-shadow); }
  :root[data-skin="modern-glass"] .brand-title, :root[data-skin="modern-light"] .brand-title,
  :root[data-skin="modern-glass"] .page-title h2, :root[data-skin="modern-light"] .page-title h2,
  :root[data-skin="modern-glass"] .kpi .v, :root[data-skin="modern-light"] .kpi .v { font-family: var(--font); text-shadow: none; }
  :root[data-skin="modern-glass"] .brand::after, :root[data-skin="modern-light"] .brand::after,
  :root[data-skin="modern-glass"] .side-footer::before, :root[data-skin="modern-light"] .side-footer::before,
  :root[data-skin="modern-glass"] .page-title::after, :root[data-skin="modern-light"] .page-title::after,
  :root[data-skin="modern-glass"] .dither-hr, :root[data-skin="modern-light"] .dither-hr { height: 1px; background: var(--border); }
  :root[data-skin="modern-glass"] .card, :root[data-skin="modern-light"] .card,
  :root[data-skin="modern-glass"] .kpi, :root[data-skin="modern-light"] .kpi,
  :root[data-skin="modern-glass"] .member-card, :root[data-skin="modern-light"] .member-card,
  :root[data-skin="modern-glass"] .bubble, :root[data-skin="modern-light"] .bubble,
  :root[data-skin="modern-glass"] .modal, :root[data-skin="modern-light"] .modal,
  :root[data-skin="modern-glass"] .toast, :root[data-skin="modern-light"] .toast,
  :root[data-skin="modern-glass"] pre.code, :root[data-skin="modern-light"] pre.code {
    border-image: none !important; border: 1px solid var(--border) !important; border-radius: 14px !important;
    box-shadow: 0 8px 26px var(--pixel-shadow) !important;
  }
  :root[data-skin="modern-glass"] .card h3, :root[data-skin="modern-light"] .card h3 { border-bottom: 1px solid var(--border); }
  :root[data-skin="modern-glass"] .card h3 > span:first-child::before, :root[data-skin="modern-light"] .card h3 > span:first-child::before,
  :root[data-skin="modern-glass"] .kpi .l::before, :root[data-skin="modern-light"] .kpi .l::before {
    width: 8px; height: 8px; border-radius: 50%; background: var(--band, var(--primary));
  }
  :root[data-skin="modern-glass"] .kpi::before, :root[data-skin="modern-light"] .kpi::before { display: none; }
  :root[data-skin="modern-glass"] .kpi .mini-gauge, :root[data-skin="modern-light"] .kpi .mini-gauge { border-radius: 99px; border: 0; background: linear-gradient(90deg, var(--band), var(--primary)); }
  :root[data-skin="modern-glass"] .btn, :root[data-skin="modern-light"] .btn,
  :root[data-skin="modern-glass"] .skin-select, :root[data-skin="modern-light"] .skin-select {
    border-radius: 9px !important; border: 1px solid transparent !important; box-shadow: 0 2px 8px var(--pixel-shadow) !important;
  }
  :root[data-skin="modern-glass"] .btn.sec, :root[data-skin="modern-light"] .btn.sec,
  :root[data-skin="modern-glass"] .skin-select, :root[data-skin="modern-light"] .skin-select { border-color: var(--border) !important; box-shadow: none !important; }
  :root[data-skin="modern-glass"] .nav-btn, :root[data-skin="modern-light"] .nav-btn {
    border-radius: 9px !important; background: transparent; border: 1px solid transparent; box-shadow: none !important;
  }
  :root[data-skin="modern-glass"] .nav-btn.active, :root[data-skin="modern-light"] .nav-btn.active {
    background: var(--popover); border-color: var(--border); box-shadow: inset 3px 0 0 var(--band) !important;
  }
  :root[data-skin="modern-glass"] input, :root[data-skin="modern-light"] input,
  :root[data-skin="modern-glass"] select, :root[data-skin="modern-light"] select,
  :root[data-skin="modern-glass"] textarea, :root[data-skin="modern-light"] textarea,
  :root[data-skin="modern-glass"] .pill, :root[data-skin="modern-light"] .pill,
  :root[data-skin="modern-glass"] .guide-step, :root[data-skin="modern-light"] .guide-step,
  :root[data-skin="modern-glass"] .preset-bar, :root[data-skin="modern-light"] .preset-bar,
  :root[data-skin="modern-glass"] .speak-box, :root[data-skin="modern-light"] .speak-box,
  :root[data-skin="modern-glass"] .speak-pill, :root[data-skin="modern-light"] .speak-pill,
  :root[data-skin="modern-glass"] .skin-pill, :root[data-skin="modern-light"] .skin-pill,
  :root[data-skin="modern-glass"] .fact-row, :root[data-skin="modern-light"] .fact-row,
  :root[data-skin="modern-glass"] .subtabs, :root[data-skin="modern-light"] .subtabs,
  :root[data-skin="modern-glass"] .subtab, :root[data-skin="modern-light"] .subtab {
    border-radius: 9px !important; box-shadow: none !important; border-width: 1px !important;
  }
  :root[data-skin="modern-glass"] .tag, :root[data-skin="modern-light"] .tag,
  :root[data-skin="modern-glass"] .dot, :root[data-skin="modern-light"] .dot,
  :root[data-skin="modern-glass"] .avatar-chip, :root[data-skin="modern-light"] .avatar-chip { border-radius: 8px !important; box-shadow: none !important; }
  :root[data-skin="modern-glass"] .switch input, :root[data-skin="modern-light"] .switch input { width: 38px !important; height: 20px !important; border-radius: 999px !important; border: 1px solid var(--card-edge) !important; box-shadow: none !important; }
  :root[data-skin="modern-glass"] .switch input::after, :root[data-skin="modern-light"] .switch input::after { width: 14px; height: 14px; border-radius: 50% !important; top: 2px; left: 2px; background: #FFF; }
  :root[data-skin="modern-glass"] .switch input:checked, :root[data-skin="modern-light"] .switch input:checked { background: var(--primary) !important; border-color: var(--primary) !important; }
  :root[data-skin="modern-glass"] .switch input:checked::after, :root[data-skin="modern-light"] .switch input:checked::after { transform: translateX(18px); background: #FFF !important; box-shadow: none !important; }

  /* 2. Pastel Anime Pop / Sticker Notebook (anime-diary) */
  :root[data-skin="anime-diary"] body { background-size: 22px 22px; background-position: 0 0, 11px 11px; }
  :root[data-skin="anime-diary"] .penlights, :root[data-skin="anime-diary"] .brand-meta,
  :root[data-skin="anime-diary"] .main::before, :root[data-skin="anime-diary"] .main::after,
  :root[data-skin="anime-diary"] .bubble.out::after { display: none !important; }
  :root[data-skin="anime-diary"] .sidebar { background-image: none; border-right: 2px dashed var(--border); box-shadow: none; }
  :root[data-skin="anime-diary"] .topbar { border-bottom: 2px dashed var(--border); box-shadow: none; }
  :root[data-skin="anime-diary"] .logo { border-radius: 14px !important; border: 2px solid var(--card-edge); box-shadow: none; }
  :root[data-skin="anime-diary"] .brand-title, :root[data-skin="anime-diary"] .page-title h2, :root[data-skin="anime-diary"] .kpi .v { font-family: var(--font); text-shadow: none; }
  :root[data-skin="anime-diary"] .brand::after, :root[data-skin="anime-diary"] .side-footer::before, :root[data-skin="anime-diary"] .page-title::after { height: 0; border-bottom: 2px dashed var(--border); background: none; }
  :root[data-skin="anime-diary"] .card, :root[data-skin="anime-diary"] .kpi, :root[data-skin="anime-diary"] .member-card,
  :root[data-skin="anime-diary"] .bubble, :root[data-skin="anime-diary"] .modal, :root[data-skin="anime-diary"] .toast, :root[data-skin="anime-diary"] pre.code {
    border-image: none !important; border: 2px solid var(--border) !important; border-radius: 20px !important;
    box-shadow: 0 7px 18px var(--pixel-shadow) !important;
  }
  :root[data-skin="anime-diary"] .btn, :root[data-skin="anime-diary"] .skin-select,
  :root[data-skin="anime-diary"] .speak-pill, :root[data-skin="anime-diary"] .skin-pill,
  :root[data-skin="anime-diary"] .tag, :root[data-skin="anime-diary"] .subtab {
    border-radius: 999px !important; border: 1.5px solid var(--card-edge) !important; box-shadow: 0 3px 9px var(--pixel-shadow) !important;
  }
  :root[data-skin="anime-diary"] .nav-btn, :root[data-skin="anime-diary"] .pill,
  :root[data-skin="anime-diary"] input, :root[data-skin="anime-diary"] select, :root[data-skin="anime-diary"] textarea,
  :root[data-skin="anime-diary"] .guide-step, :root[data-skin="anime-diary"] .speak-box, :root[data-skin="anime-diary"] .preset-bar {
    border-radius: 14px !important; box-shadow: none !important;
  }
  :root[data-skin="anime-diary"] .avatar-chip, :root[data-skin="anime-diary"] .dot { border-radius: 50% !important; box-shadow: none !important; }
  :root[data-skin="anime-diary"] .switch input { width: 38px !important; height: 20px !important; border-radius: 999px !important; box-shadow: none !important; }
  :root[data-skin="anime-diary"] .switch input::after { width: 14px; height: 14px; border-radius: 50% !important; background: #FFF; }
  :root[data-skin="anime-diary"] .switch input:checked { background: var(--primary) !important; }
  :root[data-skin="anime-diary"] .switch input:checked::after { transform: translateX(18px); background: #FFF !important; box-shadow: none !important; }

  /* 3. Cyberpunk Mecha HUD / Geek Terminal (cyber-terminal) */
  :root[data-skin="cyber-terminal"] body { background-size: 24px 24px; font-family: var(--pixel-font); }
  :root[data-skin="cyber-terminal"] button, :root[data-skin="cyber-terminal"] input, :root[data-skin="cyber-terminal"] select { font-family: var(--pixel-font); }
  :root[data-skin="cyber-terminal"] .penlights, :root[data-skin="cyber-terminal"] .lv-plate, :root[data-skin="cyber-terminal"] .anon-plate,
  :root[data-skin="cyber-terminal"] .main::before, :root[data-skin="cyber-terminal"] .main::after,
  :root[data-skin="cyber-terminal"] .bubble.out::after { display: none !important; }
  :root[data-skin="cyber-terminal"] .sidebar { background-image: none; border-right: 1px solid var(--card-edge); box-shadow: 0 0 18px rgba(0, 240, 255, 0.08); }
  :root[data-skin="cyber-terminal"] .topbar { border-bottom: 1px solid var(--card-edge); box-shadow: none; }
  :root[data-skin="cyber-terminal"] .brand::after, :root[data-skin="cyber-terminal"] .side-footer::before, :root[data-skin="cyber-terminal"] .page-title::after { height: 1px; background: linear-gradient(90deg, var(--primary), transparent); }
  :root[data-skin="cyber-terminal"] .card, :root[data-skin="cyber-terminal"] .kpi, :root[data-skin="cyber-terminal"] .member-card,
  :root[data-skin="cyber-terminal"] pre.code, :root[data-skin="cyber-terminal"] .modal, :root[data-skin="cyber-terminal"] .toast, :root[data-skin="cyber-terminal"] .bubble {
    border-image: none !important; border: 1px solid var(--card-edge) !important;
    clip-path: polygon(0 0, calc(100% - 14px) 0, 100% 14px, 100% 100%, 14px 100%, 0 calc(100% - 14px));
    box-shadow: inset 0 0 22px rgba(0, 240, 255, 0.06) !important;
  }
  :root[data-skin="cyber-terminal"] .btn, :root[data-skin="cyber-terminal"] .skin-select, :root[data-skin="cyber-terminal"] .skin-pill, :root[data-skin="cyber-terminal"] .speak-pill {
    box-shadow: none !important; border: 1px solid var(--card-edge) !important;
    clip-path: polygon(0 0, calc(100% - 8px) 0, 100% 8px, 100% 100%, 8px 100%, 0 calc(100% - 8px));
  }

  /* ---------- Pixel Badges, Chips & 20-Segment RPG Blood/Voltage Bars ---------- */
  .tag {
    display: inline-flex; align-items: center; gap: 4px; font-family: var(--pixel-font);
    font-size: 10.5px; font-weight: 800; padding: 1px 7px; border-radius: 0 !important;
    background: var(--bar-track); color: var(--c, var(--primary2));
    box-shadow: 0 -1px 0 var(--c, var(--card-edge)), 0 1px 0 var(--c, var(--card-edge)), -1px 0 0 var(--c, var(--card-edge)), 1px 0 0 var(--c, var(--card-edge));
    white-space: nowrap;
  }
  .tag.teal { --c: var(--good); } .tag.amber { --c: var(--warn); } .tag.rose { --c: var(--bad); } .tag.blue { --c: var(--info); } .tag.pink { --c: var(--primary); }
  .muted { color: var(--muted); font-size: 12px; }
  .mt8 { margin-top: 8px; } .mt12 { margin-top: 12px; }

  /* 8-Bit 20-Segment RPG HP / Live Voltage Gauge (direct Starport craft) */
  .bar {
    height: 18px; border-radius: 0 !important; background: var(--bar-track);
    border: 2px solid var(--card-edge); padding: 2px; margin: 6px 0 10px;
    box-shadow: 0 0 0 1px var(--ink), inset 0 2px 0 rgba(0,0,0,.38), 2px 2px 0 var(--pixel-shadow);
  }
  .bar > div {
    height: 100%; border-radius: 0 !important;
    background:
      repeating-linear-gradient(90deg, transparent 0px, transparent 8px, var(--bar-gap) 8px, var(--bar-gap) 10px),
      linear-gradient(90deg, #65F8EE 0%, #90A5FF 54%, #FF89B3 100%);
    box-shadow: inset 0 2px 0 rgba(255,255,255,.52), inset 0 -2px 0 rgba(10,9,18,.38);
    transition: width .25s steps(20);
  }
  .stars { font-family: var(--pixel-font); color: var(--star); letter-spacing: 2px; font-size: 13px; text-shadow: 1px 1px 0 var(--ink); }
  .stars .off { color: var(--border); }

  /* ---------- QQ Login Stage Frame ---------- */
  .qr-stage {
    position: relative; width: 248px; height: 248px; margin: 14px auto 10px; padding: 12px;
    border-radius: 0 !important; background: #FFFFFF; display: grid; place-items: center;
    border: 8px solid transparent; border-image: var(--frame-pink) 4 stretch;
    box-shadow: 5px 6px 0 var(--pixel-shadow);
  }
  .qr-stage img { width: 100%; height: 100%; object-fit: contain; image-rendering: pixelated; }
  .acct-pill {
    display: inline-flex; align-items: center; gap: 8px; padding: 4px 10px 4px 5px;
    border-radius: 0 !important; background: var(--key-bg); border: 1px solid var(--ink);
    box-shadow: inset 2px 2px var(--key-hi), inset -2px -2px var(--key-lo), 2px 2px 0 var(--pixel-shadow);
    color: var(--text); cursor: pointer; font: inherit; font-size: 12px; font-weight: 700;
  }
  .acct-pill:hover { filter: brightness(1.12); border-color: var(--primary); }
  .acct-avatar { width: 26px; height: 26px; border-radius: 0 !important; object-fit: cover; border: 2px solid var(--ink); }
  .grp-row {
    display: flex; align-items: center; justify-content: space-between; gap: 10px;
    padding: 8px 11px; border-radius: 0 !important; background: var(--card2);
    border: 2px solid var(--border); box-shadow: 2px 2px 0 var(--pixel-shadow); margin-bottom: 8px;
  }
  .grp-row.on { border-color: var(--good); box-shadow: inset 4px 0 0 var(--good), 2px 2px 0 var(--pixel-shadow); }

  /* ---------- 5-Layer Self-Check Pixel Matrix & Live Feed ---------- */
  .sc-head { display: flex; align-items: center; gap: 10px; flex-wrap: wrap; margin-bottom: 10px; }
  .sc-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(192px, 1fr)); gap: 10px; }
  .sc-item {
    --c: var(--muted); position: relative; padding: 10px 12px; border-radius: 0 !important;
    background: var(--card2); border: 2px solid var(--border);
    box-shadow: inset 4px 0 0 var(--c), 0 0 0 1px var(--ink), 2px 3px 0 var(--pixel-shadow);
  }
  .sc-item .lamp { display: inline-block; width: 9px; height: 9px; background: var(--c); box-shadow: 0 0 0 1px var(--ink), 0 0 8px var(--c); margin-right: 7px; vertical-align: 0; }
  .sc-item .t { font-weight: 800; font-size: 12.5px; }
  .sc-item .d { color: var(--muted); font-size: 11.5px; margin-top: 4px; word-break: break-all; }
  .sc-item.ok { --c: var(--good); } .sc-item.warn { --c: var(--warn); } .sc-item.action_required { --c: var(--star); } .sc-item.error, .sc-item.fail { --c: var(--bad); }

  .feed {
    max-height: 340px; overflow: auto; background: var(--code);
    border: 8px solid transparent; border-image: var(--frame-code) 4 stretch;
  }
  .feed-item { font-size: 12px; padding: 6px 10px; border-bottom: 1px dashed var(--border); display: flex; gap: 8px; align-items: baseline; }
  .feed-item:last-child { border-bottom: 0; }
  .feed-item .time { font-family: var(--pixel-font); color: var(--info); font-size: 11px; flex-shrink: 0; }
  .diag-chips { display: flex; flex-wrap: wrap; gap: 7px; margin-bottom: 10px; }
  details.raw > summary { cursor: pointer; color: var(--muted); font-family: var(--pixel-font); font-weight: 700; font-size: 12px; margin-bottom: 6px; }

  /* ---------- Traces & 9-Slice RPG Story Dialogue Windows ---------- */
  .trace-layout { display: grid; grid-template-columns: 332px 1fr; gap: 14px; min-height: calc(100vh - 175px); }
  .trace-list {
    background-color: var(--card); border: 8px solid transparent; border-image: var(--frame-panel) 4 stretch;
    overflow-y: auto; max-height: calc(100vh - 175px); box-shadow: 4px 5px 0 var(--pixel-shadow);
  }
  .trace-item { padding: 10px 12px; border-bottom: 1px dashed var(--border); cursor: pointer; }
  .trace-item:hover { background: var(--card2); }
  .trace-item.active {
    background: var(--popover);
    box-shadow: inset 4px 0 0 var(--info), inset 0 0 0 1px var(--card-edge);
  }
  .trace-meta { display: flex; justify-content: space-between; font-family: var(--pixel-font); font-size: 11px; color: var(--muted); gap: 6px; }
  .trace-title { margin-top: 4px; font-weight: 800; font-size: 12.5px; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }

  /* Exact Starport V4 9-slice RPG Dialogue Box with Header + LV.999 Plate + Pixel Speech Tail! */
  .thought-box {
    position: relative; border-radius: 0 !important; background-color: var(--card2); background-clip: padding-box;
    border: 8px solid transparent; border-image: var(--frame-dialog) 4 stretch;
    padding: 36px 14px 12px; margin: 10px 0 22px; white-space: pre-wrap;
    font-family: var(--pixel-font); font-size: 12px; line-height: 1.6; color: var(--code-text);
    box-shadow: 4px 5px 0 var(--pixel-shadow); overflow: visible;
  }
  .thought-box::after {
    content: ""; position: absolute; bottom: -19px; right: 22px; width: 20px; height: 15px;
    background: var(--px-tail) no-repeat; image-rendering: pixelated; pointer-events: none;
  }
  .speaker {
    position: absolute; top: 0; left: 0; right: 0; height: 27px;
    display: flex; align-items: center; padding: 0 96px 0 30px;
    font-family: var(--font); font-size: 11.5px; font-weight: 800; color: var(--text);
    background-color: var(--dialog-hdr);
    background-image: var(--px-heart), var(--px-lv999);
    background-repeat: no-repeat, no-repeat;
    background-size: 13px 13px, 78px 13px;
    background-position: 10px center, right 8px center;
    image-rendering: pixelated;
    border-bottom: 2px dotted var(--dialog-div);
  }

  .ctx-section { background: var(--card2); border: 2px solid var(--border); box-shadow: 2px 2px 0 var(--pixel-shadow); margin-bottom: 8px; }
  .ctx-head { padding: 7px 11px; background: var(--sidebar2); display: flex; justify-content: space-between; align-items: center; gap: 8px; cursor: pointer; font-family: var(--pixel-font); font-weight: 800; font-size: 12px; }
  .ctx-body { padding: 10px 12px; white-space: pre-wrap; font-family: var(--pixel-font); font-size: 12px; line-height: 1.5; color: var(--code-text); background: var(--code); max-height: 320px; overflow: auto; border-top: 1px dashed var(--border); }
  .tok-strip { display: flex; height: 14px; padding: 2px; gap: 2px; margin: 8px 0 10px; background: var(--bar-track); border: 2px solid var(--card-edge); box-shadow: 0 0 0 1px var(--ink); }
  .tok-legend { display: flex; flex-wrap: wrap; gap: 6px; margin-bottom: 10px; }

  pre.code {
    border-radius: 0 !important; background-color: var(--code); color: var(--code-text); background-clip: padding-box;
    border: 8px solid transparent; border-image: var(--frame-code) 4 stretch;
    padding: 10px 12px; overflow: auto; max-height: 280px; font-family: var(--pixel-font); font-size: 12px; line-height: 1.5; white-space: pre-wrap; margin: 0;
    box-shadow: 3px 4px 0 var(--pixel-shadow);
  }

  .subtabs { display: flex; gap: 5px; flex-wrap: wrap; margin-bottom: 12px; padding: 4px; background: var(--bar-track); border: 2px solid var(--border); width: fit-content; max-width: 100%; }
  .subtab {
    border-radius: 0 !important; background: var(--key-bg); border: 1px solid var(--ink); color: var(--muted);
    padding: 5px 12px; cursor: pointer; font: inherit; font-size: 12px; font-weight: 800;
    box-shadow: inset 1px 1px var(--key-hi), inset -1px -1px var(--key-lo);
  }
  .subtab:hover { color: var(--text); filter: brightness(1.1); }
  .subtab.active {
    background: var(--band, var(--primary)); color: #0D1026;
    box-shadow: inset 2px 2px rgba(255,255,255,.55), inset -2px -2px rgba(0,0,0,.35);
  }
  [data-theme="light"] .subtab.active { color: #FFFFFF; }

  /* ---------- Memory Cards & RPG Bubbles ---------- */
  .mem-pane { display: none; }
  .mem-pane.active { display: block; }
  .fact-row { padding: 10px 12px; border: 2px solid var(--border); background: var(--card2); box-shadow: 2px 3px 0 var(--pixel-shadow); margin-bottom: 8px; }
  .fact-row.hist { opacity: .6; border-style: dashed; }
  .member-card {
    position: relative; padding: 12px; background-color: var(--card2); background-clip: padding-box;
    border: 8px solid transparent; border-image: var(--frame-dialog) 4 stretch;
    box-shadow: 3px 4px 0 var(--pixel-shadow);
  }
  .avatar-chip {
    width: 32px; height: 32px; border-radius: 0 !important; display: grid; place-items: center;
    font-family: var(--pixel-font); font-weight: 900; color: #0D1026; flex-shrink: 0;
    border: 2px solid var(--ink); box-shadow: inset 2px 2px rgba(255,255,255,.45), 2px 2px 0 var(--pixel-shadow);
  }
  .inline-form { padding: 12px; border: 2px dashed var(--card-edge); margin-bottom: 12px; background: var(--well); }

  .chat { display: flex; flex-direction: column; gap: 16px; margin: 10px 0 18px; }
  .bubble {
    max-width: 80%; padding: 32px 14px 10px; border-radius: 0 !important; position: relative;
    font-size: 12.5px; white-space: pre-wrap; background-color: var(--card2); background-clip: padding-box;
    border: 8px solid transparent; border-image: var(--frame-dialog) 4 stretch;
    box-shadow: 4px 5px 0 var(--pixel-shadow);
  }
  .bubble.in { align-self: flex-start; }
  .bubble.out { align-self: flex-end; border-image-source: var(--frame-pink); }
  .bubble.out::after {
    content: ""; position: absolute; bottom: -19px; right: 18px; width: 20px; height: 15px;
    background: var(--px-tail) no-repeat; image-rendering: pixelated;
  }
  .bubble .who {
    position: absolute; top: 0; left: 0; right: 0; height: 24px;
    display: flex; align-items: center; padding: 0 78px 0 26px;
    font-family: var(--pixel-font); font-size: 11px; font-weight: 800; color: var(--text);
    background: var(--dialog-hdr) var(--px-star) 8px center / 12px 12px no-repeat;
    border-bottom: 2px dotted var(--dialog-div); image-rendering: pixelated;
  }

  /* ---------- Pixel RPG Modal & Toast ---------- */
  .modal-back { position: fixed; inset: 0; z-index: 100; display: none; place-items: center; background: rgba(6, 7, 18, .66); }
  .modal-back.show { display: grid; }
  .modal {
    width: min(420px, calc(100vw - 40px)); background-color: var(--card); background-clip: padding-box;
    border: 8px solid transparent; border-image: var(--frame-dialog) 4 stretch;
    padding: 18px 20px 16px; box-shadow: 6px 7px 0 var(--pixel-shadow);
  }
  .modal h4 { margin: 0 0 8px; font-size: 15px; font-weight: 900; text-align: center; padding-bottom: 8px; border-bottom: 2px dotted var(--dialog-div); }
  .modal p { margin: 0 0 16px; color: var(--muted); text-align: center; white-space: pre-wrap; }
  .modal .row { justify-content: center; }

  .toast {
    position: fixed; right: 22px; bottom: 22px; z-index: 120; display: flex; align-items: center; gap: 8px;
    background-color: var(--popover); background-clip: padding-box; color: var(--text);
    border: 8px solid transparent; border-image: var(--frame-pink) 4 stretch;
    padding: 8px 14px; font-size: 12.5px; font-weight: 800; box-shadow: 4px 5px 0 var(--pixel-shadow);
    opacity: 0; transform: translateY(8px); pointer-events: none; transition: opacity .15s, transform .15s steps(3);
  }
  .toast::before { content: ""; width: 14px; height: 14px; background: var(--px-star) center/contain no-repeat; image-rendering: pixelated; flex-shrink: 0; }
  .toast.show { opacity: 1; transform: none; }

  /* ---------- Sprite, Companion & Stage Animations ---------- */
  .mochi-cat-svg { width: 58px; height: 56px; flex-shrink: 0; animation: bob-slow 2.2s ease-in-out infinite; }
  .mochi-cat-svg .mochi-eyes { transform-origin: 29px 29px; animation: mochi-blink 3.8s infinite; }
  .cyber-radar-svg { width: 54px; height: 54px; flex-shrink: 0; filter: drop-shadow(0 0 6px rgba(0, 240, 255, 0.25)); }
  .cyber-radar-svg .radar-sweep { transform-origin: 27px 27px; animation: radar-spin 2.4s linear infinite; }
  .cyber-radar-svg .radar-blip { animation: radar-pulse 1.6s ease-in-out infinite; }
  @keyframes mochi-blink { 0%, 44%, 50%, 100% { transform: scaleY(1); } 47% { transform: scaleY(0.22); } }
  @keyframes radar-spin { from { transform: rotate(0deg); } to { transform: rotate(360deg); } }
  @keyframes radar-pulse { 0%, 100% { opacity: 1; } 50% { opacity: 0.28; } }
  @keyframes chibi-sheet { from { background-position: 0 0; } to { background-position: -512px 0; } }
  @keyframes starbeat-sheet { from { background-position: 0 0; } to { background-position: -272px 0; } }
  @keyframes bob-slow { 0%, 100% { transform: translateY(0); } 50% { transform: translateY(-4px); } }
  @keyframes pip-pulse { 0%, 100% { filter: brightness(.85); } 50% { filter: brightness(1.22); } }
  @keyframes port-twinkle { 0%, 100% { opacity: .28; } 45% { opacity: var(--scene-opacity); } 75% { opacity: .45; } }
  @media (prefers-reduced-motion: reduce) { *, *::before, *::after { animation: none !important; transition: none !important; } }

  ${collectionStyles}
  #tab-collections dialog { background: var(--popover); color: var(--text); }
  :root[data-skin="pixel-stage"] #tab-collections .shelf-tile,
  :root[data-skin="cyber-terminal"] #tab-collections .shelf-tile,
  :root[data-skin="pixel-stage"] #tab-collections dialog,
  :root[data-skin="cyber-terminal"] #tab-collections dialog { border-radius: 0 !important; }

  @media (max-width: 980px) {
    .shell { grid-template-columns: 1fr; grid-template-rows: auto 1fr; }
    .sidebar { flex-direction: row; flex-wrap: wrap; align-items: center; gap: 6px; padding: 10px 12px; border-right: 0; border-bottom: 2px solid var(--border); overflow-x: auto; }
    .brand::after, .penlights, .brand-meta, .mascot-stage { display: none; }
    .brand { padding: 0 8px 0 0; margin-bottom: 0; }
    .nav-btn { width: auto; padding: 6px 10px; font-size: 12px; white-space: nowrap; }
    .nav-btn.active::after { display: none; }
    .side-footer { margin-top: 0; padding-top: 0; flex-direction: row; flex-wrap: wrap; margin-left: auto; }
    .side-footer::before { display: none; }
    .trace-layout { grid-template-columns: 1fr; }
    .persona-grid { grid-template-columns: 1fr !important; }
  }
`;
}
