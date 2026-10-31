import sys
sys.stdout.reconfigure(encoding='utf-8')
sys.path.insert(0, r'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-feedback/h3c-beans/tools/corpus')
import m
mid, cx0, cy0, rad = int(sys.argv[1]), int(sys.argv[2]), int(sys.argv[3]), int(sys.argv[4])
mp = m.Map(mid)
print('map', mid, mp.d['name'], mp.W, 'x', mp.H, ' (height byte; * = walkability != 0)')
print('     ' + ' '.join('%3d' % x for x in range(cx0 - rad, cx0 + rad + 1)))
for y in range(cy0 - rad, cy0 + rad + 1):
    row = []
    for x in range(cx0 - rad, cx0 + rad + 1):
        if 0 <= x < mp.W and 0 <= y < mp.H:
            h = mp.cell('height', x, y); w = mp.cell('walkability', x, y)
            row.append('%2d%s' % (h, '*' if w else ' '))
        else:
            row.append(' . ')
    print('%3d: ' % y + ' '.join(row))
print('records near:')
for r in mp.records:
    tx, ty = int(r['XPos']) // 2, int(r['YPos']) // 2
    if abs(tx - cx0) <= rad and abs(ty - cy0) <= rad:
        print('  rec', r['Index'], r['EntityName'], (tx, ty), 'H', r['Height'])
