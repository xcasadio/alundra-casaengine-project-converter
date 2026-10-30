import sys, time
sys.path.insert(0,'.')
import water1_lib as L
res = L.run(ticks=1100, herohp=(4,12))
rows = res['rows']
last=None
for r in rows:
    orbs = {i:e for i,e in r['ents'].items() if i and e['type']==19}
    ev=[L.jfmt(n,a) for (n,a) in r['journal'] if not (n=='sound' and a==0)]
    sig = tuple((i,e['status']) for i,e in orbs.items())
    if r['t']>=340 and (sig!=last or ev):
        print('t%03d inuse=%#x ph=%d %s | %s' % (r['t'], r['inuse'], r['phase'], ' '.join('s%d:st%d/(%d,%d,%d)/an%d,%d/ae%d' % (i,e['status'],e['x']>>16,e['y']>>16,e['z']>>16,e['anim_t'],e['anim_c'],e['animend']) for i,e in orbs.items()), ';'.join(ev)))
    last=sig
print('max z', max((e['z'] for r in rows for i,e in r['ents'].items() if i and e['type']==19), default=None)>>16)
