"""card.py - h3e-r2-m10: turns the per-tick table (dep_*.tsv) of one departure into the table of its key ticks, every row citing the line of the .tsv it is read from.
usage: python -B card.py KEYDIR [--compact] NAME [NAME ...]       (KEYDIR = keys/A ; NAME = east_156 ...)"""
import sys
import os


def load(path):
    rows = []
    with open(path, encoding='utf-8') as f:
        lines = f.read().split('\n')
    cols = lines[1].split('\t')
    for i, l in enumerate(lines[2:], start=3):
        if not l.strip():
            continue
        r = dict(zip(cols, l.split('\t')))
        r['_line'] = i
        rows.append(r)
    return rows, lines[0]


def card(keydir, name, compact=False):
    path = os.path.join(keydir, 'dep_%s.tsv' % name)
    rows, hdr = load(path)
    K = next((int(r['t']) for r in rows if r['bst'] == '3'), None)
    byt = {int(r['t']): r for r in rows}
    sel = []

    def add(label, r):
        if r is None:
            return
        for i, s in enumerate(sel):
            if s[1] is r:
                sel[i] = (s[0] + ' ; ' + label, r)
                return
        sel.append((label, r))
    add('tick 4 : fin de l\'appui, la bombe naît dans les mains', byt[4])
    if not compact:
        add('tick 50 : Carré, le lancer', byt[50])
    if K:
        rk = byt[K]
        rest = next((r for r in rows if r['bst'] != '0' and r['bx'] == rk['bx'] and r['by'] == rk['by'] and r['bz'] == '0.00' and int(r['t']) > 50), None)
        add('la bombe au repos', rest)
        add('K : statut 3 de la bombe', rk)
    add('Alundra blessée', next((r for r in rows if r['hp'] != '10'), None))
    add('0x95 renvoie 1 dans le programme (« vu ») ; 0x8E', next((r for r in rows if '95' in r['ops'].split(',') and r['res'] == '1'), None))
    add('0x8F ; 0x8B : naissance de l\'enfant', next((r for r in rows if '8F' in r['ops'].split(',')), None))
    t5b = next((r for r in rows if '5B' in r['ops'].split(',')), None)
    add('0x5B ; 0x5E : le saut commence', t5b)
    add('l\'enfant touche le sol', next((r for r in rows if t5b and int(r['t']) > int(t5b['t']) and r['cgr'] == '1'), None))
    add('0x8D passe ; 0x59', next((r for r in rows if '59' in r['ops'].split(',')), None))
    mon = next((r for r in rows if r['money'] != '0'), None)
    add('l\'argent monte : l\'enfant est ramassé', mon)
    if mon:
        add('l\'emplacement de l\'enfant est libre', next((r for r in rows if int(r['t']) > int(mon['t']) and r['cst'] == '0'), None))
    if not compact:
        add('bombe : statut 4 (fin de l\'explosion)', next((r for r in rows if r['bst'] == '4'), None))
        add('bombe : emplacement libre', next((r for r in rows if K and int(r['t']) > K and r['bst'] == '0'), None))
        add('dernier tick du relevé', rows[-1])
    sel.sort(key=lambda s: int(s[1]['t']))
    out = ['**%s** (%s)' % (name, hdr[2:]), '']
    if compact:
        out.append('| événement | t (K+) | Alundra x, y, PV, anim | bombe x, y, st | Result | enfant x, y, z, st | argent | ligne |')
        out.append('|---|---|---|---|---|---|---|---|')
    else:
        out.append('| événement | t | K+ | Alundra x, y, z, PV, anim | bombe x, y, statut | Result | enfant x, y, z, statut, sol | argent | ligne |')
        out.append('|---|---|---|---|---|---|---|---|---|')
    for label, r in sel:
        kk = ('%+d' % (int(r['t']) - K)) if K else '-'
        src = '%s:%d' % (os.path.basename(path), r['_line'])
        if compact:
            child = ('%s, %s, %s, st %s' % (r['cx'], r['cy'], r['cz'], r['cst'])) if r['cst'] != '0' else '-'
            out.append('| %s | %s (K%s) | %s, %s, %s, %s | %s, %s, st %s | %s | %s | %s | %s |' % (
                label, r['t'], kk, r['hx'], r['hy'], r['hp'], r['hanim'], r['bx'], r['by'], r['bst'], r['res'], child, r['money'], src))
        else:
            child = ('%s, %s, %s, st %s, sol %s' % (r['cx'], r['cy'], r['cz'], r['cst'], r['cgr'])) if r['cst'] != '0' else '-'
            out.append('| %s | %s | %s | %s, %s, %s, PV %s, anim %s | %s, %s, st %s | %s | %s | %s | %s |' % (
                label, r['t'], kk, r['hx'], r['hy'], r['hz'], r['hp'], r['hanim'], r['bx'], r['by'], r['bst'], r['res'], child, r['money'], src))
    return '\n'.join(out)


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    kd = sys.argv[1]
    compact = '--compact' in sys.argv
    for n in [a for a in sys.argv[2:] if not a.startswith('--')]:
        print(card(kd, n, compact))
        print()
