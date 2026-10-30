"""facts_cast.py - h4f2 discovery (read-only): the numbers of the base key water2_cast_pf (births, first orbit tick, extents of each orb, release, flight, landing, the pilot) printed for the report.
usage: python -B scripts/facts_cast.py KEYSDIR [name]   (from the h4f2 folder)"""
import json
import os
import sys

kd = sys.argv[1]
name = sys.argv[2] if len(sys.argv) > 2 else 'water2_cast_pf'
d = json.load(open(os.path.join(kd, name + '.json')))
rows = {r['t']: r for r in d['rows']}


def px(v):
    return v / 65536.0


born = {}
for r in d['rows']:
    for slot, e in r['ents'].items():
        if e['type'] == 19 and e['id'] not in born:
            born[e['id']] = (r['t'], slot)
print('orbs (id: birth tick, slot):', {k: v for k, v in sorted(born.items(), key=lambda kv: kv[1][0])})
for oid, (S, slot) in sorted(born.items(), key=lambda kv: kv[1][0]):
    print('--- orb id %d slot %s born at %d' % (oid, slot, S))
    for t in (S, S + 1, S + 2):
        e = rows[t]['ents'][slot]
        print('   t%03d status %d pos (%d,%d,%d) raw ; w280..w290 (%d,%d,%d,%d,%d) ; cc,d0=(%d,%d) dc,e0=(%d,%d) ; fx,fy,fz=(%d,%d,%d) ; anim %d/%d ; box %s ; atk %s/%s ; flags %#x' % (
            t, e['status'], e['x'], e['y'], e['z'], e['w280'], e['w284'], e['w288'], e['w28c'], e['w290'], e['cc'], e['d0'], e['dc'], e['e0'], e['fx'], e['fy'], e['fz'], e['anim_t'], e['anim_c'], e['hb'], e['atk_attr'], e['atk_pow'], e['flags']))
    # extents relative to the hero while orbiting, radius reach, animation switch
    xs, ys, rmax, reach, anim1 = [], [], 0, None, None
    last_orbit = None
    release = None
    land = None
    for t in range(S + 1, d['rows'][-1]['t'] + 1):
        r = rows.get(t)
        if r is None:
            break
        e = r['ents'].get(slot)
        if e is None or e['id'] != oid:
            break
        if e['w290'] > 0:
            hx, hy = r['hero']['x'], r['hero']['y']
            xs.append(e['x'] - hx)
            ys.append(e['y'] - hy)
            last_orbit = t
            if e['w288'] > rmax:
                rmax = e['w288']
            if reach is None and e['w288'] == e['w278' if 'w278' in e else 'w288']:
                pass
            if anim1 is None and e['anim_t'] == 1:
                anim1 = t
        elif release is None:
            release = t
            print('   release tick %d : flags %#x ForceZ(fz) %d  push(cc,d0)=(%d,%d) draws %s w290 %d dir_t %d' % (t, e['flags'], e['fz'], e['cc'], e['d0'], r['draws'], e['w290'], e['dir_t']))
        if e['status'] == 4 and land is None:
            land = t
    print('   orbit last tick %s ; radius max %d ; X offset range [%.2f, %.2f] px ; Y offset range [%.2f, %.2f] px ; animation 1 from tick %s ; death tick %s' % (last_orbit, rmax, px(min(xs)), px(max(xs)), px(min(ys)), px(max(ys)), anim1, land))
    # the ticks the radius is at 3584 / 2048 / 3072
    firsts = {}
    for t in range(S + 1, (last_orbit or S) + 1):
        e = rows[t]['ents'][slot]
        firsts.setdefault(e['w288'], t)
    print('   first tick at radius: ', {k: v for k, v in firsts.items() if k in (64, 96, 1024, 2048, 3072, 3584)})
# pilot
prev = None
for t in sorted(rows):
    it = rows[t]['item']
    key = (it['inuse'], it['phase'])
    if key != prev:
        print('item tick %d: inuse %#x phase %d counter %d heal %d mp %d' % (t, key[0], key[1], it['counter'], it['heal'], it['mp']))
        prev = key
for t in sorted(rows):
    r = rows[t]
    if r['hero']['anim_t'] in (0x32, 0x33, 0x34) and (t - 1 not in rows or rows[t - 1]['hero']['anim_t'] != r['hero']['anim_t']):
        print('hero animation %#x from tick %d' % (r['hero']['anim_t'], t))
for t in (172,):
    print('heal tick events:', rows[t]['events'], 'rng0 %08x rng1 %08x draws %s' % (rows[t]['rng0'], rows[t]['rng1'], rows[t]['draws']))
print('total draws over the key:', sum(r['draws'] or 0 for r in d['rows']))
