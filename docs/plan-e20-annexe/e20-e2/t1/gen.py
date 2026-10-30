"""gen.py: prints the C# InlineData rows of the pure tests (c1) from the per-tick logs of the oracle of E20.e2 T0 (docs/plan-e20-annexe/e20-e2/t0/replay/run1/outx).
Every number comes from a log line; nothing is computed here but the cadence tables (which tick has a call and no effect)."""
import re
import sys

BASE = 'D:/development/repo/alundra-casaengine-project-converter/docs/plan-e20-annexe/e20-e2/t0/replay/run1/outx/'
LINE = re.compile(r't\s*(\d+)\s+(\S+)\s+(\w+)>(\w+) fc=(\d+)\s+b0=(\d+) face=(\d) sl=(\d) F=\(([-\d]+),([-\d]+),([-\d]+)\) rng (\w+)>(\w+) d=(\d+)(.*)')
FX = re.compile(r'FX(\d+)#(\d+)@\(([-\d]+),([-\d]+),([-\d]+)\)\[F=([-\d]+),([-\d]+),([-\d]+)\] ctx\(state=(\w+) fc=(\d+) b0=(\d+) face=(\d) slope=(\d) hfx=([-\d]+) hfy=([-\d]+)\)')


def load(name):
    rows = {}
    for l in open(BASE + name + '.dust.txt'):
        if l.startswith('#'):
            continue
        m = LINE.match(l.rstrip('\n'))
        if not m:
            continue
        t = int(m.group(1))
        rest = m.group(15)
        rows[t] = dict(t=t, st=m.group(3), fc=int(m.group(5)), b0=int(m.group(6)), face=int(m.group(7)), sl=int(m.group(8)), before=m.group(12), after=m.group(13), d=int(m.group(14)),
                       snd=[int(x) for x in re.findall(r'snd(\d+)', rest)], fx=[tuple(int(v) if re.match(r'-?\d+$', v) and i != 8 else v for i, v in enumerate(f)) for f in FX.findall(rest)])
    return rows


def exp(fxs):
    return ';'.join('%d@%d,%d,%d[%d,%d,%d]' % (f[0], f[2], f[3], f[4], f[5], f[6], f[7]) for f in fxs)


def seed(h):
    return '0x' + h + 'u'


def run_row(name, tick, state):
    r = load(name)[tick]
    f = r['fx'][0]
    ctx = f
    return '[InlineData(0x%s, %d, %d, %d, %d, %d, %d, %d, %s, "%s", %s)] // %s tick %d' % (
        state, ctx[12], ctx[9], ctx[13], ctx[14], f[2], f[3], f[4], seed(r['before']), exp(r['fx']), seed(r['after']), name, tick)


def prep_row(name, tick):
    r = load(name)[tick]
    f = r['fx'][0]
    return '[InlineData(%d, %d, %d, %d, %d, %d, %d, %s, "%s", %s)] // %s tick %d' % (f[12], f[9], f[10], f[11], f[2], f[3], f[4], seed(r['before']), exp(r['fx']), seed(r['after']), name, tick)


def swim_row(name, tick):
    r = load(name)[tick]
    f = r['fx'][0]
    return '[InlineData(%d, %d, %d, %d, %d, %d, %s, "%s", %s)] // %s tick %d' % (f[9], f[13], f[14], f[2], f[3], f[4], seed(r['before']), exp(r['fx']), seed(r['after']), name, tick)


def sand_row(name, tick, state):
    r = load(name)[tick]
    f = r['fx'][0]
    return '[InlineData(0x%s, %d, %s, "%s", %s)] // %s tick %d' % (state, f[9], seed(r['before']), exp(r['fx']), seed(r['after']), name, tick)


def land_row(name, tick):
    r = load(name)[tick]
    f = r['fx'][0]
    return '[InlineData(%d, %s, "%s", %s)] // %s tick %d' % (f[12], seed(r['before']), exp(r['fx']), seed(r['after']), name, tick)


def cadence(name, state_hex, first, last):
    """(fc at the call, created) for the ticks first..last of a log: the call of tick t has fc = t - 1."""
    rows = load(name) if False else None
    out = []
    allrows = {}
    for l in open(BASE + name + '.dust.txt'):
        if l.startswith('#'):
            continue
        m = LINE.match(l.rstrip('\n'))
        if m:
            allrows[int(m.group(1))] = (int(m.group(14)), FX.findall(m.group(15)))
    for t in range(first, last + 1):
        d, fx = allrows[t]
        out.append((t - 1, len(fx) > 0, d))
    return out


if __name__ == '__main__':
    what = sys.argv[1]
    if what == 'run':
        for a in [('p/P-sprint', 29, '03'), ('p/P-sprint', 33, '03'), ('p/P-sprint', 37, '03'), ('p/P-s1run', 33, '03'), ('p/P-s2run', 33, '03'), ('p/P-s3run', 33, '03'), ('p/P-stop', 65, '2A'),
                  ('p/P-tackle', 41, '04'), ('p/P-s2run', 73, '2A'), ('x7/X7-run-down', 29, '03'), ('x7/X7-run-left', 29, '03'), ('x7/X7-run-up', 29, '03')]:
            print(run_row(*a))
    elif what == 'prep':
        for a in [('x1/X1-prep-face3', 33), ('x1/X1-prep-face3', 41), ('x1/X1-prep-face3', 49), ('x1/X1-prep-face3', 57), ('x1/X1-prep-face3', 77), ('x1/X1-prep-face0', 33), ('x1/X1-prep-face0', 77),
                  ('x1/X1-prep-face1', 33), ('x1/X1-prep-face2', 33), ('x2/X2-prep-slope1', 33), ('x2/X2-prep-slope1', 89), ('x2/X2-prep-slope2', 33), ('x2/X2-prep-slope3', 33)]:
            print(prep_row(*a))
    elif what == 'swim':
        for a in [('p/P-deep', 25), ('p/P-deep', 33), ('x7/X7-dive-down', 25), ('x7/X7-dive-left', 25), ('x7/X7-dive-up', 25)]:
            print(swim_row(*a))
    elif what == 'sand':
        print(sand_row('x3/X3-sand-23', 1, '23'))
        print(sand_row('x3/X3-sand-24', 1, '24'))
        print(sand_row('x3/X3-sand-23-negative', 1, '23'))
    elif what == 'land':
        for a in [('p/P-jump', 22), ('p/P-s1jump', 22), ('p/P-s3jump', 22), ('x4/X4-land-s2-2C', 1), ('x4/X4-land-s4-2C', 1), ('x4/X4-land-s5-2C', 1), ('x4/X4-land-s6-2C', 1), ('x4/X4-land-s7-2C', 1)]:
            try:
                print(land_row(*a))
            except Exception as e:
                print('//', a, 'ERR', e)
    elif what == 'cad':
        print(cadence(sys.argv[2], sys.argv[3], int(sys.argv[4]), int(sys.argv[5])))


def prep_gate(name, slope):
    rows = {}
    for l in open(BASE + name + '.dust.txt'):
        if l.startswith('#'):
            continue
        m = LINE.match(l.rstrip('\n'))
        if m:
            fx = FX.findall(m.group(15))
            rows[int(m.group(1))] = (int(m.group(6)), fx)
    out = []
    for t in range(2, 122):
        b0 = rows[t - 1][0] if t > 1 else 0
        fc = t - 1
        fx = rows[t][1]
        if fx:
            assert int(fx[0][10]) == b0 and int(fx[0][9]) == fc, (name, t, fx[0][10], b0)
        if fc % 4 == 0 or fc in (33, 35, 77, 78, 79):
            out.append('[InlineData(%d, %d, %d, %s)] // %s tick %d' % (slope, b0, fc, 'true' if fx else 'false', name, t))
    return out


def sand_cad(name):
    created = []
    for l in open(BASE + name + '.dust.txt'):
        if l.startswith('#'):
            continue
        m = LINE.match(l.rstrip('\n'))
        if m and FX.findall(m.group(15)):
            created.append(int(m.group(1)) - 1)
    return created


if __name__ == '__main__' and sys.argv[1] == 'gate':
    for l in prep_gate('x1/X1-prep-face3', 0):
        print(l)
    print('---')
    for l in prep_gate('x2/X2-prep-slope1', 1):
        print(l)
if __name__ == '__main__' and sys.argv[1] == 'sandcad':
    print(sand_cad('x3/X3-sand-23'), sand_cad('x3/X3-sand-24'))
