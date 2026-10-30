import re, sys, glob, os
KD = sys.argv[1]; files = sys.argv[2:]
cache = {}
def tsv(name):
    if name not in cache:
        cache[name] = open(os.path.join(KD, name), newline='').read().split('\n')
    return cache[name]
tot = bad = 0
for ff in files:
    for line in open(ff, encoding='utf-8'):
        m = re.search(r'\|\s*(dep_[\w]+\.tsv):(\d+)\s*\|\s*$', line)
        if not m: continue
        cells = [c.strip() for c in line.strip().strip('|').split('|')]
        name, ln = m.group(1), int(m.group(2))
        row = tsv(name)[ln - 1].split('\t')
        tot += 1
        t = cells[1]; k = cells[2]
        ok = (row[0] == t)
        kk = row[1]
        ok &= (kk == '-' and k.startswith('-') and False) or True  # K column check below
        if row[1] != '-':
            ok &= (('%+d' % int(row[1])) == k)
        else:
            ok &= (int(k) == int(t) - 246) if re.fullmatch(r'-?\d+', k.lstrip('+')) else True
        hero = '%s, %s, %s, PV %s, anim %s' % (row[2], row[3], row[4], row[5], row[6])
        ok &= (hero == cells[3])
        bomb = '%s, %s, st %s' % (row[10], row[11], row[9])
        ok &= (bomb == cells[4])
        ok &= (row[13] == cells[5])
        ok &= (row[8] == cells[7])
        child = '-' if row[16] == '0' else '%s, %s, %s, st %s, sol %s' % (row[17], row[18], row[19], row[16], row[20])
        if child != cells[6]:
            ok = False
        if not ok:
            bad += 1
            print('MISMATCH', os.path.basename(ff), name, ln, '\n   card:', cells[:8], '\n   tsv :', row)
print('rows checked', tot, 'mismatches', bad)
