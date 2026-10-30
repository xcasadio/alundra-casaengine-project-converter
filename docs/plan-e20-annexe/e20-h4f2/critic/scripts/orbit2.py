"""Critic: independent recurrence of the orbit of C75 (0x8007BD8C, my reading) + birth words (0x80035790 table 0x8002357C) checked against ALL 85 replayed keys (keysA).
usage: python -B orbit2.py KEYDIR"""
import json, sys, glob, os, collections
import cx
from cx import s16, u16

TAB = [(u16(a), [s16(a + 2 + 2 * i) for i in range(6)]) for a in range(0x8002357C, 0x800235D0, 14)]
A = lambda ang: s16(0x800204F0 + 2 * (ang & 255))   # X table
B = lambda ang: s16(0x800206F0 + 2 * (ang & 255))   # Y table


def crem(x, d):
    q = abs(x) // d
    q = q if x >= 0 else -q
    return x - q * d


def step(st, held):
    mode, r, ang, dur, p0, p1, p2, p3 = st
    if not held:
        dur -= 1
    if dur <= 0:
        return None
    tgt = p0 if mode == 0 else p1
    if tgt < r:
        r2 = r - p2
        notreached = tgt < r2
    else:
        r2 = r + p2 + (64 if r < p0 else 0)
        notreached = r2 < tgt
    if not notreached:
        r2 = tgt
        mode ^= 1
    ang = (ang + p3) & 255
    return (mode, r2, ang, dur, p0, p1, p2, p3)


def main(kd):
    tot = collections.Counter()
    bad = collections.defaultdict(list)
    for f in sorted(glob.glob(os.path.join(kd, '*.json'))):
        name = os.path.basename(f)[:-5]
        d = json.load(open(f))
        rows = d['rows']
        padhold = d['meta'].get('hold') == 'pad'
        prev = {}
        for i, row in enumerate(rows):
            cur = {}
            for slot, e in row['ents'].items():
                if e['type'] != 19:
                    continue
                key = (slot, e['id'])
                cur[key] = e
                if e['status'] != 2:
                    continue
                if key not in prev:
                    # birth row: check the words against the table
                    rec_tick = row['item']['counter'] - 1
                    rec = [t for t in TAB if t[0] == rec_tick]
                    tot['births'] += 1
                    if not rec:
                        bad['birth_norecord'].append((name, i, rec_tick)); continue
                    p0, p1, p2, p3, base, dur = rec[0][1]
                    exp = dict(w280=p3, w284=1, w288=0, w28c=crem(base + p3 * rec_tick, 256), w290=dur - rec_tick, b274=p0, b27c=p2)
                    for k, v in exp.items():
                        if e[k] != v:
                            bad['birth_word'].append((name, i, k, e[k], v))
                    tot['birth_words_ok'] += 1
                    continue
                pe = prev[key]
                if pe['status'] != 2:
                    continue
                # recurrence from the previous row
                p0 = pe['b274']; p2 = pe['b27c']; p3 = pe['w280']
                # p1: from the table row identified by the birth (p0,p2,p3 identify the record group)
                p1 = {3584: 3584, 2048: 3072}.get(p0)
                held = False
                st = (pe['w284'], pe['w288'], pe['w28c'], pe['w290'], p0, p1, p2, p3)
                if padhold and e['w290'] == pe['w290']:
                    held = True
                nxt = step(st, held)
                if nxt is None:
                    tot['to_release'] += 1
                    continue
                got = (e['w284'], e['w288'], e['w28c'], e['w290'])
                if got != nxt[:4]:
                    bad['recurrence'].append((name, i, slot, got, nxt[:4]))
                else:
                    tot['rec_ok'] += 1
                # position: X(t) = hero.x(t-1) + hero.fx(t-1) + 3*A*r ; Y = hero.y + hero.fy + 2*B*r ; Z = hero.z(t-1)+0x80000  (binary frame)
                if i > 0:
                    h = rows[i - 1]['hero']
                    ex = h['x'] + h['fx'] + 3 * A(nxt[2]) * nxt[1]
                    ey = h['y'] + h['fy'] + 2 * B(nxt[2]) * nxt[1]
                    ez = h['z'] + 0x80000
                    if (e['x'], e['y'], e['z']) == (ex, ey, ez):
                        tot['pos_ok'] += 1
                    else:
                        bad['pos'].append((name, i, slot, (e['x'] - ex, e['y'] - ey, e['z'] - ez), e['status'], e['hb'][:3]))
            prev = cur
    print(kd, dict(tot))
    for k, v in bad.items():
        print(k, len(v), v[:6])
    # classify position mismatches: how many on keys with edge/wall/hurt/etc
    pc = collections.Counter(x[0] for x in bad['pos'])
    print('pos mismatches by key:', dict(pc))


if __name__ == '__main__':
    main(sys.argv[1])
