"""build_table_b.py - E20.h3e1 T0c (revision 1.3), from build_table_b.py of T0a (b): the table of the expected ticks, arc by arc, written BEFORE any test or probe exists.
Every value is copied from a cited line of a key of the annex (`e20-h3e/r2-m10/keys/A`, `r2-main`); nothing is interpolated.
The ticks are found in the .tsv by the rules of card.py (the table builder of the oracle round) and then compared with the relative
ticks the plan writes (section 1.30.4c, T1): a difference is printed as MISMATCH and is a STOP.
usage: python -B build_table_b.py KEYS_A_DIR R2MAIN_DIR [GIFT12_FILE]
"""
import os
import sys
import re

KA = sys.argv[1]
RM = sys.argv[2]
G12 = sys.argv[3] if len(sys.argv) > 3 else None
OUT = []
BAD = []


def load(name):
    path = os.path.join(KA, 'dep_%s.tsv' % name)
    lines = open(path, encoding='utf-8').read().split('\n')
    cols = lines[1].split('\t')
    rows = {}
    for i, l in enumerate(lines[2:], start=3):
        if not l.strip():
            continue
        r = dict(zip(cols, l.split('\t')))
        r['_line'] = i
        rows[int(r['t'])] = r
    if (max(rows) != 395 and not name.startswith('wb_')) or min(rows) != 1 or not lines[0].endswith('K=245'):
        BAD.append(('load', name, 'the key must run t = 1..395 with K=245', (min(rows), max(rows), lines[0][-8:])))
    return 'dep_%s.tsv' % name, rows, lines[0]


def f(v):
    return None if v == '-' else float(v)


def row_text(r):
    return 'hero (%s, %s, z %s) PV %s anim %s | bomb (%s, %s, z %s) st %s | Result %s | pc %s ops %s | child st %s (%s, %s, z %s) ground %s | money %s | sway %s' % (
        r['hx'], r['hy'], r['hz'], r['hp'], r['hanim'], r['bx'], r['by'], r['bz'], r['bst'], r['res'], r['bpc'], r['ops'], r['cst'], r['cx'], r['cy'], r['cz'], r['cgr'], r['money'], r['sway'])


def emit(arc, what, t, K, r, fn, expect_k=None, extra=''):
    kk = ('%+d' % (t - K)) if K is not None else '-'
    cite = '%s:%d' % (fn, r['_line'])
    flag = ''
    if expect_k is not None and (t - K) != expect_k:
        flag = ' **MISMATCH (plan K%+d)**' % expect_k
        BAD.append((arc, what, t - K, expect_k))
    OUT.append('| %s | %s | %d | K%s | %s%s | %s |' % (arc, what, t, kk, (extra + ' ' if extra else '') + row_text(r), flag, cite))


def first(rows, pred, after=0):
    for t in sorted(rows):
        if t > after and pred(rows[t]):
            return t
    return None


def ops(r):
    return r['ops'].split(',')


def check(arc, what, cond):
    if not cond:
        BAD.append((arc, what, 'condition false', ''))
        OUT.append('| %s | CHECK FAILED: %s | | | | |' % (arc, what))


def all_rows(arc, what, rows, fn, pred, text):
    bad = [t for t in sorted(rows) if not pred(rows[t])]
    if bad:
        BAD.append((arc, what, 'rows %s' % bad[:5], ''))
    first_l = rows[min(rows)]['_line']
    last_l = rows[max(rows)]['_line']
    OUT.append('| %s | %s (every tick t = %d..%d) | %d..%d | - | %s%s | %s:%d-%d |' % (
        arc, what, min(rows), max(rows), min(rows), max(rows), text, ' **FAILED at %s**' % bad[:5] if bad else '', fn, first_l, last_l))


# ---------------------------------------------------------------- the rock after the opening: (r2) walk-away arcs
def r2(arc, name, vu_k, child_ground_xy, hx_hint):
    fn, rows, hdr = load(name)
    K = first(rows, lambda r: r['bst'] == '3')
    OUT.append('')
    OUT.append('**%s** key `%s` (%s)' % (arc, fn, hdr[2:]))
    OUT.append('')
    OUT.append('| arc | assertion | t | K+ | key row | cite |')
    OUT.append('|---|---|---|---|---|---|')
    t4 = rows[4]
    emit(arc, 'tick 4, the end of the press: the bomb is born in the hands', 4, K, t4, fn)
    check(arc, 'the bomb is born at tick 4 (status 2 since E20.h3e0b, the birth tick is joined)', t4['bst'] == '2')
    rest = first(rows, lambda r: r['bst'] != '0' and r['bz'] == '0.00' and r['bx'] == rows[K]['bx'] and r['by'] == rows[K]['by'], after=50)
    emit(arc, 'the bomb at rest (card.py rule)', rest, K, rows[rest], fn)
    emit(arc, 'K: the bomb passes to status 3', K, K, rows[K], fn)
    vu = first(rows, lambda r: '95' in ops(r) and r['res'] == '1')
    emit(arc, 'vu: 0x95 returns 1, 0x8E starts, the sway word rises', vu, K, rows[vu], fn, expect_k=vu_k)
    sway = [t for t in sorted(rows) if rows[t]['sway'] == '1']
    check(arc, 'the sway word is 1 exactly from vu to vu+24', sway == list(range(vu, vu + 25)))
    emit(arc, 'vu+24: the last tick of the sway word at 1', vu + 24, K, rows[vu + 24], fn)
    t8f = first(rows, lambda r: '8F' in ops(r))
    emit(arc, 'vu+25: 0x8F (the sway word at 0) and 0x8B (the child is born)', t8f, K, rows[t8f], fn, expect_k=vu_k + 25)
    check(arc, 'the sway word is 0 at vu+25 and the child is born (status 1)', t8f == vu + 25 and rows[t8f]['sway'] == '0' and rows[t8f]['cst'] == '1' and '8B' in ops(rows[t8f]))
    t5b = first(rows, lambda r: '5B' in ops(r))
    emit(arc, 'vu+26: 0x5B and 0x5E (the jump starts)', t5b, K, rows[t5b], fn, expect_k=vu_k + 26)
    check(arc, '5B and 5E on the same tick', '5E' in ops(rows[t5b]))
    ground = first(rows, lambda r: r['cgr'] == '1', after=t5b)
    emit(arc, 'vu+52: the child is on the ground', ground, K, rows[ground], fn, expect_k=vu_k + 52)
    check(arc, 'the child lands at %s' % (child_ground_xy,), (f(rows[ground]['cx']), f(rows[ground]['cy'])) == child_ground_xy)
    t8d = first(rows, lambda r: '59' in ops(r))
    emit(arc, 'vu+53: 0x8D passes, then 0x59', t8d, K, rows[t8d], fn, expect_k=vu_k + 53)
    check(arc, '8D and 59 on the same tick', '8D' in ops(rows[t8d]))
    last = max(rows)
    emit(arc, 'the last tick of the key: money 0, PV 10, the program still on 0xFF (pc 6464)', last, K, rows[last], fn)
    all_rows(arc, 'money 0 and PV 10', rows, fn, lambda r: r['money'] == '0' and r['hp'] == '10', 'money 0, PV 10')
    check(arc, 'the program is at pc 6464 from vu+53 to the end', all(rows[t]['bpc'] == '6464' for t in range(t8d, last + 1)))
    return fn, rows, K


r2('(r2a)', 'wa_east_156', 25, (171.0, 440.0), 156)
r2('(r2b)', 'wa_east_163', 21, (171.0, 440.0), 163)
r2('(r2c)', 'wa_north_492', 18, (252.0, 494.0), 252)

# ---------------------------------------------------------------- (r3a) the child picked up in the air
arc = '(r3a)'
fn, rows, hdr = load('north_492')
K = first(rows, lambda r: r['bst'] == '3')
OUT += ['', '**%s** key `%s` (%s)' % (arc, fn, hdr[2:]), '', '| arc | assertion | t | K+ | key row | cite |', '|---|---|---|---|---|---|']
emit(arc, 'tick 4: the bomb is born', 4, K, rows[4], fn)
emit(arc, 'K', K, K, rows[K], fn)
vu = first(rows, lambda r: '95' in ops(r) and r['res'] == '1')
emit(arc, 'vu: 0x95 returns 1', vu, K, rows[vu], fn, expect_k=18)
mon = first(rows, lambda r: r['money'] != '0')
emit(arc, 'the gain: money 0 -> 5, the child in the air (the LAST assertion of the arc)', mon, K, rows[mon], fn, expect_k=67)
emit(arc, 'the tick before the gain: money 0', mon - 1, K, rows[mon - 1], fn)
check(arc, 'money 5 and the child at (252, 488, z 22) in flight at the gain tick', rows[mon]['money'] == '5' and (f(rows[mon]['cx']), f(rows[mon]['cy']), f(rows[mon]['cz'])) == (252.0, 488.0, 22.0) and rows[mon]['cgr'] == '0')
check(arc, 'the money is 0 before the gain', all(rows[t]['money'] == '0' for t in range(1, mon)))

# ---------------------------------------------------------------- (r3b) walk away then back
arc = '(r3b)'
fn, rows, hdr = load('wb_east_156')
K = first(rows, lambda r: r['bst'] == '3')
OUT += ['', '**%s** key `%s` (%s)' % (arc, fn, hdr[2:]), '', '| arc | assertion | t | K+ | key row | cite |', '|---|---|---|---|---|---|']
emit(arc, 'K', K, K, rows[K], fn)
vu = first(rows, lambda r: '95' in ops(r) and r['res'] == '1')
emit(arc, 'vu', vu, K, rows[vu], fn, expect_k=25)
ground = first(rows, lambda r: r['cgr'] == '1', after=vu + 26)
emit(arc, 'the child on the ground', ground, K, rows[ground], fn, expect_k=77)
t8d = first(rows, lambda r: '59' in ops(r))
emit(arc, '0x8D passes, then 0x59', t8d, K, rows[t8d], fn, expect_k=78)
t326 = rows[326]
emit(arc, 'tick 326: the first tick of Right held (the return)', 326, K, t326, fn, expect_k=81)
mon = first(rows, lambda r: r['money'] != '0')
emit(arc, 'the gain: money 0 -> 5, Alundra at (158.44, 440) (the LAST assertion of the arc)', mon, K, rows[mon], fn, expect_k=109)
check(arc, 'tick 354 and Alundra at (158.44, 440) at the gain tick', mon == 354 and (f(rows[mon]['hx']), f(rows[mon]['hy'])) == (158.44, 440.0))
check(arc, 'the money is 0 before the gain', all(rows[t]['money'] == '0' for t in range(1, mon)))

# ---------------------------------------------------------------- (r4b) (150, 440) too short
arc = '(r4b)'
fn, rows, hdr = load('east_150')
K = first(rows, lambda r: r['bst'] == '3')
OUT += ['', '**%s** key `%s` (%s)' % (arc, fn, hdr[2:]), '', '| arc | assertion | t | K+ | key row | cite |', '|---|---|---|---|---|---|']
emit(arc, 'tick 73: the bomb at rest at 191.34', 73, K, rows[73], fn)
check(arc, 'the bomb at rest in x = 191.34 at tick 73', rows[73]['bx'] == '191.34' and rows[73]['bst'] == '2')
emit(arc, 'K', K, K, rows[K], fn)
s4 = first(rows, lambda r: r['bst'] == '4')
emit(arc, 'K+53: the bomb passes to status 4 (the end of the explosion)', s4, K, rows[s4], fn, expect_k=53)
s0 = first(rows, lambda r: r['bst'] == '0', after=K)
emit(arc, 'K+54: the slot is free', s0, K, rows[s0], fn, expect_k=54)
all_rows(arc, 'Result 0', rows, fn, lambda r: r['res'] == '0', 'Result 0')
all_rows(arc, 'PV 10 and money 0', rows, fn, lambda r: r['hp'] == '10' and r['money'] == '0', 'PV 10, money 0')
check(arc, 'the rock program never leaves pc 6413 after tick 2', all(rows[t]['bpc'] == '6413' for t in range(2, max(rows) + 1)))

# ---------------------------------------------------------------- (r4c) rebound
arc = '(r4c)'
fn, rows, hdr = load('reb_198')
K = first(rows, lambda r: r['bst'] == '3')
OUT += ['', '**%s** key `%s` (%s)' % (arc, fn, hdr[2:]), '', '| arc | assertion | t | K+ | key row | cite |', '|---|---|---|---|---|---|']
emit(arc, 'tick 76: the bomb is at rest at 168.25 after the rebound', 76, K, rows[76], fn)
check(arc, 'the bomb at rest in x = 168.25 at tick 76 (z 0, status 2)', rows[76]['bx'] == '168.25' and rows[76]['bz'] == '0.00' and rows[76]['bst'] == '2')
check(arc, 'the bomb x does not move from tick 76 to K', len({rows[t]['bx'] for t in range(76, K + 1)}) == 1)
emit(arc, 'K', K, K, rows[K], fn)
all_rows(arc, 'Result 0', rows, fn, lambda r: r['res'] == '0', 'Result 0')
all_rows(arc, 'PV 10 and money 0', rows, fn, lambda r: r['hp'] == '10' and r['money'] == '0', 'PV 10, money 0')

# ---------------------------------------------------------------- (h1) the hurt throw
arc = '(h1)'
fn, rows, hdr = load('east_176')
K = first(rows, lambda r: r['bst'] == '3')
OUT += ['', '**%s** key `%s` (%s)' % (arc, fn, hdr[2:]), '', '| arc | assertion | t | K+ | key row | cite |', '|---|---|---|---|---|---|']
emit(arc, 'tick 4: the bomb is born', 4, K, rows[4], fn)
emit(arc, 'tick 50: Square, the throw', 50, K, rows[50], fn)
emit(arc, 'tick 72: the bomb at rest on the face (205.00)', 72, K, rows[72], fn)
check(arc, 'the bomb at rest in x = 205.00 at tick 72', rows[72]['bx'] == '205.00' and rows[72]['bst'] == '2')
emit(arc, 'K', K, K, rows[K], fn)
vu = first(rows, lambda r: '95' in ops(r) and r['res'] == '1')
emit(arc, 'vu and the hurt tick: 0x95 returns 1, PV 10 -> 5, anim 49', vu, K, rows[vu], fn, expect_k=21)
check(arc, 'PV 5 and anim 49 at vu, PV 10 on the tick before', rows[vu]['hp'] == '5' and rows[vu]['hanim'] == '49' and rows[vu - 1]['hp'] == '10')
t8b = first(rows, lambda r: '8B' in ops(r))
emit(arc, 'K+46: 0x8F and 0x8B, the recoil has ended at 149.00', t8b, K, rows[t8b], fn, expect_k=46)
check(arc, 'Alundra at x = 149.00 at K+46', rows[t8b]['hx'] == '149.00')
t5b = first(rows, lambda r: '5B' in ops(r))
emit(arc, 'K+47: 0x5B and 0x5E', t5b, K, rows[t5b], fn, expect_k=47)
ground = first(rows, lambda r: r['cgr'] == '1', after=t5b)
emit(arc, 'K+73: the child on the ground in (171, 440)', ground, K, rows[ground], fn, expect_k=73)
t8d = first(rows, lambda r: '59' in ops(r))
emit(arc, 'K+74: 0x8D passes, then 0x59', t8d, K, rows[t8d], fn, expect_k=74)
last = max(rows)
emit(arc, 'the last tick of the key: PV 5, money 0', last, K, rows[last], fn)
check(arc, 'PV 5 from vu to the end, money 0 all along, one hit only', all(rows[t]['hp'] == '5' for t in range(vu, last + 1)) and all(rows[t]['money'] == '0' for t in rows))
check(arc, 'the child is never picked up (money 0) and sits at (171, 440)', (f(rows[last]['cx']), f(rows[last]['cy'])) == (171.0, 440.0))

# ---------------------------------------------------------------- (r1) the rock block
arc = '(r1)'
bfn = os.path.join(KA, 'block_first_ticks.txt')
bl = open(bfn, encoding='utf-8').read().split('\n')
OUT += ['', '**%s** key `block_first_ticks.txt`' % arc, '', '| arc | assertion | t | cite |', '|---|---|---|---|']
for t, v in ((1, '160.00'), (2, '160.00'), (3, '159.50'), (21, '65.00'), (22, '64.00'), (23, '64.00')):
    ln = bl[t + 1]
    check(arc, 'tick %d z %s' % (t, v), ('t%02d ' % t) in ln and ('z %s ' % v) in ln)
    OUT.append('| %s | tick %d: z %s | %d | block_first_ticks.txt:%d `%s` |' % (arc, t, v, t, t + 2, ln[:60]))
check(arc, 'z = 64.00 from tick 22 on (lines 24-30)', all(('z 64.00' in bl[t + 1]) for t in range(22, 29)))
check(arc, 'the program ops 2B,62,95,4B from tick 3, pc 6413 from tick 2', all('2B,62,95,4B' in bl[t + 1] and 'pc offset  6413' in bl[t + 1] for t in range(3, 29)))

# ---------------------------------------------------------------- (g1), (g2), (g5): the gift
OUT += ['', '**(g1)/(g2)/(g5)** the gift of B[8]', '', '| arc | assertion | cite |', '|---|---|---|']
g = lambda n: open(os.path.join(KA, n), encoding='utf-8').read().split('\n')
a = g('gift_bag0_G215_G712.txt')
check('(g1)', 'frame 1 gives the bomb', a[2].startswith('frame  1 : 0x82 events [(\'0x82\', \'owner=hero\'), (\'82:Result=1\', \'0x23\')] ; count(0x23) after the frame = 1 ; equipped item id 0'))
check('(g1)', 'before the frame 1: count 0, equipped 0', 'count of the item 0x23 before frame 1: 0 ; equipped item id (stats+0xC): 0' in a[0])
check('(g1)', 'frames 2, 3, 6: no 0x82, count 1, equipped 0', all(a[i].endswith('events [] ; count(0x23) after the frame = 1 ; equipped item id 0') for i in (3, 4, 5)))
OUT.append('| (g1) | before frame 1: the bomb count 0, equipped item 0, G215 and G712 raised | gift_bag0_G215_G712.txt:1-2 |')
OUT.append('| (g1) | frame 1: `0x82` (owner Alundra), Result=1, count(0x23) 0 -> 1, equipped item 0 (the bomb is not equipped) | gift_bag0_G215_G712.txt:3 |')
OUT.append('| (g1) | frames 2, 3 and 6 (the frames 4 and 5 are not printed: the key prints a frame only when it holds a `0x82` event, m10_gift.py): no `0x82`, count 1, equipped item 0 | gift_bag0_G215_G712.txt:4-6 |')
b = g('gift_bag1_G215_G712.txt')
check('(g5)', 'frame 1 Result=0, count 1, equipped 35', b[2].startswith('frame  1 : 0x82 events [(\'0x82\', \'owner=hero\'), (\'82:Result=0\', \'0x23\')] ; count(0x23) after the frame = 1 ; equipped item id 35'))
check('(g5)', 'before: count 1, equipped 35', 'count of the item 0x23 before frame 1: 1 ; equipped item id (stats+0xC): 35' in b[0])
check('(g5)', 'frames 2, 3, 6: no 0x82, count 1, equipped 35', all(b[i].endswith('events [] ; count(0x23) after the frame = 1 ; equipped item id 35') for i in (3, 4, 5)))
OUT.append('| (g5) | before frame 1: count 1, equipped item 35 | gift_bag1_G215_G712.txt:1 |')
OUT.append('| (g5) | frame 1: `0x82`, Result=0, count 1, equipped item 35 (unchanged) | gift_bag1_G215_G712.txt:3 |')
OUT.append('| (g5) | frames 2, 3, 6: no `0x82`, count 1, equipped 35 | gift_bag1_G215_G712.txt:4-6 |')
for n, lab in (('gift_bag0_G215_only.txt', 'G215 alone'), ('gift_bag0_G712_only.txt', 'G712 alone'), ('gift_bag0_G215_G712_G714.txt', 'G215 + G712 + G714'), ('gift_bag0_noflag.txt', 'no flag')):
    c = g(n)
    check('(g2)', '%s: frames 1, 2, 3, 6 without 0x82, count 0' % lab, all(c[i].endswith('events [] ; count(0x23) after the frame = 0 ; equipped item id 0') for i in (2, 3, 4, 5)))
    OUT.append('| (g2) | %s: before count 0; frames 1, 2, 3, 6 (4 and 5 not printed = no event): no `0x82`, count 0, equipped 0 | %s:1-6 |' % (lab, n))
if G12:
    c = g(os.path.basename(G12)) if os.path.dirname(G12) == KA else open(G12, encoding='utf-8').read().split('\n')
    check('(g2)', 'no flag, 12 frames: no 0x82 at all, count 0', c[0].startswith('GIFT bag=0 flags=[] ') and all(l.endswith('events [] ; count(0x23) after the frame = 0 ; equipped item id 0') for l in c[2:-2]) and 'frame 12 :' in c[-3])
    OUT.append('| (g2) | no flag, ticks 1 to 12 (the plan writes 12 for this line; the key of the round stops at 6: this key is the same script with 12 ticks, `gift_bag0_noflag_12.txt`, its frames 1-3 identical to the round key) | gift_bag0_noflag_12.txt:1-%d |' % len(c))

# ---------------------------------------------------------------- (r4d), (r5)
def rd(name):
    return open(os.path.join(RM, name), encoding='utf-8').read().split('\n')


nr = rd('reload_nopick_noreload_A.txt')
rl = rd('reload_nopick_reload_A.txt')
OUT += ['', '**(r4d)/(r5)** `r2-main/reload_nopick_noreload_A.txt`, `r2-main/reload_nopick_reload_A.txt`', '', '| arc | assertion | cite |', '|---|---|---|']
P1 = 'PHASE 1 (first load, walk-away only): K=245 ; 0x95 run returned 1 t270 (K+25) ; 0x8E t270 (K+25) ; 0x8F/0x8B t295 (K+50) ; 0x5B/0x5E t296 (K+51) ; 0x8D pass t323 (K+78) ; child landed t322 (K+77) at (171.00, 440.00) ; money unchanged (0) ; block program pc at the end 6464 ; hero at the end (88.97, 440.00) PV 10'
check('(r4d)', 'phase 1: K=245, vu t270 (K+25), 0x8F/0x8B t295 (K+50), 0x5B/0x5E t296 (K+51), child landed t322 (K+77) at (171, 440), 0x8D t323 (K+78), money 0, pc 6464, hero (88.97, 440) PV 10', nr[0] == P1)
check('(r4d)', 'phase 2 without reload: K=245, no 0x95 run returned 1, no 0x8E, no 0x8F/0x8B, no 0x5B/0x5E, no 0x8D pass, money 0, pc 6464, no 0x95 executed, Alundra at (82.00, 440.00) PV 10',
      nr[2].startswith('PHASE 2 (second throw, NO reload, from where the hero stands): K=245 ; 0x95 run returned 1 none ; 0x8E none ; 0x8F/0x8B none ; 0x5B/0x5E none ; 0x8D pass none ;') and 'money unchanged (0) ; block program pc at the end 6464 ; hero at the end (82.00, 440.00) PV 10' in nr[2] and nr[3].endswith('0x95 executed in the program on ticks []'))
OUT.append('| (r4d) | phase 1 (the walk-away of (r2a), no gain): K=245, vu t270 (K+25), `0x8F`/`0x8B` t295 (K+50), `0x5B`/`0x5E` t296 (K+51), the child landed t322 (K+77) at (171.00, 440.00), `0x8D` t323 (K+78), money 0, pc 6464, Alundra at (88.97, 440.00) PV 10 | reload_nopick_noreload_A.txt:1 |')
OUT.append('| (r4d) | phase 1: `0x95` executed on ticks [3, 4, 5, ...] | reload_nopick_noreload_A.txt:2 |')
OUT.append('| (r4d) | phase 2, no reload, the reference pad rejoue from where Alundra stands: K=245; `0x95` returned 1 never, `0x8E` never, `0x8F`/`0x8B` never, `0x5B`/`0x5E` never, `0x8D` never; money 0; pc 6464 at the end; Alundra at (82.00, 440.00) | reload_nopick_noreload_A.txt:3 |')
OUT.append('| (r4d) | phase 2: `0x95` executed on ticks [] (never) | reload_nopick_noreload_A.txt:4 |')
check('(r5)', 'phase 1 identical to (r4d) phase 1', rl[0] == nr[0])
P2 = 'PHASE 2 (after the reload, walk-away and return): K=245 ; 0x95 run returned 1 t270 (K+25) ; 0x8E t270 (K+25) ; 0x8F/0x8B t295 (K+50) ; 0x5B/0x5E t296 (K+51) ; 0x8D pass t323 (K+78) ; child landed t322 (K+77) at (171.00, 440.00) ; money 0 -> 5 at t353 (K+108) ; block program pc at the end 6464 ; hero at the end (198.66, 440.00) PV 10'
check('(r5)', 'phase 2 after the reload: K=245, vu t270 (K+25), 0x8E t270, 0x8F/0x8B t295 (K+50), 0x5B/0x5E t296 (K+51), 0x8D t323 (K+78), child landed t322 (K+77) at (171, 440), money 0 -> 5 at t353 (K+108), pc 6464, hero at the end (198.66, 440.00) PV 10', rl[3] == P2)
check('(r5)', 'the reload line and the executed-ticks lines', rl[2].startswith('reload: block respawned in slot 1 (record 104, program index byte -53, pc cell 0x0)') and rl[1].endswith("on ticks [3, 4, 5, '...']") and rl[4].endswith("on ticks [3, 4, 5, '...']"))
OUT.append('| (r5) | phase 1 = the phase 1 of (r4d) | reload_nopick_reload_A.txt:1 |')
OUT.append('| (r5) | the reload: the block respawned in slot 1 (record 104, program index byte -53, pc cell 0), the map events re-initialised | reload_nopick_reload_A.txt:3 |')
OUT.append('| (r5) | phase 2 after the reload, the pad of (r3b), ticks relative to the reload: K=245, vu t270 (K+25), `0x8E` t270, `0x8F`/`0x8B` t295 (K+50), `0x5B`/`0x5E` t296 (K+51), the child landed t322 (K+77) at (171.00, 440.00), `0x8D` t323 (K+78), money 0 -> 5 at t353 (K+108) (the LAST assertion), pc 6464, Alundra at (198.66, 440.00) PV 10 | reload_nopick_reload_A.txt:4 |')
OUT.append('| (r5) | phase 2: `0x95` executed on ticks [3, 4, 5, ...] | reload_nopick_reload_A.txt:5 |')
OUT.append('| (r5) | phase 2, the pad of the return follows K in its key: Alundra leaves (88.97, 440.00) at K+80 (tick 325, see `cmp_phase2.md`); the 395 rows of `m10-reload/reload_nopick_reload_phase2.tsv` equal those of `t0/replay/keys/reload_nopick_reload_phase2.tsv` on the axis of K, 0 differing rows but the bomb status at its birth (tick 4: 2, not 1) (`cmp_phase2.md`); they NO LONGER equal `dep_wb_east_156.tsv` (the return of (r3b) is at the absolute tick 326, K+81, that of (r5) at K+80) | reload_nopick_reload_phase2.tsv:3-397 |')

# ---------------------------------------------------------------- (r4a) the sword
arc = '(r4a)'
sfn = 'sword_north_252_480.txt'
sw = open(os.path.join(KA, sfn), encoding='utf-8').read().split('\n')
OUT += ['', '**%s** key `%s`' % (arc, sfn), '', '| arc | assertion | cite |', '|---|---|---|']
check(arc, 'line 1: the rectangle (216, 416, 0), 72 x 48 x 72 px; Alundra (252, 480) facing up, Square at tick 4', sw[0] == 'rectangle: origin (216, 416, 0) size 72 x 48 x 72 px ; hero (252, 480) facing up ; Square at tick 4')
check(arc, 'line 2: the nibble byte of the type index 3 is 4', sw[1] == 'nibble byte of the type index 3 at 80098fa7 = 4')
OUT.append('| (r4a) | the rectangle (216, 416, 0), 72 x 48 x 72 px; Alundra (252, 480) facing up, Square at the tick 4 (no press, no Circle) | %s:1 |' % sfn)
OUT.append('| (r4a) | the nibble byte of the bomb (type index 3) is 4 (a literal of the test, not read from the table of the DLL) | %s:2 |' % sfn)
rx = (216, 72 - 1)
ry = (416, 48 - 1)
rz = (0, 72 - 1)


def axis(bp, bs, op, os_):
    d = bp - op
    return d < os_ + 1 if d >= 0 else -d < bs + 1


for t in range(1, 4):
    check(arc, 'tick %d: no frame box' % t, 'box_on no' in sw[t + 1] and 'attr 0' in sw[t + 1])
PAT = r't%02d hero anim (\d+)\s+box_on yes attack_ptr \S+ attr (\d+) stored box x ([\d.]+) y ([\d.]+) z ([\d.]+)\s+\+w ([\d.]+) \+d ([\d.]+) \+h ([\d.]+) \| program Result (\d+) \| real 0x95 as is: (\d+)'
for t in range(4, 25):
    ln = sw[t + 1]
    m = re.search(PAT % t, ln)
    ok = bool(m)
    if ok:
        x, y, z, w, d_, h = (float(m.group(i)) for i in range(3, 9))
        ok = (m.group(2) == '129' and (int(m.group(2)) & 0xF) == 1 and m.group(9) == '0' and m.group(10) == '0'
              and axis(x, w, rx[0], rx[1]) and axis(y, d_, ry[0], ry[1]) and axis(z + 1.0 / 65536, h, rz[0], rz[1]))
    check(arc, 'tick %d: the frame box is on, attribute 129 (quartet 1, not 4), the stored box overlaps the rectangle, the program Result 0 and the real 0x95 0' % t, ok)
OUT.append('| (r4a) | ticks 1 to 3: no frame box (`box_on no`, attribute 0) | %s:3-5 |' % sfn)
OUT.append('| (r4a) | ticks 4 to 24 (21 ticks): `box_on yes`, attribute 129 (quartet 1), the stored box (x, y, z, +w, +d, +h) as written on each line - it overlaps the rectangle on all 21 (the overlap function of the DLL, `HitPass.AxisOverlaps`, computed here on each line, 21 of 21) -, program Result 0 and `real 0x95 as is: 0` | %s:6-26 |' % sfn)
check(arc, 'line 27: first tick with the frame box on: 4; line 28: 21 ticks with a box, results [0], counterfactual [1], program Result [0]; line 29: the program at pc 6413 and the block z 64.00',
      sw[26] == 'first tick with the frame box on: 4' and sw[27] == 'ticks with a box: 21 ; as-is results [0] ; counterfactual results [1] ; program Result [0]' and sw[28].startswith('rock program pc offset at the end: 6413 (6413 = running the 0x95 loop) ; block z 64.00'))
OUT.append("| (r4a) | first tick with the frame box on: 4; 21 ticks with a box; the real results [0] and with the nibble poked to the sword's [1] (the counterfactual of M2); program Result [0]; the program at pc 6413 and the block z 64.00 at the end | %s:27-29 |" % sfn)

sys.stdout.reconfigure(encoding='utf-8')
print('\n'.join(OUT))
print()
print('MISMATCHES AND FAILED CHECKS: %d' % len(BAD))
for b_ in BAD:
    print('  ', b_)
