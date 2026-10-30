import json, sys, collections
import m2_driver as D
from m2_driver import *
T = sys.argv[1]
# ---- cancel
d = json.load(open(T + '/vec_water2_cancel_80034C54.json'))
cnt = collections.Counter(); shown = 0
for v in d['vectors']:
    m = Mem(v['reads']); jr = []
    try:
        water_cancel(m, jr)
    except KeyError as ex:
        cnt['unlisted'] += 1; continue
    exp_w = {(a, sz): val for a, sz, val in v['writes']}
    exp_j = [(j[0], j[1], j[2]) for j in v.get('journal', [])]
    ok = m.stores == exp_w and [(a, b, c) for a, b, c in jr] == [(a, b, c) for a, b, c in exp_j]
    cnt['ok' if ok else 'bad'] += 1
    if not ok and shown < 3:
        shown += 1; print('BAD', v['id'], m.stores, exp_w, jr, exp_j)
print('cancel', dict(cnt))
# ---- heal
d = json.load(open(T + '/vec_water2_heal_full_80033274.json'))
v = d['vectors'][0]; w = dict(v); w.pop('slot_status', None)
print(json.dumps(w)[:1200]); print(set(k for v in d['vectors'] for k in v))
print(collections.Counter(tuple(v['args']) for v in d['vectors']).most_common(4))

def heal(v, mut=None):
    m = Mem(v['reads']); jr = []
    a0 = v['args'][0]
    mask = v.get('effect_mask'); mask = 0xFFFFFFFF if mask is None else mask
    m.wr(a0 + 0x14, 4, m.rs(a0 + 0x18))
    for i in range(8):
        jr.append((0, 'effect_3BDD8', [0, 14, 0, m.rs(HERO + 0x114) & M, m.rs(HERO + 0x118) & M, (m.rs(HERO + 0x11C) + 0x80000) & M]))
        if (mask >> i) & 1:
            a = FX_PTR
            m.wr(a + 0x3C, 4, m.rs(a + 0x3C) + (s16(TAB_X + 2 * (4 * i)) << 11))
            m.wr(a + 0x40, 4, m.rs(a + 0x40) + (s16(TAB_Y + 2 * (4 * i)) << 11))
            idx = (8 + 4 * i) & 31
            m.wr(a + 0x5C, 4, 0x30000)
            m.wr(a + 0x54, 4, s16(TAB_X + 2 * idx) * 448)
            m.wr(a + 0x58, 4, s16(TAB_Y + 2 * idx) * 448)
    return m, jr
from m2_driver import s16, TAB_X, TAB_Y
cnt = collections.Counter(); shown = 0
for v in d['vectors']:
    try:
        m, jr = heal(v)
    except KeyError:
        cnt['unlisted'] += 1; continue
    exp_w = {(a, sz): val for a, sz, val in v['writes']}
    exp_j = [(j[0], j[1], j[2]) for j in v.get('journal', [])]
    ok = m.stores == exp_w and [(a, b, c) for a, b, c in jr] == [(a, b, c) for a, b, c in exp_j]
    cnt[('ok' if ok else 'bad', v['binary_only'], v['a0_is_hero'])] += 1
    if not ok and shown < 3:
        shown += 1; print('BAD', v['id'], v['args'], m.stores, exp_w, jr[:2], exp_j[:2])
print('heal', dict(cnt))
