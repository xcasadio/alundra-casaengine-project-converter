"""E20.h1 T0 (c): the adapter addresses -> members of D-H1-7 (disc/report.md section 3.g), applied to EVERY address read or written by the 2 649 vectors of the five starts and the six heals
(the dispatcher and TryUseItem vectors are h0a's), and the classification of the vectors that the DLL cannot replay ("binaire seul").
usage: python -B adapter_scan.py VECDIR > adapter_scan.txt        (VECDIR = a regenerated oracle/vec; writes vector_classes.tsv next to this script)
A class of addresses without a member is a STOP of the plan (rule of D-H4B1-3); the scan prints UNMAPPED and exits 1 then.
Classes of "binary only" vectors (the DLL has no member that can take them):
  table_size    the 15 vectors of the starts that make the inventory table size [0x8017638C] vary (the DLL has ItemsCount = 99 as a constant) - D-H1-7, critic C-1
  a0_not_hero   the 18 vectors of the heals where a0 is not the hero (0x801E4000, another entity) - D-H1-1 (the bodies take the hero alone), critic C-8
  pool_nonprefix  (T0 FINDING, not in the plan) the vectors whose hook 0x8003BDD8 answers a creation after a refusal: no reservoir can do that (a refused Create means every later one is refused,
                  the pool being scanned from its start and nothing freed inside a body); the adapter would map the hook to EffectReservoir.Create, which only ever answers a prefix of obtained
                  creations then refusals. Proposed as "binaire seul" for the decision of the main session (see results.md)."""
import collections, glob, json, os, sys

HERO = 0x80127D30
OTHER = 0x801E4000
STATS_PTR, INV_PTR, TBLSZ, RNG = 0x80176318, 0x8017631C, 0x8017638C, 0x80098708
HEAL = ('80032E50', '80032F84', '800330FC', '80033274', '800336F0', '80033A2C')
START = ('80034680', '800346F0', '80034760', '800347D4', '80034870')


def classify(a):
    for base, nm in ((HERO, 'hero'), (OTHER, 'other')):
        if base <= a < base + 0x294:
            m = {0x14: 'EntityScriptProxy.Hp', 0x18: 'EntityScriptProxy.HpMax', 0x114: 'EntityScriptProxy.PosX', 0x118: 'EntityScriptProxy.PosY', 0x11C: 'EntityScriptProxy.PosZ + 1'}
            return (nm + ' ' + m[a - base]) if (a - base) in m else None
    if a in (STATS_PTR, INV_PTR, TBLSZ, RNG):
        return {STATS_PTR: 'pointer to PlayerStats', INV_PTR: 'pointer to NumberOfItems', TBLSZ: 'PlayerManager.ItemsCount (99)', RNG: 'GameRandom.RandomSeed'}[a]
    if 0x801E1000 <= a < 0x801E1008:
        return 'PlayerStats.' + ['Hp', 'HpMax', 'Mp', 'MpMax'][(a - 0x801E1000) // 2]
    if 0x801E2000 <= a < 0x801E2000 + 4 * 0x63 + 4:
        return 'GameState.NumberOfItems[2 * item + 1]'
    if 0x801E8000 <= a < 0x801E8000 + 0x100 * 32:
        m = {0x3C: 'X', 0x40: 'Y', 0x44: 'Z', 0x54: 'ForceX', 0x58: 'ForceY', 0x5C: 'ForceZ'}
        o = (a - 0x801E8000) & 0xFF
        return ('EffectSlot.' + m[o]) if o in m else None
    if 0x80023654 <= a < 0x80023694:
        return 'NativeEffects.BurstTableX'
    if 0x80023694 <= a < 0x800236D4:
        return 'NativeEffects.BurstTableY'
    return None


def main(vecdir):
    out = os.path.dirname(os.path.abspath(__file__))
    mapped = collections.Counter()
    unmapped = collections.Counter()
    rows = ['file\tid\tclass\treason']
    summary = collections.OrderedDict()
    for f in sorted(glob.glob(os.path.join(vecdir, '*.json'))):
        tag = os.path.basename(f).split('_')[-1][:-5]
        if tag not in HEAL and tag not in START:
            continue
        d = json.load(open(f))
        c = collections.Counter()
        for v in d['vectors']:
            for kind in ('reads', 'writes'):
                for a, sz, val in v[kind]:
                    m = classify(a)
                    if m:
                        mapped[m] += 1
                    else:
                        unmapped[(os.path.basename(f), hex(a))] += 1
            reasons = []
            if tag in START and any(r[0] == TBLSZ and r[2] != 99 for r in v['reads']):
                reasons.append('table_size')
            if tag in HEAL and v['args'] and v['args'][0] != HERO:
                reasons.append('a0_not_hero')
            obt = [1 if x else 0 for x in v['stubs'].get('0x8003bdd8', [])]
            if obt != sorted(obt, reverse=True):
                reasons.append('pool_nonprefix')
            cls = '+'.join(reasons) if reasons else 'replayable'
            for r in (reasons or ['replayable']):
                c[r] += 1
            rows.append('%s\t%d\t%s\t%s' % (os.path.basename(f), v['id'], v['class'], cls))
        summary[os.path.basename(f)] = (len(d['vectors']), dict(c))
    print('classes of addresses read or written, with their member:')
    for k, n in sorted(mapped.items()):
        print('  %-40s %d accesses' % (k, n))
    print('UNMAPPED: %d %s' % (len(unmapped), list(unmapped.items())[:20]))
    print('vectors per file: total and per reason (a vector may carry several):')
    tot = collections.Counter()
    for k, (n, c) in summary.items():
        print('  %-36s %4d %s' % (k, n, c))
        tot['all'] += n
        for r, x in c.items():
            tot[r] += x
    print('totals', dict(tot))
    open(os.path.join(out, 'vector_classes.tsv'), 'w').write('\n'.join(rows) + '\n')
    return 1 if unmapped else 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1]))
