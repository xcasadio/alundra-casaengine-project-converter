"""cape_t0_extra.py - E20.h2 T0 (c) "plus" keys, replayed on the emulated ALUN_CD.EXE (France) with the copied oracle (cape_oracle.py, cape_terrain.py, world.py).
  X1  the mixed corner: one sand corner against deep water (ground property 8, slope byte 4) at the same level, in two variants
      A = three sand corners and one deep corner (deep cell (col 4, row 6)),  B = one sand corner and three deep corners (sand cell (col 3, row 5) only);
      the hero starts at (100, 100) px whose box corners fall on the cells (3,5) (4,5) (3,6) (4,6); the Circle press then a held direction, with the cape and without.
  X2  the sound 11 of every cycle of the state 0x23: the cape on a wide flat sand field, the hero walks right 300 ticks after the plunge.
  X3  the two stairs of the map 402 = the two sand cells (5,10) and (6,10) (height 3, slope byte 5; the only two non-flat sand cells of the map, the cells
      (5,11) and (6,11) under them are height 2, slope byte 5, walkability 0, not sand, and the hall of the row 12 is sand at height 1): the REAL cells of the map 402
      (Height, Slope, Walkability, GroundProperty of data-extracted/data/map_402.json) as the oracle field; the hero in the room of the rows 8 to 10 (height 3) walks
      down through the stairs, up from the hall, with the cape and without.  X3b (control): the two cells (11,22) and (11,23) (ground property 70, slope byte 4, flat) of the
      corridor of column 11, crossed down and up, and the column 10 beside them.
  X4  the diagonal walk (right and down, right and up) against the east border of the sand patch F1 and of the step down F2 (cape_terrain.py fields), the cape on and off.
  X5  the partial step down F2' (sand everywhere, height 1 for the columns <= 6 or the rows <= 6, height 0 in the south-east block): the cape walks east from (100, 108), the leading corners straddle the rows 6 and 7 (the slide of the hero).
Nothing here knows an expected value: it prints what the machine does.
usage: python -B -I runw.py cape_t0_extra.py [outdir]
"""
import os
import sys
import json

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import cape_oracle as C
import cape_terrain as T
import world as W
from machine import Machine, M32

SAND = (0x18, 6)
DEEP = (0, 8)      # wk, gp ; the slope byte of every flat cell is 4 in the real maps (the earlier synthetic fields F1 to F4 use 0)


def build(cells, cape, start):
    m = Machine()
    W.build_world(m, cells=cells)
    W.init_bss(m)
    W.load_balance(m, 0)
    W.init_stats(m)
    if cape:
        m.call(0x8004E530, 0x20)
        m.call(0x8004E4D8, 0x20)
    W.place_hero(m, start[0], start[1], direction=24)
    W.init_pad2(m)
    m.poke(0x80098708, 0x12345678)
    m.uninit_reads.clear(); m.calls.clear(); m.journal.clear()
    return m


def run(label, cells, cape, start, hold, n=260, outdir=None, tag=None):
    m = build(cells, cape, start)
    state = dict(phase='enter' if cape else 'go')

    def pol(t, prev):
        a = prev['anim_target']
        if state['phase'] == 'enter':
            state['phase'] = 'wait'
            return C.CIRCLE
        if state['phase'] == 'wait':
            if a == 0x22 or prev['item'] != 0x20:
                state['phase'] = 'go'
                return hold
            return 0
        return hold
    rows, sounds = C.run(m, pol, n, label)
    xs = [r['posx'] for r in rows]
    ys = [r['posy'] for r in rows]
    last = (xs[-1], ys[-1])
    stop = None
    for i in range(len(xs) - 1, -1, -1):
        if (xs[i], ys[i]) != last:
            stop = rows[i + 1]['tick']
            break
    r = rows[-1]
    segs = C.segments(rows)
    print("%-62s cape=%-5s start=(%.2f,%.2f) end=(%.2f,%.2f) px stops_at_tick=%s z_end=%d slope_end=%d item_end=%#x anim_runs=%s" % (
        label, cape, xs[0] / 65536.0, ys[0] / 65536.0, last[0] / 65536.0, last[1] / 65536.0, stop, r['posz'], r['slope'], r['item'] & M32,
        ['%#x:%d-%d' % (s[2] & M32, s[0], s[1]) for s in segs][:8]))
    if outdir and tag:
        C.write(outdir, tag, rows, sounds)
    return rows, sounds


def mixed_a(col, row):
    return (0, 4, DEEP[0], DEEP[1]) if (col, row) == (4, 6) else (0, 4, SAND[0], SAND[1])


def mixed_b(col, row):
    return (0, 4, SAND[0], SAND[1]) if (col, row) == (3, 5) else (0, 4, DEEP[0], DEEP[1])


def all_sand(col, row):
    return (0, 4, SAND[0], SAND[1])


def real402():
    P = 'D:/development/repo/alundra-casaengine-project-converter/data-extracted/data/map_402.json'
    d = json.load(open(P, encoding='utf-8'))
    Wd, Hd = d['Map']['Width'], d['Map']['Height']
    t = d['Map']['MapTiles']

    def cells(col, row):
        if col >= Wd or row >= Hd:
            return (0, 0, 0, 0)
        x = t[row * Wd + col]
        return (x['Height'] & 0xFF, x['Slope'] & 0xFF, x['Walkability'] & 0xFF, x['GroundProperty'] & 0xFF)
    return cells


def main(outdir):
    os.makedirs(outdir, exist_ok=True)
    print('== X1 the mixed corner')
    for vname, cells in (('A 3 sand + 1 deep', mixed_a), ('B 1 sand + 3 deep', mixed_b)):
        for dname, hold in (('RIGHT', C.RIGHT), ('LEFT', C.LEFT), ('UP', C.UP), ('DOWN', C.DOWN)):
            for cape in (True, False):
                run('X1 %s hold %s' % (vname, dname), cells, cape, (100, 100), hold, n=200, outdir=outdir,
                    tag='X1_%s_%s_%s' % (vname[0], dname, 'cape' if cape else 'nocape'))
    print('== X1 the start alone (Circle at tick 1, nothing held)')
    for vname, cells in (('A 3 sand + 1 deep', mixed_a), ('B 1 sand + 3 deep', mixed_b)):
        rows, sounds = run('X1 start only %s' % vname, cells, True, (100, 100), 0, n=100, outdir=outdir, tag='X1_%s_start_only' % vname[0])
        print('   sounds', {k: v for k, v in sounds.items()}, 'slope at tick 1', rows[1]['slope'], 'anim at tick 1', hex(rows[1]['anim_target'] & M32))
    print('== X2 the sound 11 of each cycle of 0x23 (300 ticks walking right after the plunge, wide sand field)')
    rows, sounds = run('X2 walk 300 ticks', all_sand, True, (100, 100), C.RIGHT, n=380, outdir=outdir, tag='X2_walk_long')
    s11 = sorted(t for t, v in sounds.items() if 11 in v)
    print('   ticks of the sound 11:', s11)
    print('   differences:', [b - a for a, b in zip(s11, s11[1:])])
    print('   every sound:', {k: v for k, v in sorted(sounds.items())})
    runs23 = [s for s in C.segments(rows) if (s[2] & M32) == 0x23]
    print('   0x23 runs:', runs23)
    print('== X3 the two stairs of the map 402 (real cells)')
    cells = real402()
    for idx, (label, start, hold) in enumerate((('X3 stairs (5-6,10-11): walk DOWN from the room (height 3)', (144, 145), C.DOWN),
                               ('X3 stairs (5-6,10-11): walk UP from the hall (height 1)', (144, 205), C.UP),
                               ('X3 stairs: walk DOWN at the column 6 (box on the column 6 only)', (156, 145), C.DOWN),
                               ('X3b gp70 cells (11,22-23): col 11 walk DOWN', (276, 340), C.DOWN),
                               ('X3b gp70 cells (11,22-23): col 11 walk UP', (276, 420), C.UP),
                               ('X3b control: col 10 walk DOWN (no gp70 cell)', (252, 340), C.DOWN))):
        for cape in (True, False):
            run(label, cells, cape, start, hold, n=300, outdir=outdir, tag='X3_%d_%s' % (idx, 'cape' if cape else 'nocape'))

    print('== X4 the diagonal walk against F1 (sand patch in plain ground) and F2 (step down 16 px to the east)')
    for idx, (label, cells, start, hold) in enumerate((('X4 F1 right+down', T.f1, (100, 100), C.RIGHT | C.DOWN), ('X4 F1 right+up', T.f1, (100, 100), C.RIGHT | C.UP),
                                                       ('X4 F2 right+down', T.f2, (100, 100), C.RIGHT | C.DOWN), ('X4 F2 right+up', T.f2, (100, 100), C.RIGHT | C.UP))):
        for cape in (True, False):
            run(label, cells, cape, start, hold, n=300, outdir=outdir, tag='X4_%d_%s' % (idx, 'cape' if cape else 'nocape'))

    print('== X5 the partial step down F2p (the slide)')

    def f2p(col, row):
        return (1 if (col <= 6 or row <= 6) else 0, 4, SAND[0], SAND[1])
    for cape in (True, False):
        run('X5 F2p walk east from (100,108)', f2p, cape, (100, 108), C.RIGHT, n=300, outdir=outdir, tag='X5_%s' % ('cape' if cape else 'nocape'))


if __name__ == '__main__':
    main(sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, 'out_extra'))
