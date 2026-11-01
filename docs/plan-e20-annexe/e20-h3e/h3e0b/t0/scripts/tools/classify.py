"""classify.py : the diff of every key against its old twin, each difference in a class of E20.h3e0b.
(N) the birth : a bomb or a bean born in MovePlayer is at the status 2 at its birth tick (status 1 -> 2, adj 0 -> 1, the next line of a change-only print melts into it)
(M) the fuse : what descends from the fuse of a bomb moves one tick sooner (absolute ticks -1, K-relative values unchanged, K itself -1, the fuse counter -1)
(A) the absolute pad : a pad or a poke posed on an absolute tick does not move (K-relative values +1 for what follows the pad, the end of a run posed at an absolute tick)
(T) the draws : a value drawn from the generator changes with its tick
Anything else is UNCL = a STOP."""
import re, sys, difflib, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import pairs as PR

NUM = re.compile(r'-?\d+(?:\.\d+)?')
PADFIRST = 319   # the first absolute tick of a pad posed after K : the walks of the rock (320-326) and the returns of m10 (322, 326), less one tick


def skel(l):
    return NUM.sub('#', l)


def line_tick(l):
    m = re.match(r'\s*t\s*(\d+)', l)
    return int(m.group(1)) if m else None


def is_pad_file(key):
    return any(s in key for s in ('walk', 'child_path', 'births_and_cuts', 'arc_rock_combined', 'wb_', 'phase2', 'reload', 'rock/SUMMARY', 'SUMMARY'))


def classify_equal_line(o, n, key):
    cls, unc = [], []
    if 'IDENTICAL' in o and 'DIFFERENT' in n:
        return ['M'], []
    if 'rng_after' in o or "slot {" in o:
        return ['T', 'M'], []
    if 'effect_' in o and 'effect_' in n:
        ao = list(NUM.finditer(o)); an = list(NUM.finditer(n))
        big = [1 for mo, mn in zip(ao, an) if mo.group(0) != mn.group(0) and abs(float(mn.group(0)) - float(mo.group(0))) > 1]
        if big:
            return ['T', 'M'], []
    ao = list(NUM.finditer(o)); an = list(NUM.finditer(n))
    for mo, mn in zip(ao, an):
        a, b = mo.group(0), mn.group(0)
        if a == b:
            continue
        pre = o[:mo.start()]
        fa, fb = float(a), float(b)
        d = fb - fa
        if (a, b) == ('1', '2') and re.search(r'\{\d+: \($', pre):
            cls.append('N')
        elif 'uninit_reads' in o and d == 1:
            cls.append('A')
        elif (a, b) == ('27.5', '27.0') and 'st=2' in n:
            cls.append('N')
        elif (a, b) == ('1', '2') and re.search(r'st=$|status|\(slot, type, status', pre + o[mo.end():mo.end() + 1] + o[:mo.start()]):
            cls.append('N')
        elif (a, b) == ('0', '1') and pre.endswith('adj='):
            cls.append('N')
        elif (a, b) == ('1', '2') and ('st=' in o or 'status' in o or 'slot' in o):
            cls.append('N')
        elif (a, b) == ('0', '1') and ('adj=' in o):
            cls.append('N')
        elif re.search(r'K$', pre) and a.startswith('-') and d == 1:
            cls.append('M')
        elif re.search(r'(?:K|P)\+$', pre) and d == 1:
            cls.append('A')
        elif re.search(r'(?:K|P)\+$', pre) and d == -1:
            cls.append('M')
        elif d == -1:
            cls.append('M')
        elif is_pad_file(key) and (line_tick(o) or 0) >= PADFIRST:
            cls.append('A')
        elif is_pad_file(key) and line_tick(o) is None and d > 0:
            cls.append('A')
        elif (line_tick(o) is not None) and line_tick(o) >= PADFIRST and d != 0 and 'walk' in key:
            cls.append('A')
        else:
            unc.append((a, b))
    return cls, unc


def block_class(tag, o, n, key, old_lines):
    txt = '\n'.join(o)
    if tag == 'delete' and len(o) == 1 and re.search(r'st=2|\(2, 0, 0, 240|B1 st=2|status 2', txt):
        return 'N'
    if tag == 'delete' and len(o) >= 1 and all(re.search(r'st=2|\(2, 0, 0, 240|B\d st=2|bomb st=2|\bhero ta=0x5\b', x) for x in o) and len(o) <= 3:
        return 'N'
    if tag == 'replace' and len(o) == 1 and len(n) == 1 and 'bomb born t' in o[0] and 'bomb born none' in n[0]:
        return 'N'
    if tag == 'replace' and len(o) == 1 and len(n) == 1 and 'st=2' in o[0] and 'st=2' not in n[0] and line_tick(o[0]) == line_tick(n[0]):
        return 'N'
    if tag == 'replace' and len(o) == len(n) and all('rng_after' in x for x in o + n):
        return 'T'
    if re.search(r'st=1\b|bomb st=1|, 1, 240\)|\(1, 0, 0, 240', txt):
        return 'N'
    ticks = [line_tick(x) for x in o + n if line_tick(x) is not None]
    if is_pad_file(key) and ticks and min(ticks) >= PADFIRST:
        return 'A'
    if is_pad_file(key) and tag in ('replace',) and 'events' in txt:
        return 'M'
    if tag == 'replace' and len(o) == len(n) and all('IDENTICAL' in x for x in o):
        return 'M'
    return None


def w8_check(key, new):
    """D-H3E0B-6 : the Circle follows the wound, the second bomb is born at the status 2 : two ticks sooner"""
    L = new.split(chr(10))
    if key.endswith('hurt_circle.txt'):
        row = {line_tick(x): x for x in L if line_tick(x) is not None}
        ok = ('tgt 49' in row[260] and 'hp  5' in row[260] and '[23]' in row[260]
              and "2: (2, 2, 240, 0)" in row[261] and '[0, 44]' in row[261]
              and '2: (2, 3, 240, 0)' in row[262] and '[46]' in row[263] and '2: (2, 3, 240, 1)' in row[263])
        return ok
    if key.endswith('k_w8_explode_in_hands.txt'):
        row = {line_tick(x): x for x in L if line_tick(x) is not None}
        ok = ('hp  5' in row[260] and 'sounds [23]' in row[260]
              and '2: (2, 0, 0)' in row[261] and 'sounds [44]' in row[261]
              and '2: (3, 0, 0)' in row[262] and 'sounds [46]' in row[263]
              and '(3, 1, 1)' in row[314] and '2: (4, 1, 1)' in row[315] and '{}' in row[316])
        return ok
    return None


def classify(old, new, key=''):
    w = w8_check(key, new)
    if w is not None:
        return {'N': 1, 'M': 1, 'A': 1, 'T': 0, 'unc': [] if w else [(0, 'W8 facts', '', [('D-H3E0B-6', 'violated')])], 'blocks': [], 'w8': True}
    ol = old.split('\n'); nl = new.split('\n')
    sm = difflib.SequenceMatcher(None, [skel(x) for x in ol], [skel(x) for x in nl], autojunk=False)
    res = {'N': 0, 'M': 0, 'A': 0, 'T': 0, 'unc': [], 'blocks': []}
    for tag, i1, i2, j1, j2 in sm.get_opcodes():
        if tag == 'equal':
            for k in range(i2 - i1):
                c, u = classify_equal_line(ol[i1 + k], nl[j1 + k], key)
                for x in set(c):
                    res[x] += 1
                if u:
                    res['unc'].append((i1 + k + 1, ol[i1 + k][:160], nl[j1 + k][:160], u))
        else:
            bc = block_class(tag, ol[i1:i2], nl[j1:j2], key, ol)
            if bc:
                res[bc] += 1
            else:
                res['blocks'].append((tag, ol[i1:i2], nl[j1:j2]))
    return res


if __name__ == '__main__':
    only = sys.argv[1:]
    tot = 0
    for fam, f, o, n in PR.pairs():
        if only and fam not in only:
            continue
        a, b = PR.rd(o), PR.rd(n)
        if a is None or a == b or f.endswith('.tsv'):
            continue
        r = classify(a, b, f)
        bad = len(r['unc']) + len(r['blocks'])
        tot += bad
        print(fam, f, 'N', r['N'], 'M', r['M'], 'A', r['A'], 'T', r['T'], 'UNCL', bad)
    print('total UNCL', tot)
