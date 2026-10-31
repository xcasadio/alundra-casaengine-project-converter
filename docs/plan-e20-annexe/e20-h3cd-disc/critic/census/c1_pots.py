"""Critic census: independent of the reader's. For every exported map, (1) which sprite ids carry ProgramLoad==20 or ProgramTick==74 in the sprite-record header,
(2) which entity records use sprite id 153, (3) which records have an effective program A/C (record override or header) of 20 / 74. Read-only."""
import json, glob, os, re, sys, collections
sys.stdout.reconfigure(encoding='utf-8')
ROOT = 'D:/development/repo/alundra-casaengine-project-converter/data-extracted/data'
RX = re.compile(r'map_(\d+)\.json$')
files = sorted([f for f in glob.glob(ROOT + '/map_*.json') if RX.search(f.replace('\\', '/'))], key=lambda f: int(RX.search(f.replace('\\', '/')).group(1)))
hdr_users = collections.defaultdict(set)   # (A,C) -> sprite ids
pot_records = []
eff = []
nmaps = 0
for f in files:
    mid = int(re.search(r'map_(\d+)\.json', f).group(1))
    try:
        d = json.load(open(f, encoding='utf-8'))
    except Exception as e:
        print('skip', mid, e); continue
    nmaps += 1
    si = d['SpriteInfo']
    recs = {}
    for i, r in enumerate(si.get('SpriteRecords') or []):
        if r is None: continue
        h = r['Header']
        recs[i] = h
        if h['ProgramLoad'] == 20 or h['ProgramTick'] == 74:
            hdr_users[(h['ProgramLoad'], h['ProgramTick'], h['Sector5Id'], h['SizeX'], h['SizeY'], h['SizeZ'], h['OffsetZ'], h['MoreFlags'], h['CanPickup'])].add(mid)
    for ei, e in enumerate(si['Entities']['Entities']):
        if e is None: continue
        sti = e['SpriteTableIndex']
        h = recs.get(sti)
        if h is None: continue
        a = e['EventCodesA_LoadIndex'] or 0
        c = e['EventCodesC_TickIndex'] or 0
        # effective: the header program is a native code; the record's override is an index into the map's event-code table (event programs), not a native code
        if sti == 153 or h['ProgramLoad'] == 20 or h['ProgramTick'] == 74:
            pot_records.append((mid, ei, sti, h['Sector5Id'], h['ProgramLoad'], h['ProgramTick'], a, c, e['EventCodesB_MapIndex'], e['EventCodesD_TouchIndex'], e['EventCodesE_DeactivateIndex'], e['EventCodesF_InteractIndex'], e['SpriteDirection'], e['XPos'], e['YPos'], e['Height'], e['IsEnabled'], e['Contents']))
print('maps', nmaps)
print('header users (A,C,Sector5Id,SizeXYZ,OffsetZ,MoreFlags,CanPickup) -> maps:')
for k, v in sorted(hdr_users.items()):
    print(k, sorted(v))
print('records using sprite 153 or A20/C74 header:', len(pot_records))
by = collections.Counter(r[0] for r in pot_records)
print('per map', dict(by))
for r in pot_records: print(r)
