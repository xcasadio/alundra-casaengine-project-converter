import sys, time, os
sys.path.insert(0, 'w/h4o')
import water1_lib as L
t0 = time.time()
res = L.run(ticks=110, item=0x2E, herohp=(4, 12))
print('elapsed', time.time() - t0)
for r in res['rows']:
    ev = [L.jfmt(n, a) for (n, a) in r['journal'] if not (n == 'sound' and a == 0)]
    orbs = {i: (e['status'], e['type']) for i, e in r['ents'].items() if i and e['type'] == 19}
    if r['t'] <= 6 or r['t'] in (33, 34, 35, 40, 41, 42, 43, 44, 45, 101, 102, 103, 104, 105, 109, 110) or ev:
        print(r['t'], 'inuse=%#x ph=%d cnt=%d heal=%d mp=%d anim=%#x' % (r['inuse'], r['phase'], r['counter'], r['heal'], r['mp'], r['hero_anim_t']), 'count', r['count'], orbs, ev)
print('uninit', res['uninit'])
