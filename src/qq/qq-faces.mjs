// NTQQ sysface QDes (without the slash) -> QSid. Keep the primary prompt set
// compact and explicit, while recognizing extended official QQ faces safely.
// A missing ID must never default to 0 (惊讶).
export const QQ_FACE_IDS = Object.freeze({
  微笑: '14', 偷笑: '20', 撇嘴: '1', 委屈: '106', 右哼哼: '103', 大哭: '9',
  流泪: '5', 疑问: '32', 惊讶: '0', 爱心: '66', 再见: '39', 笑哭: '182',
  调皮: '12', 呲牙: '13', 害羞: '6', 得意: '4', 赞: '76', 鼓掌: '99',
  拥抱: '49', 可爱: '21', 坏笑: '101', 我最美: '183', OK: '124', NO: '123',
});

export const MAX_QQ_FACES = 2;

const EXTENDED_FACE_PAIRS = [
  [2, '色'], [3, '发呆'], [7, '闭嘴'], [8, '睡'], [10, '尴尬'], [11, '发怒'],
  [15, '难过'], [16, '酷'], [18, '抓狂'], [19, '吐'], [22, '白眼'], [23, '傲慢'],
  [24, '饥饿'], [25, '困'], [26, '惊恐'], [27, '流汗'], [28, '憨笑'], [29, '悠闲'],
  [30, '奋斗'], [31, '咒骂'], [33, '嘘'], [34, '晕'], [35, '折磨'], [36, '衰'],
  [37, '骷髅'], [38, '敲打'], [41, '发抖'], [42, '爱情'], [43, '跳跳'], [46, '猪头'],
  [53, '蛋糕'], [56, '刀'], [59, '便便'], [60, '咖啡'], [63, '玫瑰'], [64, '凋谢'],
  [67, '心碎'], [74, '太阳'], [75, '月亮'], [77, '踩'], [78, '握手'], [79, '胜利'],
  [85, '飞吻'], [86, '怄火'], [89, '西瓜'], [96, '冷汗'], [97, '擦汗'], [98, '抠鼻'],
  [100, '糗大了'], [102, '左哼哼'], [104, '哈欠'], [105, '鄙视'], [107, '快哭了'],
  [108, '阴险'], [109, '亲亲'], [110, '吓'], [111, '可怜'], [112, '菜刀'], [114, '篮球'],
  [118, '抱拳'], [119, '勾引'], [120, '拳头'], [121, '差劲'], [125, '转圈'], [129, '挥手'],
  [144, '喝彩'], [147, '棒棒糖'], [171, '茶'], [173, '泪奔'], [174, '无奈'], [175, '卖萌'],
  [176, '小纠结'], [177, '喷血'], [178, '斜眼笑'], [179, 'doge'], [180, '惊喜'], [181, '骚扰'],
  [185, '羊驼'], [187, '幽灵'], [201, '点赞'], [212, '托腮'], [262, '脑阔疼'], [263, '沧桑'],
  [265, '辣眼睛'], [266, '哦哟'], [267, '头秃'], [268, '问号脸'], [269, '暗中观察'], [270, 'emm'],
  [271, '吃瓜'], [272, '呵呵哒'], [273, '我酸了'], [274, '太南了'], [277, '汪汪'], [278, '汗'],
  [279, '打脸'], [281, '无眼笑'], [282, '敬礼'], [283, '狂笑'], [284, '面无表情'], [285, '摸鱼'],
  [286, '魔鬼笑'], [287, '哦'], [289, '睁眼'], [293, '摸锦鲤'], [294, '期待'], [297, '拜谢'],
  [299, '牛啊'], [306, '牛气冲天'], [307, '喵喵'], [311, '打call'], [312, '变形'], [314, '仔细分析'],
  [317, '菜汪'], [318, '崇拜'], [319, '比心'], [320, '庆祝'], [324, '吃糖'], [325, '惊吓'],
  [326, '生气'], [332, '举牌牌'], [333, '烟花'], [337, '花朵脸'], [338, '我想开了'], [339, '舔屏'],
  [341, '嗨'], [342, '酸Q'], [343, '我方了'], [344, '大怨种'], [346, '你真棒棒'], [351, '敲敲'],
  [352, '咦'], [353, '拜托'], [355, '可爱捏'], [356, '尊嘟假嘟'],
];

const faceNames = new Map(Object.entries(QQ_FACE_IDS).map(([name, id]) => [id, name]));
const receiveOnly = new Map([['264', '捂脸']]);
const faceIds = new Map(Object.entries(QQ_FACE_IDS));
const faceIdsLower = new Map(Object.entries(QQ_FACE_IDS).map(([name, id]) => [name.toLowerCase(), id]));

for (const [alias, name] of Object.entries({ 傲娇: '右哼哼', 哭泣: '大哭', 震惊: '惊讶' })) {
  faceIds.set(alias, QQ_FACE_IDS[name]);
  faceIdsLower.set(alias.toLowerCase(), QQ_FACE_IDS[name]);
}

for (const [numId, name] of EXTENDED_FACE_PAIRS) {
  const id = String(numId);
  if (!faceNames.has(id)) faceNames.set(id, name);
  if (!faceIds.has(name)) faceIds.set(name, id);
  if (!faceIdsLower.has(name.toLowerCase())) faceIdsLower.set(name.toLowerCase(), id);
}

for (const [alias, id] of [
  ['捂脸', '264'], ['狗头', '277'], ['旺柴', '277'], ['滑稽', '178'], ['斜眼', '178'],
  ['流汗黄豆', '278'], ['哭', '5'], ['哭哭', '106'], ['大笑', '283'],
  ['笑死', '182'], ['破防', '173'], ['问号', '268'], ['猫猫', '307'],
  ['贴贴', '319'], ['强', '76'], ['抱抱', '49'],
]) {
  if (!faceIds.has(alias)) faceIds.set(alias, id);
  if (!faceIdsLower.has(alias.toLowerCase())) faceIdsLower.set(alias.toLowerCase(), id);
}

export function qqFaceIdToName(id) {
  const key = String(id ?? '').trim();
  return faceNames.get(key) ?? receiveOnly.get(key) ?? '';
}

export function qqFaceNameToId(nameOrId) {
  const key = String(nameOrId ?? '').trim().replace(/^\/+/, '');
  if (!key) return '';
  if (faceNames.has(key) || receiveOnly.has(key)) return key;
  return faceIds.get(key) ?? faceIdsLower.get(key.toLowerCase()) ?? '';
}

export function faceMarker(id) {
  const key = String(id ?? '');
  return '[表情:' + (faceNames.get(key) ?? receiveOnly.get(key) ?? key) + ']';
}

function resolveOutboundFaceId(rawKey) {
  if (!rawKey) return '';
  if (faceNames.has(rawKey) || receiveOnly.has(rawKey)) return rawKey;
  return faceIds.get(rawKey) ?? faceIdsLower.get(rawKey.toLowerCase()) ?? '';
}

export function stripValidFaceMarkers(plain) {
  let out = '';
  let cursor = 0;
  for (const { index } of plain.matchAll(/\[{1,2}\s*(?:表情|CQ)\s*[:：]/gi)) {
    const match = /^\[(?:表情[:：]([^\r\n[\]]{1,12})|CQ:face,id=(\d{1,3}))\]/.exec(plain.slice(index));
    const key = match?.[1]?.trim() ?? match?.[2];
    const id = resolveOutboundFaceId(key);
    if (!id) continue;
    out += plain.slice(cursor, index);
    cursor = index + match[0].length;
  }
  out += plain.slice(cursor);
  return out.replace(/ {2,}/g, ' ').trim();
}

// One code unit per face lets splitForQQ keep its newline and UTF-16 rules.
// Only recorded offsets carry meaning. A literal U+FFFC remains user text.
export function parseFaceMarkers(plain, remaining = MAX_QQ_FACES) {
  const faces = [];
  let text = '';
  let cursor = 0;
  for (const { index } of plain.matchAll(/\[{1,2}\s*(?:表情|CQ)\s*[:：]/gi)) {
    const match = /^\[(?:表情[:：]([^\r\n[\]]{1,12})|CQ:face,id=(\d{1,3}))\]/.exec(plain.slice(index));
    const key = match?.[1]?.trim() ?? match?.[2];
    const id = resolveOutboundFaceId(key);
    if (!id) return { error: 'Unknown face or CQ code. Use [表情:偷笑] or plain text.' };
    if (faces.length >= remaining) return { error: 'Use at most ' + MAX_QQ_FACES + ' QQ faces per qq_send.' };
    text += plain.slice(cursor, index);
    faces.push({ offset: text.length, id });
    text += '\ufffc';
    cursor = index + match[0].length;
  }
  return { text: text + plain.slice(cursor), faces };
}

export function faceBubble(chunk, faces, start) {
  const segments = [];
  let content = '';
  let cursor = 0;
  function appendText(text) {
    if (!text) return;
    segments.push({ type: 'text', data: { text } });
    content += text;
  }
  for (const { offset, id } of faces) {
    const at = offset - start;
    if (at < 0 || at >= chunk.length) continue;
    appendText(chunk.slice(cursor, at));
    segments.push({ type: 'face', data: { id } });
    content += faceMarker(id);
    cursor = at + 1;
  }
  appendText(chunk.slice(cursor));
  return { segments, content };
}

export function splitTextWithQqFaces(text, { allowFaces = true } = {}) {
  const str = String(text ?? '');
  if (!allowFaces) {
    const stripped = stripValidFaceMarkers(str);
    return stripped ? [{ type: 'text', data: { text: stripped } }] : [];
  }
  const plan = parseFaceMarkers(str, Infinity);
  if (plan.error) return str ? [{ type: 'text', data: { text: str } }] : [];
  return faceBubble(plan.text, plan.faces, 0).segments;
}
