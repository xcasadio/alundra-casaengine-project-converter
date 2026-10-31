"""mk_tsv_variant.py - writes r2-main/m10_reload_nopick_tsv.py: a copy of m10_reload_nopick.py that also writes the per-tick table of phase 2 (same columns as m10_dep.py's tsv)."""
src = open('r2-main/m10_reload_nopick.py', encoding='utf-8').read()
marker = "print('uninitialised reads: %d' % len(m.uninit_reads))"
extra = marker + '''
if len(sys.argv) > 4:
    cols = ['t', 'K', 'hx', 'hy', 'hz', 'hp', 'hanim', 'htarg', 'money', 'bst', 'bx', 'by', 'bz', 'res', 'bpc', 'ops', 'cst', 'cx', 'cy', 'cz', 'cgr', 'cdir', 'sway']
    with open(sys.argv[4], 'w', newline='\\n') as f:
        f.write('# phase 2 of m10_reload_nopick.py %s, hero (%d, 440) right, K=%s\\n' % (MODE, HX, S2['K']))
        f.write('\\t'.join(cols) + '\\n')
        for r in rows2:
            def fm(v):
                if v is None:
                    return '-'
                if isinstance(v, float):
                    return '%.2f' % v
                if isinstance(v, list):
                    return ','.join('%02X' % o for o in v if o != 0x00 and o != 0x37) or '.'
                return str(v)
            f.write('\\t'.join(fm(r[c]) for c in cols) + '\\n')
'''
assert marker in src
out = src.replace(marker, extra).replace('usage (from r2-m10/bench): python -B <this> MODE [HX]', 'usage: python -B <this> BENCH MODE [HX [PHASE2_TSV]]')
open('r2-main/m10_reload_nopick_tsv.py', 'w', encoding='utf-8').write(out)
