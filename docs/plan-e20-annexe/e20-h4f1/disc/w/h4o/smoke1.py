import sys, time
sys.path.insert(0,'.')
import water1_lib as L
t0=time.time()
res = L.run(ticks=360, herohp=(4,12))
print('elapsed', time.time()-t0)
rows = res['rows']
prev=None
for r in rows:
    h = r['ents'].get(0,{})
    orbs = {i:e for i,e in r['ents'].items() if i and e['type']==19}
    desc = ' '.join('s%d:st%d/(%d,%d,%d)/f=%#x/w28x=%d,%d,%d,%d,%d/cc=%d,%d' % (i,e['status'],e['x']>>16,e['y']>>16,e['z'],e['flags'],e['w280'],e['w284'],e['w288'],e['w28c'],e['w290'],e['cc'],e['d0']) for i,e in orbs.items())
    key=(r['phase'],r['inuse'],r['hero_anim_t'],len(orbs))
    ev=[L.jfmt(n,a) for (n,a) in r['journal'] if not (n=='sound' and a==0)]
    if r['t'] in (1,2,3,33,34,35,40,41,42,43,44,45,61,62,63,64,81,82,83,84,85,86,95,100) or r['t']>=330 or ev:
        print('t%03d inuse=%#x ph=%d cnt=%d hero(an=%#x hp=%s) count=%d | %s | %s' % (r['t'], r['inuse'], r['phase'], r['counter'], r['hero_anim_t'], h.get('hp'), r['count'], desc, ';'.join(ev)))
