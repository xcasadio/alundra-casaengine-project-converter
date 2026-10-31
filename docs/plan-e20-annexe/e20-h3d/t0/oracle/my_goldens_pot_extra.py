"""my_goldens_pot_extra.py - E20.h3d T0 (b): the THREE new vectors of the plan (revision 1) that goldens_pot.json does not hold, drawn from the real code of the binary
with the same machinery as my_goldens_pot.py (Rig, the instrumented reads/writes), in the same format; the worlds are fixed by hand, not drawn at random:
  v1  C74, animation 1, +0x1C = 4 (`& 3` is nul, `& 7` is not), the effect obtained         -> kills the mutant `& 3` to `& 7`
  v2  C74, animation 2, H+0x12C == the pot (the sinking: -0x8000 and the animation 3)       -> kills `-0x8000` to `-0x10000`
  v3a C74, animation 4, the hero gone (H+0x12C != the pot), H.ForceZ == 0                   -> the return to 2, no great jump (kills `> 0` to `>= 0`)
  v3b C74, animation 4, the hero gone, H.ForceZ < 0                                         -> the return to 2 (kills `> 0` to `!= 0`)
usage: python -I L.py critic_run my_goldens_pot_extra.py   -> ../out/goldens_pot_extra.json (next to the launcher's folder)
"""
import json, os, sys
import machine
from machine import M32, s32
from my_rig import Rig, ent, H, RNG, EFFSLOT, diffs

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'out', 'goldens_pot_extra.json')
C74 = (0x8007BB9C, 0x8007BD8C)


def common(rig, E, anim, plus1c, rest, z, sup, hforce):
    m = rig.m
    m.poke(E + 0x88, anim)
    m.poke(E + 0x1C, plus1c)
    m.poke(E + 0x274, rest)
    m.poke(E + 0x11C, z)
    m.poke(E + 0x114, 0x00A80000)
    m.poke(E + 0x118, 0x00F80000)
    m.poke(E + 0xB8, 0x1234)
    m.poke(H + 0x12C, sup)
    m.poke(H + 0xB8, hforce)
    m.poke(RNG, 0x12345678)
    rig.eff_ret = EFFSLOT
    m.zero(EFFSLOT, 0x300)


WORLDS = [
    ('v1_anim1_plus1c_4', lambda rig, E: common(rig, E, 1, 4, 0x100000, 0x100000, 0, 0)),
    ('v2_anim2_support_is_the_pot', lambda rig, E: common(rig, E, 2, 0, 0x100000, 0x0D0000, E, 0)),
    ('v3a_anim4_hero_gone_forcez_0', lambda rig, E: common(rig, E, 4, 0, 0x100000, 0x040000, 0, 0)),
    ('v3b_anim4_hero_gone_forcez_negative', lambda rig, E: common(rig, E, 4, 0, 0x100000, 0x040000, 0, 0xFFFF0000)),
]


def run():
    rig = Rig(); rig.freeze(); m = rig.m
    reads = set()
    orig = machine.Machine.rw, machine.Machine.rh, machine.Machine.rb
    rec = {'on': False}

    def mk(f):
        def g(self, a):
            if rec['on']:
                aa = a & M32
                if aa != self.pc and aa != self.pc + 4:
                    reads.add(aa & ~3)
            return f(self, a)
        return g
    machine.Machine.rw, machine.Machine.rh, machine.Machine.rb = mk(orig[0]), mk(orig[1]), mk(orig[2])
    out = []
    try:
        for label, build in WORLDS:
            rig.reset(); rig.J = []
            E = ent(7)
            build(rig, E)
            before = bytes(m.ram); reads.clear(); rig.J = []
            rec['on'] = True
            m.call(C74[0], E)
            rec['on'] = False
            after = bytes(m.ram)
            rd = {a: int.from_bytes(before[a & 0x1FFFFFFF:(a & 0x1FFFFFFF) + 4], 'little') for a in sorted(reads) if (a & 0x1FFFFFFF) < 0x1FE000}
            dw = diffs(before, after)
            words = sorted({a & ~3 for a in dw})
            wr = {a: int.from_bytes(after[a & 0x1FFFFFFF:(a & 0x1FFFFFFF) + 4], 'little') for a in words}
            out.append(dict(label=label, fn='C74', addr='%08X' % C74[0], self='%08X' % E,
                            reads={'%08X' % a: v for a, v in rd.items()}, writes={'%08X' % a: v for a, v in wr.items()},
                            ret=None,
                            journal=[[j[0]] + list(j[1:]) if not isinstance(j[1], tuple) else [j[0]] + list(j[1]) for j in rig.J],
                            spawn_ret='00000000', eff_ret='%08X' % rig.eff_ret))
            print(label, 'self %08X' % E, 'writes', {'%08X' % a: '%08X' % v for a, v in wr.items()}, 'journal', rig.J)
    finally:
        machine.Machine.rw, machine.Machine.rh, machine.Machine.rb = orig
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    json.dump(dict(note=__doc__.split('\n')[0], vectors=out), open(OUT, 'w'), separators=(',', ':'))
    print('vectors', len(out), '->', os.path.abspath(OUT))


if __name__ == '__main__':
    run()
