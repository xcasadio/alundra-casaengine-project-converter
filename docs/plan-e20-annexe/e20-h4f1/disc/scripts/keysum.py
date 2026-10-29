"""keysum.py - summarize a water-1 key: the births, status changes, events, the item chronology, the deaths"""
import json
import sys

def load(path):
    return json.load(open(path))

def summ(path, detail=False):
    d = load(path)
    rows = d['rows']
    print('==', d['scenario'], d['meta'].get('ticks'), 'ticks; targets', d['meta'].get('targets'), 'hurt', d['meta'].get('hurt'), 'hero', d['meta'].get('hero'))
    seen = {}
    prev_item = None
    for r in rows:
        t = r['t']
        it = (r['item']['inuse'], r['item']['phase'])
        if it != prev_item:
            print('  t%03d item inuse=%#x phase=%d counter=%d heal=%d mp=%d hero anim=%#x hp=%s' % (t, it[0], it[1], r['item']['counter'], r['item']['heal'], r['item']['mp'], r['hero']['anim_t'], r['hero']['hp']))
            prev_item = it
        for k, e in r['ents'].items():
            if e['type'] != 19:
                continue
            key = (k, e['id'])
            st = seen.get(key)
            if st is None:
                print('  t%03d BORN slot %s status %d at (%d,%d,%d) w28x=%s' % (t, k, e['status'], e['x'] >> 16, e['y'] >> 16, e['z'], (e['w280'], e['w284'], e['w288'], e['w28c'], e['w290'])))
                seen[key] = e['status']
            elif st != e['status']:
                print('  t%03d slot %s status %d -> %d at (%d,%d,%d) flags=%#x touch=%s ground=%s adj13c=%s w290=%d' % (t, k, st, e['status'], e['x'] >> 16, e['y'] >> 16, e['z'], e['flags'], e['touch'], e['ground'], e['adj13c'], e['w290']))
                seen[key] = e['status']
        ev = [x for x in r['events']]
        if ev:
            print('  t%03d events: %s' % (t, '; '.join(ev)))
    # slots that vanish
    last = {}
    for r in rows:
        for k, e in r['ents'].items():
            if e['type'] == 19:
                last[(k, e['id'])] = r['t']
    print('  last tick seen per orb:', sorted(((k[0], t) for k, t in last.items()), key=lambda x: x[1]))

if __name__ == '__main__':
    for p in sys.argv[1:]:
        summ(p)
