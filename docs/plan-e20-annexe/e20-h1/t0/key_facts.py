"""E20.h1 T0 (d): the expected values of the probes, read ONLY in the remade keys (36 files: the 30 of disc/oracle/keys/ and the 6 of t0/keys/), written BEFORE any run of the DLL.
usage: python -B key_facts.py KEYSDIR1 KEYSDIR2 > key_facts.txt   (also writes expected.json next to itself)
The Z of an EFFECT is the same number in the DLL as in the binary (the creation takes the hero's PosZ + 1 = the binary's Z, ADR-0026); the hero's own PosZ is the binary's minus 1. Per key: the uses (sounds 48/49/50), the refusals (sound 3), the effects created per tick, the draws, the final life/magic/count."""
import glob, json, os, sys
keys = {}
for d in sys.argv[1:]:
    for f in sorted(glob.glob(os.path.join(d, 'key_*_pf.json'))):
        j = json.load(open(f))
        keys[j['label']] = j
exp = {}
for name in sorted(keys):
    j = keys[name]
    ticks = {}
    for r in j['rows']:
        evs = r['events']
        sounds = [e[1] for e in evs if e[0] == 'sound']
        effs = [e[1] for e in evs if e[0] == 'effect']
        made = [e for e in r['effects'] if e['obtained']]
        ticks[r['t']] = dict(hp=r['hero_hp'], hpmax=r['hero_hpmax'], mp=r['stats_mp'], mpmax=r['stats_mpmax'], count=r['count'], sounds=sounds,
                             effects=[dict(anim=e['args'][2], x=e['args'][3], y=e['args'][4], z=e['args'][5], fx=e['fx54'], fy=e['fy58'], fz=e['fz5c'], cx=e['x3c'], cy=e['y40'], cz=e['z44']) for e in made],
                             refused=sum(1 for e in r['effects'] if not e['obtained']), rng0=r['rng0'], rng1=r['rng1'], rng2=r['rng2'], draws=r['draws'], steps=r['draws'] + 1,
                             **({'pos0': r['pos0']} if 'pos0' in r else {}))
    exp[name] = dict(args=j['args'], ticks=ticks)
    uses = [(t, v['sounds']) for t, v in ticks.items() if any(s in (48, 49, 50) for s in v['sounds'])]
    refusals = [t for t, v in ticks.items() if 3 in v['sounds']]
    fin = ticks[max(ticks)]
    print('%-28s uses %-24s refusals %-8s effects %-3d draws %-4d final hp %d/%d mp %d/%d count %d' % (name, [(t, [s for s in ss if s in (48, 49, 50)]) for t, ss in uses], refusals,
          sum(len(v['effects']) for v in ticks.values()), sum(v['draws'] for v in ticks.values()), fin['hp'], fin['hpmax'], fin['mp'], fin['mpmax'], fin['count']))
json.dump(exp, open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'expected.json'), 'w'), sort_keys=True)
