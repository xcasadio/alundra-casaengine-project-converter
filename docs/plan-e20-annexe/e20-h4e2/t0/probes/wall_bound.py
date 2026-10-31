"""wall_bound.py - E20.h4e2 T0 P17 information: the bounded comparison of D-H4E2-11 as the plan writes it for (w4): the position Y of the DLL target within 8 raw units plus the sum of the key's Y pushes since the contact (the contact = the tick the key X first equals its final X, 36). usage: python -B wall_bound.py PROBE_OUT_DIR KEY_DIR"""
import json, os, sys
OUT, KEYS = sys.argv[1], sys.argv[2]
for n in ('wind2_wall_col5_block_fix_pf', 'wind2_wall_col5_enemylike_fix_pf', 'wind2_step_col5_fix_pf', 'wind2_wall_col5_block_dec_pf', 'wind2_wall_col5_enemylike_dec_pf', 'wind2_step_col5_dec_pf'):
    K = json.load(open(os.path.join(KEYS, n + '.json')))
    R = [json.loads(l) for l in open(os.path.join(OUT, 'all__' + n + '.rows.jsonl')) if l.strip()]
    contact = 36
    cum = 0
    worst = None
    bad = []
    xs_ok = True
    for t in range(contact, 263):
        kr = K['rows'][t - 1]
        for s, v in kr['push'].items():
            cum += abs(v[1])
        ke = [e for e in kr['ents'].values() if e['type'] != 24][0]
        de = [e for e in R[t - 1]['ents'] if e[2] != 24][0]
        if de[4] != ke['x']:
            xs_ok = False
        d = abs(de[5] - ke['y'])
        if d > 8 + cum:
            bad.append((t, d, 8 + cum))
        worst = max(worst or 0, d - cum)
    print('%-36s X equals the key from the contact: %s ; Y within 8 + sum of the key Y pushes since 36: %s (violations %d, first %s) ; max (|dY| - sum) %d raw units' % (n, xs_ok, not bad, len(bad), bad[:1], worst))
