"""d_census.py - E20.i2b T0 (d): the census of the property SlideEffectId in every exported tile map (alundra-project/Maps/**/tilemap/*.tileMap).  Read-only.  usage: python -B -I d_census.py"""
import glob, json, os, re, collections
ROOT = 'D:/development/repo/alundra-casaengine-project-converter/alundra-project/Maps'
files = sorted(glob.glob(ROOT + '/**/*.tileMap', recursive=True))
vals = collections.Counter()
nonzero = []
missing = []
for f in files:
    text = open(f, encoding='utf-8-sig').read()
    m = re.search(r'"SlideEffectId"\s*:\s*"?(-?\d+)"?', text)
    g = re.search(r'"Gravity"\s*:\s*"?(-?\d+)"?', text)
    v = re.search(r'"ZViscosity"\s*:\s*"?(-?\d+)"?', text)
    if not m:
        missing.append(os.path.basename(f))
        continue
    vals[m.group(1)] += 1
    if m.group(1) != '0':
        nonzero.append((os.path.basename(f), m.group(1), g.group(1) if g else None, v.group(1) if v else None))
print('tile map files: %d' % len(files))
print('SlideEffectId values: %s' % dict(vals))
print('files without the property: %d %s' % (len(missing), missing[:5]))
print('SlideEffectId != 0:')
for n in nonzero:
    print('  %s SlideEffectId=%s Gravity=%s ZViscosity=%s' % n)
