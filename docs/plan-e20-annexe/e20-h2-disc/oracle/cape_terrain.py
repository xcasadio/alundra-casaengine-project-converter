"""cape_terrain.py - the terrain rule of the cape in the hero's wall test 0x80037488 (selected for the hero at 0x80037764, [0x80127164] == 0x20 read at 0x80037500),
replayed with the REAL tick passes on small synthetic fields.  The hero enters the cape by the real Circle press (as in cape_oracle.py), then walks east.

Fields (cell = 24 x 16 px, the hero starts at (100, 100) px = column 4, row 6; height byte hb in units of 16 px):
  F1  sand patch (gp 6, wk 0x18, hb 0) = columns 2..9, rows 3..10; everything else gp 0, wk 0, hb 0 (same height, not sand)
  F2  all sand (gp 6, wk 0x18); columns 0..6 at hb 1, columns 7.. at hb 0 (a step DOWN of 16 px to the east, sand on both sides)
  F3  all sand; columns 0..6 at hb 0, columns 7.. at hb 1 (a step UP of 16 px to the east)
  F4  all sand; the east part (columns 7..) at hb 0 is a plain (gp 0) ground: the same as F1 but with the patch reaching the border of the field east
Control runs use the same field with the hero walking in the plain state (the cape is not equipped, hero walks east with RIGHT from tick 1).
Nothing here knows an expected value: it prints what the machine does.
usage: python -I runw.py cape_terrain.py [outdir]
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import cape_oracle as C
import world as W
from machine import Machine, M32

SAND = (0x18, 6)   # (walkability, ground property)
PLAIN = (0, 0)


def f1(col, row):
    inside = 2 <= col <= 9 and 3 <= row <= 10
    wk, gp = SAND if inside else PLAIN
    return (0, 0, wk, gp)


def f2(col, row):
    return (1 if col <= 6 else 0, 0, SAND[0], SAND[1])


def f3(col, row):
    return (0 if col <= 6 else 1, 0, SAND[0], SAND[1])


def f4(col, row):
    wk, gp = SAND if col <= 6 else PLAIN
    return (0, 0, wk, gp)


def build(cells, cape=True, start=(100, 100)):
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


def run(label, cells, cape, n=260, hold_move=C.RIGHT):
    m = build(cells, cape)
    state = dict(phase='enter' if cape else 'go')

    def pol(t, prev):
        a = prev['anim_target']
        if state['phase'] == 'enter':
            state['phase'] = 'wait'
            return C.CIRCLE
        if state['phase'] == 'wait':
            if a == 0x22:
                state['phase'] = 'go'
                return hold_move
            return 0
        return hold_move
    rows, sounds = C.run(m, pol, n, label)
    xs = [r['posx'] for r in rows]
    segs = C.segments(rows)
    stop = None
    # first tick from which posx never changes again
    last = xs[-1]
    for i in range(len(xs) - 1, -1, -1):
        if xs[i] != last:
            stop = rows[i + 1]['tick']
            break
    r = rows[-1]
    print("%-58s cape=%-5s x0=%.2f x_end=%.2f px  stops_at_tick=%s  z_end=%d ground=%d slope=%d anim_runs=%s item_end=%#x" % (
        label, cape, xs[0] / 65536.0, last / 65536.0, stop, r['posz'], r['ground'], r['slope'],
        ['%#x:%d-%d' % (s[2] & M32, s[0], s[1]) for s in segs][:8], r['item'] & M32))
    return rows


def main(outdir):
    os.makedirs(outdir, exist_ok=True)
    for name, cells in (('F1 sand patch in plain ground (same height)', f1), ('F2 sand, step DOWN 16 px to the east', f2), ('F3 sand, step UP 16 px to the east', f3), ('F4 sand to column 6 then plain', f4)):
        for cape in (True, False):
            rows = run(name, cells, cape)
            C.write(outdir, 'T_' + name.split()[0] + ('_cape' if cape else '_nocape'), rows, {})


if __name__ == '__main__':
    main(sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, 'out_cape'))
