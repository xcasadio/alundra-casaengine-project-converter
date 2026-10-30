import sys
from m10lib import *
md = MapData(10)
def run(label, indices=(1, 2), page=False, flags=False, mspr=False):
    m, STATS = G.make(0x23, hero_px=(156, 440), cells=md.cells, hero_dir=G.DIRS['right'], indices=indices)
    m.poke(HERO + 0x11C, (md.cells(156 // 24, 440 // 16)[0] << 20) + 1)
    if page: install_map_page(m, md, with_events=False)
    if mspr: install_map_sprites(m, md)
    if flags: init_flags(m, ())
    pad = W.Pad(); hold = G.HOLD['right']; bomb = None; t3 = None; out = None
    for t in range(1, 290):
        h = hold if t <= 3 else 0
        if t == 4: h |= G.CIRCLE
        if t == 50: h |= G.SQUARE
        frame(m, pad, h, t, run_events=False)
        if bomb is None:
            for i in range(1, 12):
                e = W.ent(i)
                if m.peeks(e + 0x68) == 2 and m.peeks(e + 0x10): bomb = e
        if bomb and m.peeks(bomb + 0x10) == 3 and t3 is None: t3 = t
        if t3 and t == t3 + 20:
            out = (m.peek(bomb + 0x1C8), m.peeks(bomb + 0x1D4), [m.peeks(bomb + o) // 65536 for o in (0x1FC, 0x200, 0x204, 0x214, 0x218, 0x21C)])
            break
    print(label, out, 'balance sheet ptr', hex(m.peek(bomb + 0x1C4)), 'sprite rec', hex(m.peek(bomb + 0x64)))
run('A old world (1,2)')
run('B indices', indices=(1, 2, 25, 100, 247))
run('C +page', page=True)
run('D +page +flags', page=True, flags=True)
run('E +page+flags+mspr', page=True, flags=True, mspr=True)
