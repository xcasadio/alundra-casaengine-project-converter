"""keysum2.py - h4f2 discovery (read-only): summarises the water-2 keys (item 0x2E).
usage: python -B scripts/keysum2.py KEYSDIR [name ...]      (no name: one compact block per key, in the manifest order)
For every key: the item chronology (inuse / phase changes with the hero animation), the births and deaths of the orbs (type 19), their status changes, the events (sounds and effects) and the draws of the generator."""
import json
import os
import sys


def load(path):
    return json.load(open(path))


def px(v):
    return v / 65536.0


def summarize(path, out, detail=True):
    d = load(path)
    rows = d['rows']
    m = d['meta']
    out.append('== %s : %s ticks ; item %s ; targets %s ; hurt %s ; hero %s ; herohp %s ; mp %s ; patch %s ; lock %s' % (d['scenario'], m.get('ticks'), hex(m['item']) if m.get('item') else None, m.get('targets') or '-', m.get('hurt'), m.get('hero'), m.get('herohp'), m.get('mp'), m.get('patch'), m.get('lock')))
    prev_item = None
    seen = {}
    last_seen = {}
    prev_hp = None
    draws_extra = []
    for r in rows:
        t = r['t']
        it = (r['item']['inuse'], r['item']['phase'])
        if it != prev_item:
            out.append('  t%03d item inuse=%#x phase=%d counter=%d heal=%d mp=%d hero anim=%#x hp=%s' % (t, it[0], it[1], r['item']['counter'], r['item']['heal'], r['item']['mp'], r['hero']['anim_t'], r['hero']['hp']))
            prev_item = it
        if r['hero']['hp'] != prev_hp:
            if prev_hp is not None:
                out.append('  t%03d hero hp %s -> %s' % (t, prev_hp, r['hero']['hp']))
            prev_hp = r['hero']['hp']
        for k, e in r['ents'].items():
            if e['type'] != 19:
                continue
            key = (k, e['id'])
            st = seen.get(key)
            last_seen[key] = t
            if st is None:
                out.append('  t%03d BORN slot %s status %d at (%.2f,%.2f) z=%d words(280..290)=%s' % (t, k, e['status'], px(e['x']), px(e['y']), e['z'], (e['w280'], e['w284'], e['w288'], e['w28c'], e['w290'])))
                seen[key] = e['status']
            elif st != e['status']:
                out.append('  t%03d slot %s status %d -> %d at (%.2f,%.2f) z=%d flags=%#x touch=%s ground=%s slope=%s w290=%d' % (t, k, st, e['status'], px(e['x']), px(e['y']), e['z'], e['flags'], e['touch'], e['ground'], e['slope'], e['w290']))
                seen[key] = e['status']
        if r['events']:
            out.append('  t%03d events: %s' % (t, '; '.join(r['events'])))
        # draws beyond the one step of the frame
        if r["draws"] is None or r["draws"] > 0:
            draws_extra.append((t, r['draws']))
    out.append('  draws>0 per tick: %s' % (draws_extra[:40]))
    out.append('  last tick seen per orb (slot, id, t): %s' % sorted(((k[0], k[1], t) for k, t in last_seen.items()), key=lambda x: (x[2], x[0])))
    return d


if __name__ == '__main__':
    kd = sys.argv[1]
    names = sys.argv[2:]
    if not names:
        names = [l.split()[1][:-5] for l in open(os.path.join(kd, 'manifest.txt'))]
    out = []
    for n in names:
        summarize(os.path.join(kd, n + '.json'), out)
    print('\n'.join(out))
