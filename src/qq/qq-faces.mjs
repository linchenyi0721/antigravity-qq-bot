// Bidirectional mapping for QQ official system faces (`elementType === 6` / OneBot `face`).
// Converts numeric face IDs (e.g. `[表情:5]` -> `[表情:流泪]`, `[表情:277]` -> `[表情:汪汪]`)
// for incoming messages and parses `[表情:汪汪]` inside outbound text bubbles into native QQ faces.

const RAW_FACE_PAIRS = [
  [0, '惊讶'], [1, '撇嘴'], [2, '色'], [3, '发呆'], [4, '得意'],
  [5, '流泪'], [6, '害羞'], [7, '闭嘴'], [8, '睡'], [9, '大哭'],
  [10, '尴尬'], [11, '发怒'], [12, '调皮'], [13, '呲牙'], [14, '微笑'],
  [15, '难过'], [16, '酷'], [18, '抓狂'], [19, '吐'], [20, '偷笑'],
  [21, '可爱'], [22, '白眼'], [23, '傲慢'], [24, '饥饿'], [25, '困'],
  [26, '惊恐'], [27, '流汗'], [28, '憨笑'], [29, '悠闲'], [30, '奋斗'],
  [31, '咒骂'], [32, '疑问'], [33, '嘘'], [34, '晕'], [35, '折磨'],
  [36, '衰'], [37, '骷髅'], [38, '敲打'], [39, '再见'], [41, '发抖'],
  [42, '爱情'], [43, '跳跳'], [46, '猪头'], [49, '拥抱'], [53, '蛋糕'],
  [56, '刀'], [59, '便便'], [60, '咖啡'], [63, '玫瑰'], [64, '凋谢'],
  [66, '爱心'], [67, '心碎'], [74, '太阳'], [75, '月亮'], [76, '赞'],
  [77, '踩'], [78, '握手'], [79, '胜利'], [85, '飞吻'], [86, '怄火'],
  [89, '西瓜'], [96, '冷汗'], [97, '擦汗'], [98, '抠鼻'], [99, '鼓掌'],
  [100, '糗大了'], [101, '坏笑'], [102, '左哼哼'], [103, '右哼哼'], [104, '哈欠'],
  [105, '鄙视'], [106, '委屈'], [107, '快哭了'], [108, '阴险'], [109, '亲亲'],
  [110, '吓'], [111, '可怜'], [112, '菜刀'], [114, '篮球'], [118, '抱拳'],
  [119, '勾引'], [120, '拳头'], [121, '差劲'], [123, 'NO'], [124, 'OK'],
  [125, '转圈'], [129, '挥手'], [144, '喝彩'], [147, '棒棒糖'], [171, '茶'],
  [173, '泪奔'], [174, '无奈'], [175, '卖萌'], [176, '小纠结'], [177, '喷血'],
  [178, '斜眼笑'], [179, 'doge'], [180, '惊喜'], [181, '骚扰'], [182, '笑哭'],
  [183, '我最美'], [185, '羊驼'], [187, '幽灵'], [201, '点赞'], [212, '托腮'],
  [262, '脑阔疼'], [263, '沧桑'], [264, '捂脸'], [265, '辣眼睛'], [266, '哦哟'],
  [267, '头秃'], [268, '问号脸'], [269, '暗中观察'], [270, 'emm'], [271, '吃瓜'],
  [272, '呵呵哒'], [273, '我酸了'], [274, '太南了'], [277, '汪汪'], [278, '汗'],
  [279, '打脸'], [281, '无眼笑'], [282, '敬礼'], [283, '狂笑'], [284, '面无表情'],
  [285, '摸鱼'], [286, '魔鬼笑'], [287, '哦'], [289, '睁眼'], [293, '摸锦鲤'],
  [294, '期待'], [297, '拜谢'], [299, '牛啊'], [306, '牛气冲天'], [307, '喵喵'],
  [311, '打call'], [312, '变形'], [314, '仔细分析'], [317, '菜汪'], [318, '崇拜'],
  [319, '比心'], [320, '庆祝'], [324, '吃糖'], [325, '惊吓'], [326, '生气'],
  [332, '举牌牌'], [333, '烟花'], [337, '花朵脸'], [338, '我想开了'], [339, '舔屏'],
  [341, '嗨'], [342, '酸Q'], [343, '我方了'], [344, '大怨种'], [346, '你真棒棒'],
  [351, '敲敲'], [352, '咦'], [353, '拜托'], [355, '可爱捏'], [356, '尊嘟假嘟'],
];

const ID_TO_NAME = new Map();
const NAME_TO_ID = new Map();
for (const [id, name] of RAW_FACE_PAIRS) {
  ID_TO_NAME.set(String(id), name);
  if (!NAME_TO_ID.has(name.toLowerCase())) {
    NAME_TO_ID.set(name.toLowerCase(), String(id));
  }
}

// Helpful natural aliases models commonly write
const ALIASES = [
  ['狗头', '277'], ['旺柴', '277'], ['滑稽', '178'], ['斜眼', '178'],
  ['流汗黄豆', '278'], ['哭', '5'], ['哭哭', '106'], ['大笑', '283'],
  ['笑死', '182'], ['破防', '173'], ['问号', '268'], ['猫猫', '307'],
  ['贴贴', '319'], ['强', '76'], ['抱抱', '49'],
];
for (const [alias, id] of ALIASES) {
  if (!NAME_TO_ID.has(alias.toLowerCase())) {
    NAME_TO_ID.set(alias.toLowerCase(), id);
  }
}

export function qqFaceIdToName(id) {
  const key = String(id ?? '').trim();
  return ID_TO_NAME.get(key) || '';
}

export function qqFaceNameToId(nameOrId) {
  const key = String(nameOrId ?? '').trim().replace(/^\/+/, '');
  if (!key) return '';
  if (/^\d+$/.test(key) && ID_TO_NAME.has(key)) return key;
  return NAME_TO_ID.get(key.toLowerCase()) || '';
}

const INLINE_FACE_RE = /(?:\[表情[:：]\s*([^\]\s]{1,16})\s*\]|\[CQ:face,id=([^\],\s]{1,16})[^\]]*\])/gi;

/**
 * Splits a plain-text QQ bubble containing `[表情:斜眼笑]` / `[表情:277]` / `[CQ:face,id=277]` into
 * OneBot `{ type: 'text' }` + `{ type: 'face', data: { id } }` segments.
 * Unrecognized `[表情:xxx]` tags (or all face tags when `allowFaces === false`)
 * are cleanly stripped so raw bracket codes and unwanted yellow faces never leak.
 */
export function splitTextWithQqFaces(text, { allowFaces = true } = {}) {
  const str = String(text ?? '');
  if (!str.includes('[表情') && !/\[CQ:face/i.test(str)) {
    return str ? [{ type: 'text', data: { text: str } }] : [];
  }
  if (!allowFaces) {
    INLINE_FACE_RE.lastIndex = 0;
    const stripped = str.replace(INLINE_FACE_RE, '').replace(/ {2,}/g, ' ').trim();
    return stripped ? [{ type: 'text', data: { text: stripped } }] : [];
  }
  const out = [];
  let lastIdx = 0;
  INLINE_FACE_RE.lastIndex = 0;
  let m;
  while ((m = INLINE_FACE_RE.exec(str)) !== null) {
    if (m.index > lastIdx) {
      out.push({ type: 'text', data: { text: str.slice(lastIdx, m.index) } });
    }
    const fid = qqFaceNameToId(m[1] || m[2]);
    if (fid) {
      out.push({ type: 'face', data: { id: fid } });
    }
    lastIdx = m.index + m[0].length;
  }
  if (lastIdx < str.length) {
    out.push({ type: 'text', data: { text: str.slice(lastIdx) } });
  }
  return out.filter((s) => s.type !== 'text' || s.data.text.length > 0);
}
