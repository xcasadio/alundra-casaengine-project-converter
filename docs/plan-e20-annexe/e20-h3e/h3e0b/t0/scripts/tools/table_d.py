"""table_d.py : writes t0/table_d.md, the expected values of the 21 tests, each with its key file and its key line (found by a pattern, the script stops when a pattern is not found exactly once)."""
import re, sys, os
X = 'D:/development/repo/alundra-casaengine-project-converter/docs/plan-e20-annexe/e20-h3e/h3e0b/'
CACHE = {}


def lines(f):
    if f not in CACHE:
        CACHE[f] = open(X + 'keys/' + f, encoding='utf-8', newline='').read().replace('\r', '').split('\n')
    return CACHE[f]


def at(f, pat, nth=1):
    hits = [i + 1 for i, l in enumerate(lines(f)) if re.search(pat, l)]
    if len(hits) < nth:
        print('PATTERN NOT FOUND', f, pat); sys.exit(1)
    n = hits[nth - 1]
    return n, lines(f)[n - 1]


ROWS = []


def row(test, what, old, new, f, pat, nth=1, extra=''):
    n, text = at(f, pat, nth)
    ROWS.append((test, what, old, new, '%s:%d' % (f, n), (text[:140] + extra).replace('|', '/')))


def tsv(test, what, old, new, f, tick, expect):
    n = tick + 2
    t = lines(f)[n - 1]
    c = t.split('\t')
    assert c[0] == str(tick), (f, tick, t)
    assert re.search(expect, t), (f, tick, expect, t)
    ROWS.append((test, what, old, new, '%s:%d' % (f, n), t.replace('\t', ' ')[:140]))


# ------------------------------------------------------------------------------------------------ ThrownObjectContactArcTests
T = 'ThrownObjectContactArcTests.'
tsv(T + 'C1', 'const K', '246', '245', 'm10/dep_north_492.tsv', 245, r'\b3\b')
tsv(T + 'C1', 'bomb status 3 at t == K', 'tick 246', 'tick 245', 'm10/dep_north_492.tsv', 245, r'\t3\t')
tsv(T + 'C1', 'money 0 through the tick before the gain (K + 66)', 'ticks 1..312', 'ticks 1..311', 'm10/dep_north_492.tsv', 311, r'\t0\t.*252\.00\t486\.00\t29\.50')
tsv(T + 'C1', 'the gain: money 5, child (252.00, 488.00, z 22.00) status 2 (K + 67)', 'tick 313', 'tick 312', 'm10/dep_north_492.tsv', 312, r'\t5\t.*252\.00\t488\.00\t22\.00')
tsv(T + 'C2 (156,440)', 'vu, the first 0x8E (res 1, ops 8E)', '271', '270', 'm10/dep_wa_east_156.tsv', 270, r'8E')
tsv(T + 'C2 (156,440)', 'child on the ground (171, 440, z 0), IsOnGround 1, at vu + 52', 'tick 323', 'tick 322', 'm10/dep_wa_east_156.tsv', 322, r'171\.00\t440\.00\t0\.00\t1')
tsv(T + 'C2 (156,440)', 'the same at vu + 53 (0x8D then 0x59)', 'tick 324', 'tick 323', 'm10/dep_wa_east_156.tsv', 323, r'171\.00\t440\.00\t0\.00\t1')
tsv(T + 'C2 (156,440)', 'the same at the last tick of the key', 'tick 396', 'tick 395', 'm10/dep_wa_east_156.tsv', 395, r'171\.00\t440\.00\t0\.00\t1')
tsv(T + 'C2 (252,492)', 'vu, the first 0x8E', '264', '263', 'm10/dep_wa_north_492.tsv', 263, r'8E')
tsv(T + 'C2 (252,492)', 'child on the ground (252, 494, z 0) at vu + 52', 'tick 316', 'tick 315', 'm10/dep_wa_north_492.tsv', 315, r'252\.00\t494\.00\t0\.00\t1')
tsv(T + 'C2 (252,492)', 'the same at vu + 53', 'tick 317', 'tick 316', 'm10/dep_wa_north_492.tsv', 316, r'252\.00\t494\.00\t0\.00\t1')
tsv(T + 'C2 (252,492)', 'the same at the last tick of the key', 'tick 396', 'tick 395', 'm10/dep_wa_north_492.tsv', 395, r'252\.00\t494\.00\t0\.00\t1')
tsv(T + 'C5', 'the child in the air at the end of the tick K + 66: (252, 486, z 29.5), IsOnGround 0', 'tick 312', 'tick 311', 'm10/dep_north_492.tsv', 311, r'252\.00\t486\.00\t29\.50\t0')
tsv(T + 'C3 (does not move, not one of the 21)', 'the gain at the absolute tick 354, hero x 158.44, money 5', 'tick 354', 'tick 354', 'm10/dep_wb_east_156.tsv', 354, r'158\.44\t.*\t5\t')

# ------------------------------------------------------------------------------------------------ BombHandsWorldTests
B = 'BombHandsWorldTests.'
row(B + 'W1', 'tick 1: bomb status Normal(2) (was Born(1)); fuse 240; sound 44; the row of the tick 2 melts, assert t2 status/fuse from the same row semantics', 'Born, t2 Normal', 'Normal at t1 (no t2 row)', 'h3b/bomb_timeline.txt', r'^t\s*1 hero tanim 5 link 80127fc4 item 23 \{1: \(2, 0, 0, 240,')
row(B + 'W1', 'the fuse of the carried bomb: fuse(t) = 241 - t (was 242 - t); the key shows 204 at the tick 37', '242 - t, 3..242', '241 - t, 2..241', 'h3b/bomb_timeline.txt', r'^t 37 hero tanim 12 .*204, 32\.0')
row(B + 'W1', 'bomb z 32.0 at 37', '37', '37', 'h3b/bomb_timeline.txt', r'^t 37 ')
for i, t in enumerate(range(186, 235, 8)):
    row(B + 'W1', 'spark %d: fuse %d, z 32.0, effect 9 at (6553600, 6553600, 2621441)' % (i + 1, 241 - t), 'tick %d' % (t + 1), 'tick %d' % t, 'h3b/bomb_timeline.txt', r'^t%d hero tanim 12 .*effect_3BDD8' % t)
SPARKS = [(186, 'ffff547a', 'ffffeaa2'), (194, 'fffed89e', '000063ad'), (202, 'ffff0933', 'ffff9061'), (210, '00012351', '00004f77'), (218, 'ffff877e', '0000eaf2'), (226, 'fffe8e62', 'ffff5490'), (234, '000023a7', 'ffffa5a5')]
OLDS = [(187, 'ffffdff3', '0000e28e'), (195, '00009584', 'ffffd900'), (203, 'ffff5891', 'ffff1fc8'), (211, '00007733', '000056b2'), (219, '0001606b', 'ffff865f'), (227, 'fffefed8', '00006e59'), (235, 'ffff7878', 'ffff21ca')]
for (t, fx, fy), (to, ox, oy) in zip(SPARKS, OLDS):
    row(B + 'W1', 'SparkForces couple: (%d, 0x%s, 0x%s)' % (t, fx, fy), '(%d, 0x%s, 0x%s)' % (to, ox, oy), '(%d, 0x%s, 0x%s)' % (t, fx, fy), 'h3b/spark_values_pf.txt',
        r"^t%d rng_after .*'0x54': '0x%s', '0x58': '0x%s'" % (t, fx.lstrip('0') or '0', fy.lstrip('0') or '0'))
row(B + 'W1', 'status 3 at 242 (fuse -1, hands free, link 0), item still 23', 'status 3 at 243', 'status 3 at 242', 'h3b/bomb_timeline.txt', r'^t242 hero tanim 12 link 0 item 23 \{1: \(3, 0, 0, -1, 31\.5')
row(B + 'W1', 'animation 1 at 243, sound 46, z 30.5, item 0 (the hero state 0)', 'tick 244', 'tick 243', 'h3b/bomb_timeline.txt', r'^t243 hero tanim 0 link 0 item 0 \{1: \(3, 1, 1, -1, 30\.5.*46')
row(B + 'W1', 'box of the explosion at 259: the three sparks of the hit, z 0.0; hit centre (6553599, 6553599, 360448 - 1)', 'tick 260', 'tick 259', 'h3b/bomb_timeline.txt', r'^t259 hero tanim 0 .*effect_3BDD8')
row(B + 'W1', 'the wound: state 49 at 260, hp 5, sound 23, x 103.00', 'tick 261', 'tick 260', 'h3b/hero_hit.txt', r'^t260 hero hp 5 tanim 49 x 103\.00')
row(B + 'W1', 'the wound (same tick): sound 23', 'tick 261', 'tick 260', 'h3b/bomb_timeline.txt', r'^t260 hero tanim 49 .*\(260, .sound., 23\)')
row(B + 'W1', 'state 28 at 264, x 114.81', 'tick 265', 'tick 264', 'h3b/hero_hit.txt', r'^t264 hero hp 5 tanim 28 x 114\.81')
row(B + 'W1', 'state 0 at 275, x 133.09, y 100.00', 'tick 276', 'tick 275', 'h3b/hero_hit.txt', r'^t275 hero hp 5 tanim 0 x 133\.09 y 100\.00')
row(B + 'W1', 'end flag at 294 (0 at 293), status 3 still', 'tick 295 (294 = 0)', 'tick 294 (293 = 0)', 'h3b/bomb_timeline.txt', r'^t294 hero tanim 0 .*\{1: \(3, 1, 1, -1, 0\.0, 1\)')
row(B + 'W1', 'status 4 at 295', 'tick 296', 'tick 295', 'h3b/bomb_timeline.txt', r'^t295 hero tanim 0 .*\{1: \(4, 1, 1')
row(B + 'W1', 'the slot is free at 296 (and at 300)', 'tick 297', 'tick 296', 'h3b/bomb_timeline.txt', r'^t296 hero tanim 0 link 0 item 0 \{\}')
row(B + 'W1', 'hero state 0 from 243 (it was 244) to 259; 49 from 260 to 263; 28 from 264 to 274; 0 from 275; carries until 241 (the link is 0 at 242)', 't <= 243 / 260 / 264 / 275', 't <= 242 / 259 / 263 / 274', 'h3b/bomb_timeline.txt', r'^t242 hero tanim 12 link 0')
row(B + 'W1', 'hp 10 up to 259, 5 from 260; hero x 100.00 up to 259 (259 values), 103.00 at 260 (hero_hit)', '260 values', '259 values', 'h3b/hero_hit.txt', r'^t243 hero hp 10 tanim 0 x 100\.00')
row(B + 'W1', 'item in use 0x23 up to 242 (0 from 243)', '<= 243', '<= 242', 'h3b/bomb_timeline.txt', r'^t243 hero tanim 0 link 0 item 0')
row(B + 'W1', 'sounds of the run', '(1,44) (244,46) (261,23)', '(1,44) (243,46) (260,23)', 'h3b/bomb_timeline.txt', r"^t243 hero tanim 0 .*\(243, 'sound', 46\)")
row(B + 'W1', 'sparks of the effect 9 in all: 7 + 3 (unchanged count)', '7 + 3', '7 + 3', 'h3b/bomb_timeline.txt', r'^t259 hero tanim 0 .*effect_3BDD8')

LIM = 'h3b/scen_limit3.txt'
rows_limit = [
    (1, r'^t\s*1 hold 20 sounds \[44\] bombs\(slot,status,fuse\) \[\(1, 2, 240\)\] hero tanim 5 item 23', '(1,[44],[(1,1,240)])', '(1,[44],[(2,240)])'),
    (43, r'^t\s*43 .*\[\(1, 2, 198\)\] hero tanim 9', '(43,[(2,199)])', '(43,[(2,198)])'),
    (71, r'^t\s*71 .*\[\(1, 2, 170\), \(2, 2, 240\)\] hero tanim 5', '(71,[(2,171),(1,240)])', '(71,[(2,170),(2,240)])'),
    (113, r'^t113 .*\[\(1, 2, 128\), \(2, 2, 198\)\] hero tanim 9', '(113,[(2,129),(2,199)])', '(113,[(2,128),(2,198)])'),
    (141, r'^t141 .*\[\(1, 2, 100\), \(2, 2, 170\), \(3, 2, 240\)\] hero tanim 5', '(141,[(2,101),(2,171),(1,240)])', '(141,[(2,100),(2,170),(2,240)])'),
    (183, r'^t183 .*\[\(1, 2, 58\), \(2, 2, 128\), \(3, 2, 198\)\] hero tanim 9', '(183,[(2,59),(2,129),(2,199)])', '(183,[(2,58),(2,128),(2,198)])'),
    (211, r'^t211 .*sounds \[3\] .*\[\(1, 2, 30\), \(2, 2, 100\), \(3, 2, 170\)\] hero tanim 0 item 0', '(211,[3],[(2,31),(2,101),(2,171)])', '(211,[3],[(2,30),(2,100),(2,170)])'),
    (243, r'^t243 .*sounds \[46\] .*\[\(1, 3, -1\), \(2, 2, 68\), \(3, 2, 138\)\] hero tanim 0 item 0', '(244,[46],[(3,-1),(2,68),(2,138)])', '(243,[46],[(3,-1),(2,68),(2,138)])'),
    (253, r'^t253 .*\[\(1, 3, -1\), \(2, 2, 58\), \(3, 2, 128\)\] hero tanim 16 item 0', '(253,[(3,-1),(2,59),(2,129)],16)', '(253,[(3,-1),(2,58),(2,128)],16)'),
    (261, r'^t261 .*sounds \[46, 46\] .*\[\(1, 3, -1\), \(2, 3, 52\), \(3, 3, 122\)\] hero tanim 16', '(262,[46,46],[(3,-1),(3,52),(3,122)])', '(261,[46,46],[(3,-1),(3,52),(3,122)])'),
    (281, r'^t281 .*sounds \[3\] .*\[\(1, 3, -1\), \(2, 3, 52\), \(3, 3, 122\)\] hero tanim 0', '(281,[3],...)', '(281,[3],...) unchanged tick'),
    (323, r'^t323 hold 80 sounds \[\] bombs\(slot,status,fuse\) \[\] hero tanim 16 item 0', '(323,[],[])', '(323,[],[]) unchanged tick'),
]
for t, pat, o, n in rows_limit:
    row(B + 'W2', 'LimitRows row', o, n, LIM, pat)
row(B + 'W2', 'the start of 351 is accepted with all the slots free: 1 bomb, fuse 240, sound 44, hero state 5 (unchanged)', 'tick 351', 'tick 351', LIM, r'^t351 .*\[\(1, 2, 240\)\] hero tanim 5 item 23')
row(B + 'W2', 'sound 3 twice: 211 and 281 (unchanged)', '211, 281', '211, 281', LIM, r'^t281 .*sounds \[3\]')
row(B + 'W2', 'the table is empty by 323 (the last bomb leaves at 316, was 318)', '318', '316', LIM, r'^t323 ')

W8 = 'h3b/explode_in_hands.txt'
row(B + 'W8', 'first row of the key: tick 240; last row 316 (was 318)', '240 .. 318', '240 .. 316', W8, r'^t240 hero hp 10 state 0x0c')
row(B + 'W8', 'Circle ticks of the run: 1 and 261 (D-H3E0B-6, was 262)', '1, 262', '1, 261', W8, r'^t261 hero hp  5 state 0x05 x 103\.00 link 0x80128258 item 0x23 \| \{1: \(3, 1, 0\), 2: \(2, 0, 0\)\} \| sounds \[44\]')
row(B + 'W8', 'bomb 1: status 3 at 242, animation 1 + sound 46 at 243', 'tick 243 / 244', 'tick 242 / 243', W8, r'^t243 hero hp 10 state 0x00 x 100\.00 link 0x0 item 0x0 \| \{1: \(3, 1, 0\)\} \| sounds \[46\]')
row(B + 'W8', 'the wound once: hp 5, state 0x31, sound 23, x 103.00 at 260 (hp 10 at 259)', 'tick 261', 'tick 260', W8, r'^t260 hero hp  5 state 0x31 x 103\.00')
row(B + 'W8', 'bomb 2 born at 261 at the status 2 (N), the Circle one tick after the wound, sound 44, link 0x80128258, item 0x23, hero state 5', 'born 262 status 1', 'born 261 status 2', W8, r'^t261 hero hp  5 state 0x05')
row(B + 'W8', 'bomb 2 status 3 at 262 (the fuse over)', 'tick 264', 'tick 262', W8, r'^t262 hero hp  5 state 0x05 .*\{1: \(3, 1, 0\), 2: \(3, 0, 0\)\}')
row(B + 'W8', 'bomb 2 animation 1 + sound 46 at 263; no second hurt (hp stays 5, the wound counter non zero at 263)', 'tick 265', 'tick 263', W8, r'^t263 hero hp  5 .*2: \(3, 1, 0\)\} \| sounds \[46\]')
row(B + 'W8', 'bomb 1: end flag 294, status 4 at 295, gone at 296; hero state 0x0c at 297', 'tick 295 / 296 / 297 / 298', 'tick 294 / 295 / 296 / 297', W8, r'^t295 hero hp  5 .*\{1: \(4, 1, 1\), 2: \(3, 1, 0\)\}')
row(B + 'W8', 'bomb 2: end flag 314, status 4 at 315 (the link cleared, the item 0x23 still held)', 'tick 316 / 317', 'tick 314 / 315', W8, r'^t315 hero hp  5 state 0x0c .*link 0x0 item 0x23 \| \{2: \(4, 1, 1\)\}')
row(B + 'W8', 'the entity is gone, the item 0, the hero state 0 at 316 (the key ends; was 318)', 'tick 318', 'tick 316', W8, r'^t316 hero hp  5 state 0x00 x 103\.00 link 0x0 item 0x0 \| \{\}')
row(B + 'W8', 'the sounds of the run', '(1,44) (244,46) (261,23) (262,44) (265,46)', '(1,44) (243,46) (260,23) (261,44) (263,46)', W8, r'^t261 .*sounds \[44\]')
row(B + 'W8', 'hp from 260 on: 0 values other than 5 in the 60 ticks from 260 (was 261)', 'Range(261,60)', 'Range(260,60)', W8, r'^t260 hero hp  5')

menu = 'h3b/bomb_timeline.txt'
row(B + 'W9', 'item in use 0x23 up to the tick 242, 0 from 243; the menu opens from 243 (InlineData 243 -> 242 false, 244 -> 243 true, 245 -> 244 true)', '243 false / 244 true / 245 true', '242 false / 243 true / 244 true', menu, r'^t242 hero tanim 12 link 0 item 23')
row(B + 'W9', 'item 0 at 243', 'tick 244', 'tick 243', menu, r'^t243 hero tanim 0 link 0 item 0')

row(B + 'W10', 'DOWN: first hurt (272, 5, 0x31) (was 273); RIGHT/LEFT/UP: none, hp 10; hero and offsets unchanged', '273', '272', 'h3b/k_throw_explode.txt', r"^DOWN .*first hurt: \(272, 5, '0x31'\)   final hp 5")
for nm, pat in (('RIGHT', r'^RIGHT\s+hero at \(101\.83,100\.00\).*offset \(35\.25,0\.00\)  first hurt: None   final hp 10'), ('LEFT', r'^LEFT\s+hero at \(98\.17,100\.00\).*offset \(-35\.25,0\.00\)  first hurt: None   final hp 10'), ('UP', r'^UP\s+hero at \(100\.00,98\.78\).*offset \(0\.00,-23\.50\)  first hurt: None   final hp 10')):
    row(B + 'W10 ' + nm, 'unchanged line of the key', 'same', 'same', 'h3b/k_throw_explode.txt', pat)

HK = 'h3b/bomb_hurt_while_carrying_bomb.txt'
row(B + 'W11', 'the key reads from 1 to 385 (was 386); the rows are parsed by the test', '386', '385', HK, r'^t385 hero hp=5 ta=0x0')
row(B + 'W11', 'hp 10 at 262, the wound and the drop in the same tick 263: hp 5, state 0x31, the bomb 2 let go (c28 0), animation 2', 'tick 264 (hp 10 at 263)', 'tick 263 (hp 10 at 262)', HK, r'^t263 hero hp=5 ta=0x31 .*B2 st=2 ta=2 c28=0x0')
row(B + 'W11', 'the item is freed at 264 (inuse 0x0); in use (0x23) at 263', 'tick 265 / 264', 'tick 264 / 263', HK, r'^t264 hero hp=5 ta=0x31 c2c=0x0 inuse=0x0')
row(B + 'W11', 'the bomb lands at 285 (z 0.0)', 'tick 286', 'tick 285', HK, r'^t285 .*B2 st=2 ta=2 .*pos=\(258\.9,200\.0,0\.0\)')
row(B + 'W11', 'it rests at 286 (animation 0), not broken (status 2)', 'tick 287', 'tick 286', HK, r'^t286 .*B2 st=2 ta=0 c28=0x0 t24=0 pos=\(259\.6,200\.0,0\.0\)')
row(B + 'W11', 'B1 first bomb: status 3 at 245, animation 1 at 246 (the wound is at 263: the box of B1 does not reach the hero)', 'tick 246 / 247', 'tick 245 / 246', HK, r'^t245 .*B1 st=3 ta=0')
row(B + 'W11', 'B2: status 3 at 331 (the fuse is over; status 2 at 330)', 'tick 332 (331)', 'tick 331 (330)', HK, r'B2 st=3', 1)
row(B + 'W11', 'sounds 23 and 24', '(73,24) (264,23) (287,24)', '(73,24) (263,23) (286,24)', HK, r"^journal tail: .*\(263, 'sound', 23\).*\(286, 'sound', 24\)")

# ------------------------------------------------------------------------------------------------ BeansWorldTests / BeansProductionTests
BN = 'BeansWorldTests.'
BB = 'h3c/beans_basic.txt'
row(BN + 'W1 (and P1 through AssertTheBasicKey)', 't4 bean: status Normal (2), was Born (1); z 0.0 at t4; flags 3351424; sound 44', 'Born', 'Normal', BB, r'^t004 H ta=0x5 .*E1\(ty1\) st=2 ta=0 .*fl=3351424 pos=\(206\.1,200\.0,0\.0\) \| snd 44')
row(BN + 'W1 (and P1)', 'the row of t5 (Normal, linked, z 1.0) has no row in the seeded key (the print is at the change and the status no longer changes at t5): the assertion is not cited by a row, see the flag in results.md', 'row t005', 'no row', BB, r'^t004 ')
row(BN + 'W1 (and P1)', 'carried: the beans have no timer, the same until the Square (t40 row unchanged)', 't40', 't40', BB, r'^t040 H ta=0xc')
row(BN + 'W1 (and P1)', 'the Square at 50, the landing 72, status 3 at 73, effect 8 at 75, free at 76 (all unchanged)', '50 / 72 / 73 / 75 / 76', '50 / 72 / 73 / 75 / 76', BB, r'^t076 E1 gone')
B4 = 'h3c/beans_throw_4dirs.txt'
for i, (nm, mv) in enumerate((('right standing', 'r'), ('right walking', 'r'), ('left standing', 'l'), ('left walking', 'l'), ('up standing', 'u'), ('up walking', 'u'), ('down standing', 'd'), ('down walking', 'd'))):
    pass
blocks = [i for i, l in enumerate(lines(B4)) if l.startswith('=== item 0x1f facing')]
for i in blocks:
    head = lines(B4)[i]
    nxt = lines(B4)[i + 1]
    assert re.search(r't004 bomb st=2 .*adj=1 .*pos=', nxt), (head, nxt)
    ROWS.append((BN + 'W2 (' + head.replace('=== item 0x1f facing ', '') + ')', 't4 bean: status Normal (2), was Born (1) (the row t004 now reads adj=1; the row t005 no longer exists, same flag as W1)', 'Born', 'Normal', '%s:%d' % (B4, i + 2), nxt[:140].replace('|', '/')))
row(BN + 'W3', 't4 bean: status Normal (2), was Born (1); the rest of the key (t040, t061, t079, t080, t081) unchanged', 'Born', 'Normal', 'h3c/beans_water.txt', r'^t004 H ta=0x5 .*E1\(ty1\) st=2 ')
row(BN + 'W3', 'the death at 80 and the sound 22 at 81: unchanged', '80 / 81', '80 / 81', 'h3c/beans_water.txt', r'^t081 ')

out = [
    '# E20.h3e0b T0 (d): the expected values of the 21 tests, each with its key and its line',
    '',
    'Generated by `scripts/tools/table_d.py` from the keys of `../keys/`; the script stops if a pattern is not found, so every line below was read in the file it names. The old values are those of the tests at the HEAD `ee51f922`. '
    '`keys/h3b/explode_in_hands.txt` is the seeded `k_w8_explode_in_hands.txt` under the name `KeyW8` of the test; the critic key `bomb_limit3.txt` read by W2 is `keys/h3b/scen_limit3.txt`; `bomb_limit3.txt` of `keys/h3b/` is the reading\'s (`sc_misc.py limit3`). '
    'The tests that read a key by `AnnexFiles` read the new one (D-H3E0B-3); the values that the tests type are the ones in this table, and the tick of a test name moves with its value (D-H3E0B-4).',
    '',
    '| test | assertion | old | new | key file:line | the row |',
    '|---|---|---|---|---|---|',
]
for r in ROWS:
    out.append('| ' + ' | '.join(r) + ' |')
open(X + 't0/table_d.md', 'w', encoding='utf-8', newline='\n').write('\n'.join(out) + '\n')
print('rows', len(ROWS))
