"""my_goldens_pot.py - h3c/h3d discovery (2026-10-27): SELF-CONTAINED reference vectors for A20 (0x800619DC) and C74 (0x8007BB9C), the native handlers of the magic pot, in the format of the critic's
goldens_critic.json (every data word the real code READS, every word it WRITES, the journal of the stubbed calls).  Own code on the copied oracle (Machine, my_rig).
usage: python -I L.py critic_run my_goldens_pot.py [per_function=25] [seed]   -> ../out/goldens_pot.json (next to the launcher's folder)
"""
import json, os, random, sys
import machine
from machine import M32, s32
from my_rig import Rig, ent, H, RNG, EFFSLOT, diffs

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'out', 'goldens_pot.json')
FUNCS = {'A20': (0x800619DC, 0x800619E8), 'C74': (0x8007BB9C, 0x8007BD8C)}


def world(rig, rnd, name):
    m = rig.m
    E = ent(rnd.randrange(1, 64))
    if name == 'A20':
        m.poke(E + 0x11C, rnd.choice([0, 0x10001, 0xFFFF0001, rnd.getrandbits(32)]))
        m.poke(E + 0x274, rnd.getrandbits(32))
        return E
    anim = rnd.choice([0, 1, 1, 2, 2, 3, 3, 4, 4, 4, 5, 5, 6, M32])
    m.poke(E + 0x88, anim)
    m.poke(E + 0x1C, rnd.choice([0, 1, 2, 3, 4, 5, 8, 12, 65, rnd.getrandbits(32)]))
    rest = rnd.choice([0, 0x10001, 0x100000, rnd.getrandbits(32)])
    m.poke(E + 0x274, rest)
    m.poke(E + 0x11C, rnd.choice([rest, rest - 0x60000, rest - 0xC0001, rest + 0x30000, rnd.getrandbits(32)]) & M32)
    m.poke(E + 0x114, rnd.getrandbits(32)); m.poke(E + 0x118, rnd.getrandbits(32))
    m.poke(E + 0xB8, rnd.getrandbits(32))
    m.poke(H + 0x12C, rnd.choice([0, E, E, ent(rnd.randrange(1, 64))]))
    m.poke(H + 0xB8, rnd.choice([0, 1, M32, 0x50000, 0x90000, rnd.getrandbits(32)]))
    m.poke(RNG, rnd.getrandbits(32))
    rig.eff_ret = rnd.choice([0, EFFSLOT, EFFSLOT])
    m.zero(EFFSLOT, 0x300)
    return E


def run(per, seed):
    rig = Rig(); rig.freeze(); m = rig.m
    rnd = random.Random(seed)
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
        for name, (addr, end) in FUNCS.items():
            for k in range(per):
                rig.reset(); rig.J = []
                E = world(rig, rnd, name)
                before = bytes(m.ram); reads.clear(); rig.J = []
                rec['on'] = True
                ret = m.call(addr, E)
                rec['on'] = False
                after = bytes(m.ram)
                rd = {a: int.from_bytes(before[a & 0x1FFFFFFF:(a & 0x1FFFFFFF) + 4], 'little') for a in sorted(reads) if (a & 0x1FFFFFFF) < 0x1FE000}
                dw = diffs(before, after)
                words = sorted({a & ~3 for a in dw})
                wr = {a: int.from_bytes(after[a & 0x1FFFFFFF:(a & 0x1FFFFFFF) + 4], 'little') for a in words}
                out.append(dict(fn=name, addr='%08X' % addr, self='%08X' % E,
                                reads={'%08X' % a: v for a, v in rd.items()}, writes={'%08X' % a: v for a, v in wr.items()},
                                ret=None,
                                journal=[[j[0]] + list(j[1:]) if not isinstance(j[1], tuple) else [j[0]] + list(j[1]) for j in rig.J],
                                spawn_ret='00000000', eff_ret='%08X' % rig.eff_ret))
    finally:
        machine.Machine.rw, machine.Machine.rh, machine.Machine.rb = orig
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    json.dump(dict(note=__doc__.split('\n')[0], seed=seed, vectors=out), open(OUT, 'w'), separators=(',', ':'))
    print('vectors', len(out), '->', os.path.abspath(OUT))


if __name__ == '__main__':
    run(int(sys.argv[1]) if len(sys.argv) > 1 else 25, int(sys.argv[2]) if len(sys.argv) > 2 else 20261027)
