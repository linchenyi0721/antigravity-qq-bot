// Zero-dependency common document parser for QQ attachments:
// Supports TXT, MD, CSV, JSON, HTML/code, XLSX/XLSM (pure-Node ZIP+XML with Python fallback),
// PDF (pypdf -> macOS PDFKit -> pure-Node FlateDecode PDF stream extractor),
// and DOCX/ODT/DOC/RTF (macOS textutil / pure-Node ZIP+XML).

import crypto from 'node:crypto';
import { execFileSync } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import zlib from 'node:zlib';
import { truncateText } from './text-utils.mjs';

const MAX_FILE_BYTES = 25 * 1024 * 1024;
const MAX_VIDEO_BYTES = 90 * 1024 * 1024;

export const GEMINI_NATIVE_AUDIO_EXTS = new Set([
  '.mp3', '.wav', '.m4a', '.aac', '.ogg', '.opus', '.flac',
]);

export const ALL_SUPPORTED_AUDIO_EXTS = new Set([
  ...GEMINI_NATIVE_AUDIO_EXTS,
  '.amr', '.silk', '.slk', '.ptt', '.wma', '.caf', '.aiff', '.aif', '.m4r',
]);

export const GEMINI_NATIVE_VIDEO_EXTS = new Set([
  '.mp4', '.webm',
]);

export const ALL_SUPPORTED_VIDEO_EXTS = new Set([
  ...GEMINI_NATIVE_VIDEO_EXTS,
  '.mov', '.m4v', '.mkv', '.avi', '.flv', '.3gp', '.wmv', '.mpeg', '.mpg',
]);

export function isAudioFileName(fileName = '') {
  const ext = path.extname(String(fileName || '').trim()).toLowerCase();
  return ALL_SUPPORTED_AUDIO_EXTS.has(ext);
}

export function isVideoFileName(fileName = '') {
  const ext = path.extname(String(fileName || '').trim()).toLowerCase();
  return ALL_SUPPORTED_VIDEO_EXTS.has(ext);
}

const PLAIN_TEXT_EXTS = new Set([
  '.txt', '.md', '.markdown', '.csv', '.tsv', '.json', '.yaml', '.yml',
  '.xml', '.log', '.ini', '.conf', '.cfg', '.env', '.sql', '.sh', '.bash',
  '.zsh', '.ps1', '.bat', '.cmd', '.js', '.mjs', '.cjs', '.ts', '.tsx', '.jsx',
  '.py', '.swift', '.cs', '.go', '.rs', '.java', '.c', '.cpp', '.h', '.css', '.scss', '.html', '.htm',
]);

export function buildCleanSubprocessEnv(baseEnv = process.env) {
  const clean = {};
  for (const [k, v] of Object.entries(baseEnv || {})) {
    if (v === undefined) continue;
    if (k.startsWith('DYLD_') || k === 'NATIVE_NTQQ_CONFIG') continue;
    clean[k] = v;
  }
  return clean;
}

let cachedPythonCmd = undefined;

export function resolvePythonCommand() {
  if (cachedPythonCmd !== undefined) return cachedPythonCmd;
  const candidates = process.platform === 'win32'
    ? [
        { bin: 'C:\\Windows\\py.exe', prefixArgs: ['-3'] },
        { bin: 'py.exe', prefixArgs: ['-3'] },
        { bin: 'python.exe', prefixArgs: [] },
        { bin: 'python3.exe', prefixArgs: [] },
      ]
    : [
        { bin: '/opt/homebrew/bin/python3', prefixArgs: [] },
        { bin: '/Library/Frameworks/Python.framework/Versions/Current/bin/python3', prefixArgs: [] },
        { bin: '/Library/Frameworks/Python.framework/Versions/3.12/bin/python3', prefixArgs: [] },
        { bin: '/opt/anaconda3/bin/python3', prefixArgs: [] },
        { bin: '/usr/local/bin/python3', prefixArgs: [] },
        { bin: '/usr/bin/python3', prefixArgs: [] },
        { bin: path.join(os.homedir(), '.pyenv', 'shims', 'python3'), prefixArgs: [] },
        { bin: 'python3', prefixArgs: [] },
      ];

  const env = buildCleanSubprocessEnv();
  for (const cand of candidates) {
    if (path.isAbsolute(cand.bin) && !fs.existsSync(cand.bin)) continue;
    try {
      const out = execFileSync(
        cand.bin,
        [...cand.prefixArgs, '-c', 'import sys; assert sys.version_info >= (3, 7); print(sys.executable)'],
        {
          timeout: 3000,
          encoding: 'utf8',
          stdio: ['ignore', 'pipe', 'ignore'],
          windowsHide: true,
          env,
        }
      );
      if (out && out.trim() && !/WindowsApps/i.test(out)) {
        cachedPythonCmd = cand;
        return cand;
      }
      if (out && out.trim()) {
        cachedPythonCmd = cand;
        return cand;
      }
    } catch {}
  }
  cachedPythonCmd = null;
  return null;
}

// Pure-Node IEEE 802.3 CRC32 + minimal ZIP reader/writer (zero external deps!)
const CRC32_TABLE = (() => {
  const table = new Uint32Array(256);
  for (let i = 0; i < 256; i += 1) {
    let c = i;
    for (let k = 0; k < 8; k += 1) {
      c = (c & 1) ? (0xedb88320 ^ (c >>> 1)) : (c >>> 1);
    }
    table[i] = c >>> 0;
  }
  return table;
})();

function crc32(buf) {
  let crc = 0xffffffff;
  for (let i = 0; i < buf.length; i += 1) {
    crc = CRC32_TABLE[(crc ^ buf[i]) & 0xff] ^ (crc >>> 8);
  }
  return (crc ^ 0xffffffff) >>> 0;
}

export function createZipBuffer(entries) {
  const localParts = [];
  const centralParts = [];
  let offset = 0;
  const items = Array.isArray(entries)
    ? entries
    : Object.entries(entries || {}).map(([name, data]) => ({ name, data }));

  for (const item of items) {
    const nameBuf = Buffer.from(String(item.name).replace(/\\/g, '/'), 'utf8');
    const rawBuf = Buffer.isBuffer(item.data) ? item.data : Buffer.from(String(item.data ?? ''), 'utf8');
    const compBuf = zlib.deflateRawSync(rawBuf);
    const sum = crc32(rawBuf);

    const localHdr = Buffer.alloc(30);
    localHdr.writeUInt32LE(0x04034b50, 0);
    localHdr.writeUInt16LE(20, 4);
    localHdr.writeUInt16LE(0x0800, 6); // UTF-8 flag
    localHdr.writeUInt16LE(8, 8); // Deflate
    localHdr.writeUInt16LE(0, 10);
    localHdr.writeUInt16LE(0, 12);
    localHdr.writeUInt32LE(sum, 14);
    localHdr.writeUInt32LE(compBuf.length, 18);
    localHdr.writeUInt32LE(rawBuf.length, 22);
    localHdr.writeUInt16LE(nameBuf.length, 26);
    localHdr.writeUInt16LE(0, 28);

    localParts.push(localHdr, nameBuf, compBuf);

    const centralHdr = Buffer.alloc(46);
    centralHdr.writeUInt32LE(0x02014b50, 0);
    centralHdr.writeUInt16LE(20, 4);
    centralHdr.writeUInt16LE(20, 6);
    centralHdr.writeUInt16LE(0x0800, 8);
    centralHdr.writeUInt16LE(8, 10);
    centralHdr.writeUInt16LE(0, 12);
    centralHdr.writeUInt16LE(0, 14);
    centralHdr.writeUInt32LE(sum, 16);
    centralHdr.writeUInt32LE(compBuf.length, 20);
    centralHdr.writeUInt32LE(rawBuf.length, 24);
    centralHdr.writeUInt16LE(nameBuf.length, 28);
    centralHdr.writeUInt16LE(0, 30);
    centralHdr.writeUInt16LE(0, 32);
    centralHdr.writeUInt16LE(0, 34);
    centralHdr.writeUInt16LE(0, 36);
    centralHdr.writeUInt32LE(0, 38);
    centralHdr.writeUInt32LE(offset, 42);

    centralParts.push(centralHdr, nameBuf);
    offset += localHdr.length + nameBuf.length + compBuf.length;
  }

  const centralBuf = Buffer.concat(centralParts);
  const eocd = Buffer.alloc(22);
  eocd.writeUInt32LE(0x06054b50, 0);
  eocd.writeUInt16LE(0, 4);
  eocd.writeUInt16LE(0, 6);
  eocd.writeUInt16LE(items.length, 8);
  eocd.writeUInt16LE(items.length, 10);
  eocd.writeUInt32LE(centralBuf.length, 12);
  eocd.writeUInt32LE(offset, 16);
  eocd.writeUInt16LE(0, 20);

  return Buffer.concat([...localParts, centralBuf, eocd]);
}

export function readZipEntries(buf) {
  const minEocd = 22;
  if (!Buffer.isBuffer(buf) || buf.length < minEocd) {
    throw new Error('Invalid ZIP archive (too small)');
  }
  let eocdOffset = -1;
  const searchFloor = Math.max(0, buf.length - 65557);
  for (let i = buf.length - minEocd; i >= searchFloor; i -= 1) {
    if (buf.readUInt32LE(i) === 0x06054b50) {
      eocdOffset = i;
      break;
    }
  }
  if (eocdOffset < 0) {
    throw new Error('Invalid ZIP archive (EOCD signature not found)');
  }

  const totalEntries = buf.readUInt16LE(eocdOffset + 10);
  const centralSize = buf.readUInt32LE(eocdOffset + 12);
  const centralOffset = buf.readUInt32LE(eocdOffset + 16);
  if (centralOffset + centralSize > buf.length) {
    throw new Error('Corrupt ZIP central directory');
  }

  const entries = new Map();
  let ptr = centralOffset;
  for (let idx = 0; idx < totalEntries && ptr + 46 <= centralOffset + centralSize; idx += 1) {
    if (buf.readUInt32LE(ptr) !== 0x02014b50) break;
    const method = buf.readUInt16LE(ptr + 10);
    const compSize = buf.readUInt32LE(ptr + 20);
    const uncompSize = buf.readUInt32LE(ptr + 24);
    const nameLen = buf.readUInt16LE(ptr + 28);
    const extraLen = buf.readUInt16LE(ptr + 30);
    const commentLen = buf.readUInt16LE(ptr + 32);
    const localOffset = buf.readUInt32LE(ptr + 42);
    const entryName = buf.subarray(ptr + 46, ptr + 46 + nameLen).toString('utf8').replace(/\\/g, '/');
    ptr += 46 + nameLen + extraLen + commentLen;

    if (entryName.endsWith('/') || uncompSize > 48 * 1024 * 1024) continue;
    if (localOffset + 30 > buf.length || buf.readUInt32LE(localOffset) !== 0x04034b50) continue;
    const localNameLen = buf.readUInt16LE(localOffset + 26);
    const localExtraLen = buf.readUInt16LE(localOffset + 28);
    const dataStart = localOffset + 30 + localNameLen + localExtraLen;
    const dataEnd = dataStart + compSize;
    if (dataEnd > buf.length) continue;

    const rawSlice = buf.subarray(dataStart, dataEnd);
    if (method === 0) {
      entries.set(entryName, rawSlice);
    } else if (method === 8) {
      entries.set(entryName, zlib.inflateRawSync(rawSlice, { maxOutputLength: 48 * 1024 * 1024 }));
    }
  }
  return entries;
}

function decodeXmlEntities(str) {
  return String(str || '')
    .replace(/&#x([0-9a-fA-F]+);/g, (_, hex) => String.fromCodePoint(parseInt(hex, 16)))
    .replace(/&#(\d+);/g, (_, dec) => String.fromCodePoint(parseInt(dec, 10)))
    .replace(/&quot;/g, '"')
    .replace(/&apos;/g, "'")
    .replace(/&lt;/g, '<')
    .replace(/&gt;/g, '>')
    .replace(/&amp;/g, '&');
}

function parseXmlAttrs(attrText) {
  const attrs = {};
  const re = /([A-Za-z_][\w:.-]*)\s*=\s*(?:"([^"]*)"|'([^']*)')/g;
  let m;
  while ((m = re.exec(attrText)) !== null) {
    attrs[m[1]] = decodeXmlEntities(m[2] ?? m[3] ?? '');
  }
  return attrs;
}

function extractXmlTValues(xmlFragment) {
  const parts = [];
  const tRe = /<(?:[\w.-]+:)?t(?:\s[^>]*)?>([\s\S]*?)<\/(?:[\w.-]+:)?t>/g;
  let m;
  while ((m = tRe.exec(xmlFragment)) !== null) {
    parts.push(decodeXmlEntities(m[1]));
  }
  return parts.join('');
}

function colRefToIndex(cellRef) {
  const m = /^([A-Z]+)/i.exec(cellRef || '');
  if (!m) return 0;
  let idx = 0;
  const letters = m[1].toUpperCase();
  for (let i = 0; i < letters.length; i += 1) {
    idx = idx * 26 + (letters.charCodeAt(i) - 64);
  }
  return Math.max(0, idx - 1);
}

function parseXlsxPureNode(filePath, maxChars, query = '') {
  const maxRows = 150;
  const budgetChars = maxChars + 2000;
  const terms = String(query || '')
    .split(/[\s,，、;；/|]+/)
    .map((t) => t.trim().toLowerCase())
    .filter(Boolean);

  const zipBuf = fs.readFileSync(filePath);
  const entries = readZipEntries(zipBuf);

  const shared = [];
  if (entries.has('xl/sharedStrings.xml')) {
    const ssXml = entries.get('xl/sharedStrings.xml').toString('utf8');
    const siRe = /<(?:[\w.-]+:)?si(?:\s[^>]*)?>([\s\S]*?)<\/(?:[\w.-]+:)?si>/g;
    let m;
    while ((m = siRe.exec(ssXml)) !== null) {
      shared.push(extractXmlTValues(m[1]));
    }
  }

  const rels = new Map();
  if (entries.has('xl/_rels/workbook.xml.rels')) {
    const relXml = entries.get('xl/_rels/workbook.xml.rels').toString('utf8');
    const relRe = /<(?:[\w.-]+:)?Relationship\s+([^>]*?)\/?>/g;
    let m;
    while ((m = relRe.exec(relXml)) !== null) {
      const a = parseXmlAttrs(m[1]);
      const rid = a.Id || '';
      let target = String(a.Target || '').replace(/^\/+/, '');
      if (target && !target.startsWith('xl/')) target = `xl/${target}`;
      if (rid && target) rels.set(rid, target);
    }
  }

  const sheetsMeta = [];
  if (entries.has('xl/workbook.xml')) {
    const wbXml = entries.get('xl/workbook.xml').toString('utf8');
    const sheetRe = /<(?:[\w.-]+:)?sheet\s+([^>]*?)\/?>/g;
    let m;
    while ((m = sheetRe.exec(wbXml)) !== null) {
      const a = parseXmlAttrs(m[1]);
      const sname = a.name || 'Sheet';
      const ridKey = Object.keys(a).find((k) => k === 'r:id' || k.endsWith(':id'));
      const target = ridKey ? rels.get(a[ridKey]) : '';
      if (target && entries.has(target)) {
        sheetsMeta.push([sname, target]);
      }
    }
  }
  if (sheetsMeta.length === 0) {
    for (const name of [...entries.keys()].sort()) {
      if (name.startsWith('xl/worksheets/sheet') && name.endsWith('.xml')) {
        sheetsMeta.push([name.split('/').pop(), name]);
      }
    }
  }

  const outSheets = [];
  let totalChars = 0;
  let totalRowsAll = 0;
  let matchedRowsAll = 0;
  let anyTruncated = false;

  for (const [sname, spath] of sheetsMeta) {
    if (totalChars >= budgetChars) {
      anyTruncated = true;
      break;
    }
    const sheetXml = entries.get(spath).toString('utf8');
    const rowsOut = [];
    let rowCount = 0;
    let matchedCount = 0;
    let headerLine = '';

    const rowRe = /<(?:[\w.-]+:)?row(?:\s[^>]*)?>([\s\S]*?)<\/(?:[\w.-]+:)?row>/g;
    let rm;
    while ((rm = rowRe.exec(sheetXml)) !== null) {
      const rowBody = rm[1];
      const rowVals = new Map();
      let maxC = -1;
      const cellRe = /<(?:[\w.-]+:)?c(\s[^>]*?)?(?:\/>|>([\s\S]*?)<\/(?:[\w.-]+:)?c>)/g;
      let cm;
      while ((cm = cellRe.exec(rowBody)) !== null) {
        const attrs = parseXmlAttrs(cm[1] || '');
        const inner = cm[2] || '';
        const ref = attrs.r || '';
        const ci = ref ? colRefToIndex(ref) : (maxC + 1);
        const ctype = attrs.t || '';
        let val = '';
        if (ctype === 'inlineStr') {
          val = extractXmlTValues(inner);
        } else {
          const vm = /<(?:[\w.-]+:)?v(?:\s[^>]*)?>([\s\S]*?)<\/(?:[\w.-]+:)?v>/.exec(inner);
          const raw = vm ? decodeXmlEntities(vm[1]) : '';
          if (ctype === 's') {
            const idx = Number(raw);
            val = Number.isInteger(idx) && idx >= 0 && idx < shared.length ? shared[idx] : raw;
          } else if (ctype === 'b') {
            val = raw === '1' ? 'TRUE' : 'FALSE';
          } else {
            val = raw;
          }
        }
        val = String(val).replace(/\r/g, ' ').replace(/\n/g, ' ').trim();
        if (val !== '') {
          rowVals.set(ci, val);
          if (ci > maxC) maxC = ci;
        }
      }

      if (maxC >= 0) {
        rowCount += 1;
        totalRowsAll += 1;
        const cols = [];
        const colCap = Math.min(maxC + 1, 30);
        for (let i = 0; i < colCap; i += 1) {
          cols.push(rowVals.get(i) || '');
        }
        const line = cols.join(' | ');
        if (rowCount === 1) headerLine = line;

        if (terms.length > 0) {
          const low = line.toLowerCase();
          if (terms.some((t) => low.includes(t))) {
            matchedCount += 1;
            matchedRowsAll += 1;
            if (totalChars < budgetChars) {
              if (rowsOut.length === 0 && headerLine && rowCount > 1) {
                rowsOut.push(headerLine);
                totalChars += headerLine.length + 1;
              }
              rowsOut.push(`[R${rowCount}] ${line}`);
              totalChars += line.length + 10;
            } else {
              anyTruncated = true;
            }
          }
        } else if (rowCount <= maxRows && totalChars < budgetChars) {
          rowsOut.push(line);
          totalChars += line.length + 1;
        } else {
          anyTruncated = true;
        }
      }
    }

    if (terms.length > 0) {
      const header = `=== Sheet: ${sname} (共 ${rowCount} 行, 关键词匹配 ${matchedCount} 行) ===`;
      const body = rowsOut.length > 0 ? rowsOut.join('\n') : '(该工作表无匹配行)';
      outSheets.push(`${header}\n${body}`);
    } else {
      const header = `=== Sheet: ${sname} (共 ${rowCount} 行, 显示前 ${rowsOut.length} 行) ===`;
      outSheets.push(`${header}\n${rowsOut.join('\n')}`);
    }
  }

  return {
    text: outSheets.join('\n\n'),
    meta: {
      sheets: sheetsMeta.length,
      totalRows: totalRowsAll,
      ...(query ? { matchedRows: matchedRowsAll } : {}),
      engine: 'node-zipxml',
    },
    truncatedByParser: anyTruncated,
  };
}

function parseDocxOrOdtPureNode(filePath, ext) {
  const entries = readZipEntries(fs.readFileSync(filePath));
  if (ext === '.docx' && entries.has('word/document.xml')) {
    const xml = entries.get('word/document.xml').toString('utf8');
    const paras = [];
    const pRe = /<(?:[\w.-]+:)?p(?:\s[^>]*)?>([\s\S]*?)<\/(?:[\w.-]+:)?p>/g;
    let m;
    while ((m = pRe.exec(xml)) !== null) {
      const line = extractXmlTValues(m[1]).trim();
      if (line) paras.push(line);
    }
    return { text: paras.join('\n'), meta: { engine: 'node-zipxml' } };
  }
  if (ext === '.odt' && entries.has('content.xml')) {
    const xml = entries.get('content.xml').toString('utf8');
    const paras = [];
    const pRe = /<text:(?:p|h)(?:\s[^>]*)?>([\s\S]*?)<\/text:(?:p|h)>/g;
    let m;
    while ((m = pRe.exec(xml)) !== null) {
      const stripped = decodeXmlEntities(m[1].replace(/<[^>]+>/g, '')).trim();
      if (stripped) paras.push(stripped);
    }
    return { text: paras.join('\n'), meta: { engine: 'node-zipxml' } };
  }
  throw new Error(`Missing XML document body inside ${ext}`);
}

function decodePdfLiteralString(raw) {
  let out = '';
  for (let i = 0; i < raw.length; i += 1) {
    const ch = raw[i];
    if (ch !== '\\') {
      out += ch;
      continue;
    }
    i += 1;
    if (i >= raw.length) break;
    const nxt = raw[i];
    if (nxt === 'n') out += '\n';
    else if (nxt === 'r') out += '\r';
    else if (nxt === 't') out += '\t';
    else if (nxt === 'b') out += '\b';
    else if (nxt === 'f') out += '\f';
    else if (nxt >= '0' && nxt <= '7') {
      let oct = nxt;
      if (i + 1 < raw.length && raw[i + 1] >= '0' && raw[i + 1] <= '7') oct += raw[++i];
      if (i + 1 < raw.length && raw[i + 1] >= '0' && raw[i + 1] <= '7') oct += raw[++i];
      out += String.fromCharCode(parseInt(oct, 8));
    } else if (nxt === '\r' || nxt === '\n') {
      if (nxt === '\r' && raw[i + 1] === '\n') i += 1;
    } else {
      out += nxt;
    }
  }
  return out;
}

function decodePdfHexString(hexRaw) {
  const clean = hexRaw.replace(/\s+/g, '');
  const padded = clean.length % 2 === 1 ? `${clean}0` : clean;
  const buf = Buffer.from(padded, 'hex');
  if (buf.length >= 2 && buf[0] === 0xfe && buf[1] === 0xff) {
    let u16 = '';
    for (let i = 2; i + 1 < buf.length; i += 2) {
      u16 += String.fromCharCode(buf.readUInt16BE(i));
    }
    return u16;
  }
  return buf.toString('latin1');
}

function extractTextFromPdfContentStream(contentLatin1) {
  const lines = [];
  const btRe = /\bBT\b([\s\S]*?)\bET\b/g;
  let bm;
  while ((bm = btRe.exec(contentLatin1)) !== null) {
    const block = bm[1];
    let current = '';
    const tokRe = /(\((?:\\.|[^\\()])*\)|<[0-9A-Fa-f\s]+>|\[(?:\\.|[^\]])*\]|\b(?:Tj|TJ|Td|TD|T\*|'|")\b)/g;
    let lastOperand = '';
    let tm;
    while ((tm = tokRe.exec(block)) !== null) {
      const tok = tm[1];
      if (tok.startsWith('(') || tok.startsWith('<') || tok.startsWith('[')) {
        lastOperand = tok;
      } else if (tok === 'Tj' || tok === "'" || tok === '"') {
        if (tok === "'" || tok === '"') {
          if (current.trim()) lines.push(current.trim());
          current = '';
        }
        if (lastOperand.startsWith('(')) {
          current += decodePdfLiteralString(lastOperand.slice(1, -1));
        } else if (lastOperand.startsWith('<')) {
          current += decodePdfHexString(lastOperand.slice(1, -1));
        }
        lastOperand = '';
      } else if (tok === 'TJ' && lastOperand.startsWith('[')) {
        const subRe = /(\((?:\\.|[^\\()])*\)|<[0-9A-Fa-f\s]+>|-?\d+(?:\.\d+)?)/g;
        let sm;
        while ((sm = subRe.exec(lastOperand)) !== null) {
          const st = sm[1];
          if (st.startsWith('(')) current += decodePdfLiteralString(st.slice(1, -1));
          else if (st.startsWith('<')) current += decodePdfHexString(st.slice(1, -1));
          else if (Number(st) < -180) current += ' ';
        }
        lastOperand = '';
      } else if (tok === 'Td' || tok === 'TD' || tok === 'T*') {
        if (current.trim()) {
          lines.push(current.trim());
          current = '';
        }
      }
    }
    if (current.trim()) lines.push(current.trim());
  }
  return lines.join('\n').trim();
}

function parsePdfPureNode(filePath, maxChars) {
  const buf = fs.readFileSync(filePath);
  const latin = buf.toString('latin1');
  const streamRe = /<<([\s\S]*?)>>\s*stream\r?\n/g;
  const chunks = [];
  let total = 0;
  let streamIdx = 0;
  let m;
  while ((m = streamRe.exec(latin)) !== null) {
    const dict = m[1];
    if (/\/Subtype\s*\/Image\b/.test(dict)) continue;
    const start = m.index + m[0].length;
    const end = latin.indexOf('endstream', start);
    if (end < 0) break;
    let sliceEnd = end;
    if (buf[sliceEnd - 1] === 0x0a) sliceEnd -= 1;
    if (buf[sliceEnd - 1] === 0x0d) sliceEnd -= 1;
    const rawStream = buf.subarray(start, sliceEnd);

    let decodedLatin = '';
    if (/\/FlateDecode\b/.test(dict)) {
      try {
        decodedLatin = zlib.inflateSync(rawStream, { maxOutputLength: 16 * 1024 * 1024 }).toString('latin1');
      } catch {
        try {
          decodedLatin = zlib.inflateRawSync(rawStream, { maxOutputLength: 16 * 1024 * 1024 }).toString('latin1');
        } catch {}
      }
    } else if (!/\/Filter\b/.test(dict)) {
      decodedLatin = rawStream.toString('latin1');
    }

    if (decodedLatin && /\bBT\b/.test(decodedLatin)) {
      const txt = extractTextFromPdfContentStream(decodedLatin);
      if (txt) {
        streamIdx += 1;
        const block = `--- Stream ${streamIdx} ---\n${txt}`;
        chunks.push(block);
        total += block.length;
        if (total >= maxChars + 2000) break;
      }
    }
  }
  return { text: chunks.join('\n\n'), meta: { streams: streamIdx, engine: 'node-pdfstream' } };
}

function decodeTextBuffer(buf) {
  let utf8 = buf.toString('utf8');
  if (utf8.charCodeAt(0) === 0xfeff) utf8 = utf8.slice(1);
  // If replacement characters appear, try GB18030 (common for Windows Chinese TXT/CSV)
  const replCount = (utf8.match(/\uFFFD/g) || []).length;
  if (replCount >= 3 || (utf8.length > 0 && replCount / utf8.length > 0.02)) {
    try {
      const dec = new TextDecoder('gb18030', { fatal: false });
      const gb = dec.decode(buf);
      const gbRepl = (gb.match(/\uFFFD/g) || []).length;
      if (gbRepl < replCount) return gb;
    } catch {}
  }
  return utf8;
}

function stripHtmlBasic(html) {
  return String(html || '')
    .replace(/<script\b[^>]*>[\s\S]*?<\/script>/gi, ' ')
    .replace(/<style\b[^>]*>[\s\S]*?<\/style>/gi, ' ')
    .replace(/<noscript\b[^>]*>[\s\S]*?<\/noscript>/gi, ' ')
    .replace(/<\/?(?:p|div|br|li|tr|h[1-6]|section|article|header|footer|blockquote)[^>]*>/gi, '\n')
    .replace(/<[^>]+>/g, ' ')
    .replace(/&nbsp;/gi, ' ')
    .replace(/&amp;/gi, '&')
    .replace(/&lt;/gi, '<')
    .replace(/&gt;/gi, '>')
    .replace(/&quot;/gi, '"')
    .replace(/&#39;/gi, "'")
    .replace(/[ \t]+/g, ' ')
    .replace(/\n{3,}/g, '\n\n')
    .trim();
}

const PDF_PY_SCRIPT = `
import sys, json
path = sys.argv[1]
max_chars = int(sys.argv[2]) if len(sys.argv) > 2 else 12000
try:
    from pypdf import PdfReader
except Exception as e:
    print(json.dumps({"ok": False, "error": "NO_PYPDF:" + str(e)}))
    sys.exit(0)
reader = PdfReader(path)
parts = []
total = 0
for idx, page in enumerate(reader.pages):
    txt = (page.extract_text() or "").strip()
    if txt:
        chunk = f"--- Page {idx + 1} ---\\n" + txt
        parts.append(chunk)
        total += len(chunk)
        if total >= max_chars:
            break
print(json.dumps({"ok": True, "pages": len(reader.pages), "text": "\\n\\n".join(parts)}, ensure_ascii=False))
`;

const PDF_SWIFT_SCRIPT = `
import Foundation
import PDFKit
let args = CommandLine.arguments
guard args.count >= 2 else { exit(1) }
let url = URL(fileURLWithPath: args[1])
guard let doc = PDFDocument(url: url) else { fputs("OPEN_FAILED\\n", stderr); exit(2) }
var out = ""
for i in 0..<doc.pageCount {
    if let s = doc.page(at: i)?.string, !s.isEmpty {
        out += "--- Page \\(i + 1) ---\\n" + s + "\\n\\n"
        if out.count > 16000 { break }
    }
}
print(out)
`;

function parseXlsx(filePath, maxChars, query = '') {
  return parseXlsxPureNode(filePath, maxChars, query);
}

function filterTextByQuery(text, query, { isDelimited = false, maxChars = 12_000 } = {}) {
  const terms = String(query || '')
    .split(/[\s,，、;；/|]+/)
    .map((s) => s.trim().toLowerCase())
    .filter(Boolean);
  if (terms.length === 0) return { text, matched: 0, applied: false };

  const lines = String(text || '').split('\n');
  const hitIndices = new Set();
  let matched = 0;
  for (let i = 0; i < lines.length; i += 1) {
    const low = lines[i].toLowerCase();
    if (terms.some((t) => low.includes(t))) {
      matched += 1;
      hitIndices.add(i);
      if (!isDelimited) {
        if (i > 0) hitIndices.add(i - 1);
        if (i + 1 < lines.length) hitIndices.add(i + 1);
      }
    }
  }
  const out = [`[筛选关键词: ${terms.join(' / ')}] 命中 ${matched} 行（全文共 ${lines.length} 行）`];
  if (isDelimited && lines.length > 0 && !hitIndices.has(0)) {
    out.push(lines[0]);
  }
  const sorted = [...hitIndices].sort((a, b) => a - b);
  let used = out.join('\n').length;
  for (const idx of sorted) {
    const line = `[L${idx + 1}] ${lines[idx]}`;
    if (used + line.length + 1 > maxChars) break;
    out.push(line);
    used += line.length + 1;
  }
  return { text: out.join('\n'), matched, applied: true };
}

function parsePdf(filePath, maxChars) {
  const pyCmd = resolvePythonCommand();
  const cleanEnv = buildCleanSubprocessEnv();
  if (pyCmd) {
    try {
      const stdout = execFileSync(
        pyCmd.bin,
        [...pyCmd.prefixArgs, '-c', PDF_PY_SCRIPT, filePath, String(maxChars + 2000)],
        {
          timeout: 20_000,
          maxBuffer: 4 * 1024 * 1024,
          encoding: 'utf8',
          windowsHide: true,
          env: cleanEnv,
        }
      );
      const parsed = JSON.parse(stdout.trim());
      if (parsed.ok) {
        return { text: parsed.text || '', meta: { pages: parsed.pages || 0, engine: 'pypdf' } };
      }
    } catch {}
  }

  if (process.platform === 'darwin' && fs.existsSync('/usr/bin/swift')) {
    try {
      const text = execFileSync('/usr/bin/swift', ['-e', PDF_SWIFT_SCRIPT, filePath], {
        timeout: 25_000,
        maxBuffer: 4 * 1024 * 1024,
        encoding: 'utf8',
        env: cleanEnv,
      });
      return { text: text.trim(), meta: { engine: 'pdfkit' } };
    } catch {}
  }

  return parsePdfPureNode(filePath, maxChars);
}

function parseWordDoc(filePath, ext) {
  const cleanEnv = buildCleanSubprocessEnv();
  if (process.platform === 'darwin' && fs.existsSync('/usr/bin/textutil')) {
    try {
      const text = execFileSync('/usr/bin/textutil', ['-convert', 'txt', '-stdout', filePath], {
        timeout: 15_000,
        maxBuffer: 4 * 1024 * 1024,
        encoding: 'utf8',
        env: cleanEnv,
      });
      if (text && text.trim()) return { text: text.trim(), meta: { engine: 'textutil' } };
    } catch {}
  }
  if (ext === '.docx' || ext === '.odt') {
    return parseDocxOrOdtPureNode(filePath, ext);
  }
  if (ext === '.rtf') {
    const raw = fs.readFileSync(filePath, 'latin1');
    const txt = raw
      .replace(/\\par\b/g, '\n')
      .replace(/\\'[0-9a-fA-F]{2}/g, ' ')
      .replace(/\\[a-zA-Z]+-?\d*\s?/g, '')
      .replace(/[{}]/g, '')
      .trim();
    return { text: txt, meta: { engine: 'node-rtf' } };
  }
  throw new Error(`Unsupported document format: ${ext}`);
}

export function extractFileContent(filePath, { fileName = '', maxChars = 12_000, query = '' } = {}) {
  const resolved = String(filePath || '').trim();
  if (!resolved || !fs.existsSync(resolved)) {
    return { ok: false, error: 'File does not exist on disk' };
  }
  const stat = fs.statSync(resolved);
  if (!stat.isFile()) return { ok: false, error: 'Path is not a file' };
  if (stat.size <= 0) return { ok: false, error: 'File is empty' };
  if (stat.size > MAX_FILE_BYTES) {
    return { ok: false, error: `File too large (${Math.round(stat.size / (1024 * 1024))}MB > 25MB limit)` };
  }

  const displayName = String(fileName || path.basename(resolved)).trim();
  const ext = (path.extname(displayName) || path.extname(resolved)).toLowerCase();
  const cleanQuery = String(query || '').trim();

  try {
    let rawText = '';
    let meta = {};
    let truncatedByParser = false;

    if (PLAIN_TEXT_EXTS.has(ext) || !ext) {
      const buf = fs.readFileSync(resolved);
      rawText = decodeTextBuffer(buf);
      if (ext === '.html' || ext === '.htm') {
        rawText = stripHtmlBasic(rawText);
      }
      meta = { engine: 'text' };
    } else if (ext === '.xlsx' || ext === '.xlsm') {
      const r = parseXlsx(resolved, maxChars, cleanQuery);
      rawText = r.text;
      meta = r.meta;
      truncatedByParser = Boolean(r.truncatedByParser);
    } else if (ext === '.pdf') {
      const r = parsePdf(resolved, cleanQuery ? Math.max(maxChars * 4, 80_000) : maxChars);
      rawText = r.text;
      meta = r.meta;
    } else if (ext === '.docx' || ext === '.doc' || ext === '.rtf' || ext === '.odt') {
      const r = parseWordDoc(resolved, ext);
      rawText = r.text;
      meta = r.meta;
    } else {
      return {
        ok: false,
        error: `暂不支持直接解析 ${ext} 文件（已支持 XLSX/PDF/TXT/MD/CSV/JSON/DOCX/ODT/RTF/HTML 等）`,
      };
    }

    let cleaned = String(rawText || '').replace(/\r\n/g, '\n').replace(/\n{4,}/g, '\n\n\n').trim();
    if (!cleaned) {
      return {
        ok: false,
        fileName: displayName,
        ext,
        sizeBytes: stat.size,
        error: ext === '.pdf'
          ? '该 PDF 未提取到可选文字（可能是纯图片扫描件）'
          : '文件内容为空或无可提取文本',
      };
    }

    if (cleanQuery && ext !== '.xlsx' && ext !== '.xlsm') {
      const filtered = filterTextByQuery(cleaned, cleanQuery, {
        isDelimited: ext === '.csv' || ext === '.tsv',
        maxChars,
      });
      if (filtered.applied) {
        cleaned = filtered.text;
        meta = { ...meta, matchedLines: filtered.matched };
      }
    }

    const truncated = truncatedByParser || cleaned.length > maxChars;
    const suffix = cleanQuery
      ? '\n...(已截断)'
      : "\n...(内容较长已截断，可传 query='关键词' 检索全文匹配内容)";
    const content = cleaned.length > maxChars
      ? truncateText(cleaned, maxChars) + suffix
      : (truncatedByParser ? cleaned + suffix : cleaned);

    return {
      ok: true,
      fileName: displayName,
      ext,
      sizeBytes: stat.size,
      totalChars: cleaned.length,
      truncated,
      ...(cleanQuery ? { query: cleanQuery } : {}),
      meta,
      content,
    };
  } catch (err) {
    return {
      ok: false,
      fileName: displayName,
      ext,
      sizeBytes: stat.size,
      error: `文件解析失败 (${displayName}): ${err?.message || err}`,
    };
  }
}

const AUDIO_MIME_BY_EXT = {
  '.mp3': 'audio/mpeg',
  '.wav': 'audio/wav',
  '.m4a': 'audio/mp4',
  '.aac': 'audio/aac',
  '.ogg': 'audio/ogg',
  '.opus': 'audio/opus',
  '.flac': 'audio/flac',
};

function detectRawAudioFormat(head, filePath = '') {
  if (Buffer.isBuffer(head) && head.length >= 10) {
    const ascii12 = head.subarray(0, Math.min(12, head.length)).toString('latin1');
    if (ascii12.startsWith('\x02#!SILK_V3') || ascii12.startsWith('#!SILK_V3')) {
      return { kind: 'silk', ext: '.silk' };
    }
    if (ascii12.startsWith('#!AMR-WB\n') || ascii12.startsWith('#!AMR\n')) {
      return { kind: 'amr', ext: '.amr' };
    }
    if (ascii12.startsWith('RIFF') && head.subarray(8, 12).toString('latin1') === 'WAVE') {
      return { kind: 'native', ext: '.wav' };
    }
    if (ascii12.startsWith('OggS')) {
      const low = String(filePath || '').toLowerCase();
      return { kind: 'native', ext: low.endsWith('.opus') ? '.opus' : '.ogg' };
    }
    if (ascii12.startsWith('fLaC')) {
      return { kind: 'native', ext: '.flac' };
    }
    if (ascii12.startsWith('ID3') || (head[0] === 0xff && (head[1] & 0xe0) === 0xe0)) {
      const low = String(filePath || '').toLowerCase();
      return { kind: 'native', ext: low.endsWith('.aac') ? '.aac' : '.mp3' };
    }
    if (head.subarray(4, 8).toString('latin1') === 'ftyp') {
      return { kind: 'native', ext: '.m4a' };
    }
  }
  const ext = path.extname(String(filePath || '').trim()).toLowerCase();
  if (GEMINI_NATIVE_AUDIO_EXTS.has(ext)) {
    return { kind: 'native', ext };
  }
  if (ext === '.silk' || ext === '.slk' || ext === '.ptt') {
    return { kind: 'silk', ext };
  }
  return { kind: 'transcode', ext: ext || '.bin' };
}

function estimateWavDurationSec(wavPath) {
  try {
    const fd = fs.openSync(wavPath, 'r');
    const hdr = Buffer.alloc(64);
    const readBytes = fs.readSync(fd, hdr, 0, 64, 0);
    const totalSize = fs.fstatSync(fd).size;
    fs.closeSync(fd);
    if (readBytes >= 44 && hdr.subarray(0, 4).toString('ascii') === 'RIFF' && hdr.subarray(8, 12).toString('ascii') === 'WAVE') {
      const byteRate = hdr.readUInt32LE(28);
      if (byteRate > 0 && totalSize > 44) {
        return Math.round(((totalSize - 44) / byteRate) * 10) / 10;
      }
    }
  } catch {}
  return 0;
}

const PY_SILK_DECODE_SCRIPT = [
  'import os, sys, pysilk',
  'src = os.environ["QQ_SILK_IN"]',
  'dst = os.environ["QQ_WAV_OUT"]',
  'wav_bytes = pysilk.decode_file(src, to_wav=True, sample_rate=24000)',
  'with open(dst, "wb") as f:',
  '    f.write(wav_bytes)',
].join('\n');

export function sweepStagedAudioDir(stageDir, { maxAgeMs = 45 * 60 * 1000, nowMs = Date.now() } = {}) {
  try {
    if (!stageDir || !fs.existsSync(stageDir)) return;
    for (const entry of fs.readdirSync(stageDir, { withFileTypes: true })) {
      if (!entry.isFile() || !/^aud_[0-9a-f]{16,64}\./i.test(entry.name)) continue;
      const full = path.join(stageDir, entry.name);
      try {
        const st = fs.statSync(full);
        if (nowMs - st.mtimeMs > maxAgeMs) fs.unlinkSync(full);
      } catch {}
    }
  } catch {}
}

/**
 * Converts or stages a QQ voice bubble (Tencent SILK_V3 / AMR) or audio attachment
 * (MP3/WAV/M4A/AAC/OGG/OPUS/FLAC/WMA/CAF/AIFF) into a strictly sandboxed capability path
 * `aud_<32hex>.<ext>` ready for Antigravity's multimodal `read_file` audio hearing.
 */
export function stageAudioForInspection(
  srcPath,
  {
    stageDir,
    tokenHex = '',
    originalName = '',
    maxBytes = MAX_FILE_BYTES,
  } = {}
) {
  if (!srcPath || !fs.existsSync(srcPath)) {
    return { ok: false, error: 'Audio source file not found on disk' };
  }
  const stat = fs.statSync(srcPath);
  if (!stat.isFile() || stat.size <= 0) {
    return { ok: false, error: 'Audio source file is empty' };
  }
  if (stat.size > maxBytes) {
    return { ok: false, error: `Audio file exceeds ${Math.round(maxBytes / (1024 * 1024))} MB limit` };
  }
  if (!stageDir) {
    return { ok: false, error: 'stageDir is required' };
  }

  fs.mkdirSync(stageDir, { recursive: true });
  sweepStagedAudioDir(stageDir);

  const hex = /^[0-9a-f]{24,64}$/i.test(String(tokenHex || ''))
    ? String(tokenHex).toLowerCase()
    : crypto.randomBytes(16).toString('hex');

  const head = Buffer.alloc(16);
  const fd = fs.openSync(srcPath, 'r');
  try { fs.readSync(fd, head, 0, 16, 0); } finally { fs.closeSync(fd); }

  const fmt = detectRawAudioFormat(head, originalName || srcPath);
  const cleanEnv = buildCleanSubprocessEnv();

  // 1. Already Gemini-native audio (.mp3, .wav, .m4a, .aac, .ogg, .opus, .flac) -> 0-loss direct copy
  if (fmt.kind === 'native' && GEMINI_NATIVE_AUDIO_EXTS.has(fmt.ext)) {
    const outPath = path.join(stageDir, `aud_${hex}${fmt.ext}`);
    fs.copyFileSync(srcPath, outPath);
    const durationSec = fmt.ext === '.wav' ? estimateWavDurationSec(outPath) : 0;
    return {
      ok: true,
      stagedPath: outPath,
      ext: fmt.ext,
      mimeType: AUDIO_MIME_BY_EXT[fmt.ext] || 'audio/mpeg',
      bytes: stat.size,
      durationSec,
      transcoded: false,
      sourceFormat: fmt.ext.slice(1),
    };
  }

  const outWav = path.join(stageDir, `aud_${hex}.wav`);

  // 2. Tencent QQ Voice Bubble SILK_V3 -> 24kHz 16-bit mono WAV via Python pysilk
  if (fmt.kind === 'silk') {
    const py = resolvePythonCommand();
    if (py) {
      try {
        execFileSync(
          py.bin,
          [...py.prefixArgs, '-c', PY_SILK_DECODE_SCRIPT],
          {
            timeout: 10_000,
            stdio: 'ignore',
            windowsHide: true,
            env: {
              ...cleanEnv,
              QQ_SILK_IN: srcPath,
              QQ_WAV_OUT: outWav,
            },
          }
        );
        if (fs.existsSync(outWav)) {
          const outStat = fs.statSync(outWav);
          if (outStat.size > 44) {
            return {
              ok: true,
              stagedPath: outWav,
              ext: '.wav',
              mimeType: 'audio/wav',
              bytes: outStat.size,
              durationSec: estimateWavDurationSec(outWav),
              transcoded: true,
              sourceFormat: 'silk_v3',
            };
          }
        }
      } catch {}
    }
    try { fs.unlinkSync(outWav); } catch {}
    return {
      ok: false,
      sourceFormat: 'silk_v3',
      error: 'SILK_V3 voice decoder (pysilk-mod) is not available for waveform conversion',
    };
  }

  // 3. AMR-NB / AMR-WB / WMA / CAF / AIFF / WEBM -> 24kHz 16-bit mono WAV via FFmpeg (or macOS afconvert)
  let converted = false;
  try {
    execFileSync(
      'ffmpeg',
      ['-y', '-hide_banner', '-loglevel', 'error', '-i', srcPath, '-vn', '-ac', '1', '-ar', '24000', '-c:a', 'pcm_s16le', outWav],
      {
        timeout: 15_000,
        stdio: 'ignore',
        windowsHide: true,
        env: cleanEnv,
      }
    );
    converted = true;
  } catch {
    try { fs.unlinkSync(outWav); } catch {}
    if (process.platform === 'darwin' && fs.existsSync('/usr/bin/afconvert')) {
      try {
        execFileSync('/usr/bin/afconvert', ['-f', 'WAVE', '-d', 'LEI16@24000', srcPath, outWav], {
          timeout: 12_000,
          stdio: 'ignore',
          env: cleanEnv,
        });
        converted = true;
      } catch {}
    }
  }

  if (converted && fs.existsSync(outWav)) {
    const outStat = fs.statSync(outWav);
    if (outStat.size > 44) {
      return {
        ok: true,
        stagedPath: outWav,
        ext: '.wav',
        mimeType: 'audio/wav',
        bytes: outStat.size,
        durationSec: estimateWavDurationSec(outWav),
        transcoded: true,
        sourceFormat: fmt.ext.replace(/^\./, '') || 'audio',
      };
    }
  }

  try { fs.unlinkSync(outWav); } catch {}
  return {
    ok: false,
    sourceFormat: fmt.ext.replace(/^\./, '') || 'unknown',
    error: `Unable to transcode ${fmt.ext || 'audio'} into WAV for inspection`,
  };
}

export function sweepStagedVideoDir(stageDir, { maxAgeMs = 45 * 60 * 1000, nowMs = Date.now() } = {}) {
  try {
    if (!stageDir || !fs.existsSync(stageDir)) return;
    for (const entry of fs.readdirSync(stageDir, { withFileTypes: true })) {
      if (!entry.isFile() || !/^vid_[0-9a-f]{16,64}\./i.test(entry.name)) continue;
      const full = path.join(stageDir, entry.name);
      try {
        const st = fs.statSync(full);
        if (nowMs - st.mtimeMs > maxAgeMs) fs.unlinkSync(full);
      } catch {}
    }
  } catch {}
}

function detectRawVideoFormat(headBuf, nameHint = '') {
  const hintExt = path.extname(String(nameHint || '').trim()).toLowerCase();
  if (headBuf && headBuf.length >= 12) {
    // ISO Base Media File Format (`....ftyp<brand>`)
    if (headBuf.subarray(4, 8).toString('ascii') === 'ftyp') {
      const brand = headBuf.subarray(8, 12).toString('ascii');
      if (brand === 'qt  ' || hintExt === '.mov') {
        return { kind: 'transcode', ext: '.mov' };
      }
      return { kind: 'native', ext: '.mp4' };
    }
    // EBML (WebM / Matroska)
    if (headBuf[0] === 0x1a && headBuf[1] === 0x45 && headBuf[2] === 0xdf && headBuf[3] === 0xa3) {
      if (hintExt === '.mkv') return { kind: 'transcode', ext: '.mkv' };
      return { kind: 'native', ext: '.webm' };
    }
    // RIFF AVI
    if (headBuf.subarray(0, 4).toString('ascii') === 'RIFF' && headBuf.subarray(8, 12).toString('ascii') === 'AVI ') {
      return { kind: 'transcode', ext: '.avi' };
    }
    // FLV
    if (headBuf.subarray(0, 3).toString('ascii') === 'FLV') {
      return { kind: 'transcode', ext: '.flv' };
    }
  }
  if (GEMINI_NATIVE_VIDEO_EXTS.has(hintExt)) {
    return { kind: 'native', ext: hintExt };
  }
  return { kind: 'transcode', ext: hintExt || '.mp4' };
}

/**
 * Stages or transcodes a QQ video bubble or video attachment (.mp4/.webm/.mov/.mkv/.avi)
 * into a strictly sandboxed capability path `vid_<32hex>.(mp4|webm)` ready for
 * Antigravity's multimodal `read_file` video viewer (frames + audio track).
 */
export function stageVideoForInspection(
  srcPath,
  {
    stageDir,
    tokenHex = '',
    originalName = '',
    maxBytes = MAX_VIDEO_BYTES,
  } = {}
) {
  if (!srcPath || !fs.existsSync(srcPath)) {
    return { ok: false, error: 'Video source file not found on disk' };
  }
  const stat = fs.statSync(srcPath);
  if (!stat.isFile() || stat.size <= 0) {
    return { ok: false, error: 'Video source file is empty' };
  }
  if (stat.size > maxBytes) {
    return { ok: false, error: `Video file exceeds ${Math.round(maxBytes / (1024 * 1024))} MB limit` };
  }
  if (!stageDir) {
    return { ok: false, error: 'stageDir is required' };
  }

  fs.mkdirSync(stageDir, { recursive: true });
  sweepStagedVideoDir(stageDir);

  const hex = /^[0-9a-f]{24,64}$/i.test(String(tokenHex || ''))
    ? String(tokenHex).toLowerCase()
    : crypto.randomBytes(16).toString('hex');

  const head = Buffer.alloc(32);
  const fd = fs.openSync(srcPath, 'r');
  try { fs.readSync(fd, head, 0, 32, 0); } finally { fs.closeSync(fd); }

  const fmt = detectRawVideoFormat(head, originalName || srcPath);
  const cleanEnv = buildCleanSubprocessEnv();

  if (fmt.kind === 'native' && GEMINI_NATIVE_VIDEO_EXTS.has(fmt.ext)) {
    const outPath = path.join(stageDir, `vid_${hex}${fmt.ext}`);
    fs.copyFileSync(srcPath, outPath);
    return {
      ok: true,
      stagedPath: outPath,
      ext: fmt.ext,
      mimeType: fmt.ext === '.webm' ? 'video/webm' : 'video/mp4',
      bytes: stat.size,
      transcoded: false,
      sourceFormat: fmt.ext.slice(1),
    };
  }

  const outMp4 = path.join(stageDir, `vid_${hex}.mp4`);
  try {
    execFileSync(
      'ffmpeg',
      [
        '-y', '-hide_banner', '-loglevel', 'error',
        '-i', srcPath,
        '-vf', "scale='min(1280,iw)':-2",
        '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '25', '-pix_fmt', 'yuv420p',
        '-c:a', 'aac', '-b:a', '128k',
        '-movflags', '+faststart',
        outMp4,
      ],
      {
        timeout: 35_000,
        stdio: 'ignore',
        windowsHide: true,
        env: cleanEnv,
      }
    );
  } catch {}

  if (fs.existsSync(outMp4)) {
    const outStat = fs.statSync(outMp4);
    if (outStat.size > 128) {
      return {
        ok: true,
        stagedPath: outMp4,
        ext: '.mp4',
        mimeType: 'video/mp4',
        bytes: outStat.size,
        transcoded: true,
        sourceFormat: fmt.ext.replace(/^\./, '') || 'video',
      };
    }
  }

  return {
    ok: false,
    sourceFormat: fmt.ext.replace(/^\./, '') || 'unknown',
    error: `Unable to stage or transcode ${fmt.ext || 'video'} into MP4 for inspection`,
  };
}
