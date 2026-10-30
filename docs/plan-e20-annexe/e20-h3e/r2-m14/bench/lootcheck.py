"""lootcheck.py - arc (2): WHERE the Beannoid's dropped content is decided, measured on the oracle.
(1) creation: for many generator words S set just before the creation of the Beannoid (page 79, real SpawnWarpEntity), the oracle's +0x3C (the rolled item) and the number of draws are compared with lootmodel.roll (read from the binary's table).
(2) death: for chosen words S, the full death of a Beannoid (r2_bean.run, bomb on it, hero north) and the object born at the status 4: its sprite type must be item + 0x1E, at the Beannoid's position at the status 4, the sound 84 present iff an object is born.
(3) independence: the generator set to another word at K+30 (after the creation, before the death) does not change the drop; the generator word before and after the death tick (no draw by the death itself).
usage: python -B lootcheck.py [create | death | indep]"""
import sys
import random
import r2lib as L
from r2lib import *
import lootmodel as LM
import r2_bean as B

mode = sys.argv[1] if len(sys.argv) > 1 else 'create'
HERO = H0
BEAN = (540, 552)

if mode == 'create':
    m, cells = make_world(14, (540, 472), 'down')
    Z.install_map_record(m)
    snap = (bytes(m.ram), bytes(m.init))
    rnd = random.Random(2026)
    words = [0x12345678, 0x12345679, 0xDEADBEEF, 0x0BADF00D, 0x27182818] + [rnd.getrandbits(32) for _ in range(120)]
    # one word per level-1 index (the top nibble of the first step) to cover every branch
    seen = {}
    for w in words:
        s1 = LM.step(w) >> 28
        seen.setdefault(s1, w)
    ok = bad = 0
    for w in words:
        m.ram[:] = snap[0]
        m.init[:] = snap[1]
        m.journal.clear()
        m.hi = m.lo = 0
        m.poke(RNG, w)
        t = spawn_page(m, 1, Z.IDX, BEAN[0], BEAN[1], 48)
        after = m.peek(RNG)
        item = m.peeks(t + 0x3C)
        nd = draws(w, after)
        mi, ms, mn = LM.roll(0xFC, w)
        good = (item == mi and nd == mn and after == ms)
        ok += good
        bad += (not good)
        print('word %08X -> oracle: item %#04x, %d draws, word after %08X | model: item %#04x, %d draws, word after %08X | %s' % (w, item, nd, after, mi, mn, ms, 'EQUAL' if good else 'DIFFERENT'))
    print('RESULT creation roll: %d equal, %d different, level-1 indices covered: %s' % (ok, bad, sorted(seen)))

elif mode == 'death':
    # pick, with the model, one word per outcome: item 0, 0x45, 0x46, 0x47, 0x54, 0x55
    rnd = random.Random(7)
    want = {0x00: None, 0x45: None, 0x46: None, 0x47: None, 0x54: None, 0x55: None}
    while any(v is None for v in want.values()):
        w = rnd.getrandbits(32)
        it, _, _ = LM.roll(0xFC, w)
        if it in want and want[it] is None:
            want[it] = w
    for it, w in sorted(want.items()):
        lines = []
        ev = B.run((540, 472), BEAN, BEAN, quiet=True, out=lines.append, seed_before_bean=w)
        B.summarize(ev, out=lines.append)
        o = ev['newobj']
        print('word %08X (model: item %#04x): creation content +0x3C = %d draws %d ; objects born %s ; sound 84 at %s ; hero hp %d' % (
            w, it, ev['content'], ev['draws_at_creation'], [(x[1], x[3], x[6], x[7], x[8]) for x in o], [('K%+d' % r) for k, r in ev['snd'].get(84, [])], ev['hero_hp_end']))
        print('   expected sprite type %s ; Beannoid position at the status 4 = recoil end %s' % ((it + 0x1E) if it else 'none (no object, no sound 84)', ev['bean_pos0']))

elif mode == 'indep':
    w = 0x12345678
    base = None
    for sd in (None, 0x00000000, 0xDEADBEEF, 0x0BADF00D, 0x27182818, 0xFFFFFFFF):
        lines = []
        ev = B.run((540, 472), BEAN, BEAN, quiet=True, out=lines.append, seed_before_bean=w, seed_death=sd)
        print('seed set at K+30: %s -> objects %s ; sound 84 %s' % ('none' if sd is None else '%08X' % sd, [(x[1], x[3], x[6], x[7], x[8]) for x in ev['newobj']], [('K%+d' % r) for k, r in ev['snd'].get(84, [])]))
