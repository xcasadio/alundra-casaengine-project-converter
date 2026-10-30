"""dll_largepotion_check.py - h4f2 discovery (read-only): is HeroHeals.LargePotion of the DLL (commit 1d3b049f, read with `git show`, nothing built, nothing run on the C#) the body 0x80033274 ?
It does NOT run the C#.  It (1) extracts from the C# source the numbers the body uses (the two 32-direction tables, the ring count, the animation, the shift, the factors, the Z lifts) and checks them against the executable,
(2) re-writes the C# body as a few lines of Python from what it READ (AddLife is not used by LargePotion: `hero.Hp = hero.HpMax`; `Rings` loops 8 times; `CreateHealRing` creates, then X += BurstTableX[4i] << 11, Y += BurstTableY[4i] << 11,
fly = (8 + 4i) & 31, ForceZ = 0x30000, ForceX/Y = tables[fly] * 448 ; a refused creation skips its own writes), and (3) replays that port on every vector of the full-heal files whose effect mask is a PREFIX of creations
(the only pools a reservoir can produce), comparing the hero's life written, the journal of the creations (id, animation, X, Y, Z) and the final contents of the effect object.
usage: python -B scripts/dll_largepotion_check.py VECDIR [VECDIR2]   (run from the h4f2 folder)"""
import json
import os
import re
import subprocess
import sys

sys.path.insert(0, 'w/tools')
import exelib as E

M = 0xFFFFFFFF
REPO = 'D:/development/repo/alundra-casaengine-project-converter'
COMMIT = '1d3b049f'


def git_show(path):
    return subprocess.run(['git', '-C', REPO, 'show', '%s:%s' % (COMMIT, path)], capture_output=True, text=True, check=True).stdout


native = git_show('Alundra/Rendering/Effects/NativeEffects.cs')
heals = git_show('Alundra/Hero/HeroHeals.cs')


def table(name):
    m = re.search(r'%s =\s*\{(.*?)\};' % name, native, re.S)
    return [int(x) for x in re.findall(r'-?\d+', m.group(1))]


TX, TY = table('BurstTableX'), table('BurstTableY')
exe_tx = [E.s16(0x80023654 + 2 * i) for i in range(32)]
exe_ty = [E.s16(0x80023694 + 2 * i) for i in range(32)]
print('BurstTableX == exe 0x80023654:', TX == exe_tx, '| BurstTableY == exe 0x80023694:', TY == exe_ty)

# the numbers of the C# body, asserted by their source text
assert 'private const int RingCount = 8;' in heals
assert 'private const int RingAnimationOfLife = 0;' in heals
assert re.search(r'public static void LargePotion\(.*?\)\s*\{\s*hero\.Hp = hero\.HpMax;\s*Emit\(world, hero, static \(reservoir, x, y, z\) => Rings\(reservoir, x, y, z, static _ => RingAnimationOfLife\)\);', heals, re.S), 'LargePotion text changed'
assert 'var ring = reservoir.Create(false, LifeVesselEffect, animation, x, y, z + 0x80000);' in native
assert 'ring.X += BurstTableX[4 * index] << 11;' in native and 'ring.Y += BurstTableY[4 * index] << 11;' in native
assert 'var fly = (8 + 4 * index) & 31;' in native and 'ring.ForceZ = 0x30000;' in native
assert 'ring.ForceX = BurstTableX[fly] * 448;' in native and 'ring.ForceY = BurstTableY[fly] * 448;' in native
assert re.search(r'var \(x, y, z\) = \(hero\.PosX, hero\.PosY, unchecked\(hero\.PosZ \+ 1\)\);', heals)
print('the source lines of LargePotion / Rings / CreateHealRing / Emit are the ones this port is written from: asserted')
print('no sound in LargePotion:', 'PlaySfx' not in heals and 'Sfx' not in re.search(r'public static void LargePotion.*?\n    }', heals, re.S).group(0))


def s32(v):
    v &= M
    return v - (1 << 32) if v & 0x80000000 else v


def port_largepotion(hp, hpmax, px, py, pz_dll, created_cap):
    """what the C# does, as data: (new_hp, [(attempt_args, delta or None)]) ; created_cap = how many creations the reservoir grants (a prefix)"""
    z = (pz_dll + 1) & M                       # Emit captures PosZ + 1 (the binary's Z)
    out = []
    for i in range(8):
        args = (0, 14, 0, px, py, (z + 0x80000) & M)       # Create(false, 14, animation 0, x, y, z + 0x80000)
        if i >= created_cap:
            out.append((args, None))
            continue
        fly = (8 + 4 * i) & 31
        out.append((args, dict(dx=(TX[4 * i] << 11), dy=(TY[4 * i] << 11), fz=0x30000, fx=(TX[fly] * 448), fy=(TY[fly] * 448))))
    return hpmax, out


def prefix_cap(mask, attempts=8):
    """the mask is a prefix of creations (k ones then zeros over the 8 attempts of the body) -> k ; else None"""
    bits = [(mask >> i) & 1 for i in range(attempts)]
    k = 0
    while k < attempts and bits[k]:
        k += 1
    if any(bits[k:]):
        return None
    return k


def replay(vecs, label):
    n_prefix = n_ok = n_nonprefix = n_nothero = 0
    bad = []
    for v in vecs:
        if v.get('binary_only') or not v.get('a0_is_hero', True):
            n_nothero += 1
            continue
        mask = v.get('effect_mask', M)
        cap = prefix_cap(mask)
        if cap is None:
            n_nonprefix += 1
            continue
        n_prefix += 1
        mem = {}
        for a, n, val in v['reads']:
            for i in range(n):
                mem[a + i] = (val >> (8 * i)) & 0xFF

        def g(a):
            return sum(mem[a + i] << (8 * i) for i in range(4))
        HERO = 0x80127D30
        hp, hpmax = 0, g(HERO + 0x18)       # the body never reads Hp: only HpMax is in the reads
        px, py, pz_bin = g(HERO + 0x114), g(HERO + 0x118), g(HERO + 0x11C)
        new_hp, attempts = port_largepotion(hp, hpmax, px, py, (pz_bin - 1) & M, cap)
        # the real result
        real = {}
        for a, n, val in v['writes']:
            if 0x801FF000 <= a < 0x801FFF00:
                continue
            for i in range(n):
                real[(a + i) & M] = (val >> (8 * i)) & 0xFF
        exp = {}

        def put(a, val):
            for i in range(4):
                exp[(a + i) & M] = (val >> (8 * i)) & 0xFF
        put(HERO + 0x14, new_hp)
        EFF = 0x801E8000
        created = [d for (_, d) in attempts if d is not None]
        if created:
            put(EFF + 0x3C, (g(EFF + 0x3C) + sum(d['dx'] for d in created)) & M)
            put(EFF + 0x40, (g(EFF + 0x40) + sum(d['dy'] for d in created)) & M)
            last = created[-1]
            put(EFF + 0x5C, last['fz'])
            put(EFF + 0x54, last['fx'] & M)
            put(EFF + 0x58, last['fy'] & M)
        jr = []
        for j in v.get('journal', []):
            if j[1] == 'effect_3BDD8':
                jr.append(tuple(x & M for x in j[2][:6]))
        ja = [tuple(x & M for x in a) for (a, _) in attempts]
        ok = (exp == real) and (jr == ja)
        n_ok += ok
        if not ok and len(bad) < 3:
            bad.append((v.get('id'), mask, cap))
    print('%-28s vectors %5d | a0 not the hero / binary only %5d | non-prefix pools %5d | prefix pools %5d | the port of the C# agrees on %5d | disagrees %d %s' % (label, len(vecs), n_nothero, n_nonprefix, n_prefix, n_ok, n_prefix - n_ok, bad))
    return n_prefix, n_ok


tot = [0, 0]
for d, nm in ((sys.argv[1], 'vec_water2_heal_full'), (sys.argv[2] if len(sys.argv) > 2 else None, 'vec_heal_full (h4f1)')):
    if not d:
        continue
    f = [x for x in os.listdir(d) if 'heal_full' in x][0]
    vecs = json.load(open(os.path.join(d, f)))['vectors']
    a, b = replay(vecs, nm)
    tot[0] += a
    tot[1] += b
print('TOTAL prefix-pool hero vectors replayed on the port of the C#:', tot[0], 'agree:', tot[1])
