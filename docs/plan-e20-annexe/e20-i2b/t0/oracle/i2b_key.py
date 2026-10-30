"""i2b_key.py - E20.i2b T0 (c): the key of (w1b), on the oracle of E20.g (gl.py, the REAL MovePlayer / lift / throw / forces pass of ALUN_CD.EXE, France, on a synthetic flat field).

One harness write more than the scenarios of E20.g: the header of the map of the montage carries the three words of the map 159
(docs/plan-e20-annexe/e20-i2-disc/reading/out_census_belts.txt:46: Gravity 3, ZViscosity 256, SlideEffectId 1):
    [0x800E4334] = the header (world.MAPHDR);  +4 u16 = Gravity (lhu 4($a0) at 0x8003690C, 0x80036B24);  +6 u16 = ZViscosity (lhu 6($a0) at 0x8003691C, 0x80036B34);
    +8 s8 = SlideEffectId (lb 8($v0) at 0x80036744, the one reader).
The reference runs ('ref') keep the header words of E20.g (128, 4096, 0): they are the same scenes with no shift.

Scenes (the tick numbers are those of g4_throw.py 'still'):
  c1  Alundra walks east: hero at (100, 100) px, Right held 30 ticks, then released 10 ticks.
  c2  the crate of the oracle of g (map 392, sprite 36) in the hands of Alundra as in g4-throw-still: hero (100, 100), crate (130, 100), Right 10 ticks, Right+Square at tick 11 (the lift),
      then nothing held; Square at tick T = 60 (no direction held): the throw.
Per tick (columns of the key): the adjusted force +0xDC / +0xE0 and the displacement X / Y since the start, in raw 16.16 units.
  c1: the hero, ticks 1..40, start = the position before tick 1.
  c2: the crate, ticks T..E, start = the position at the END of tick T (the last tick in the hands); E = min(the tick before the landing, T + 64).
Usage: python -B -I i2b_key.py   (rerun from a COPY of this folder, never in place; writes out/)
"""
import os
import sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(HERE, 'oracle'))
import gl
import world as W
from machine import M32, s32

OUT = os.path.join(HERE, 'out')
T_THROW = 60
EXTRA = [('adjx', 0xDC), ('adjy', 0xE0), ('fx', 0xC4), ('fy', 0xC8), ('pushx', 0xCC), ('pushy', 0xD0), ('px', 0x114), ('py', 0x118), ('pz', 0x11C),
         ('lo_x', 0x108), ('lo_y', 0x10C), ('hi_x', 0xFC), ('hi_y', 0x100), ('clamp', 0x13C), ('vram', 0x180), ('idx', 0x188), ('floor', 0x134), ('terr', 0x138),
         ('xcoll', 0x130), ('status', 0x10), ('carrier', 0x28)]
HEADERS = {'159': (3, 256, 1), 'ref': (128, 4096, 0)}


def setup_header(m, name):
    g, v, sh = HEADERS[name]
    m.poke16(W.MAPHDR + 4, g)
    m.poke16(W.MAPHDR + 6, v)
    m.poke8(W.MAPHDR + 8, sh)
    # read back through the pointer the binary uses
    hdr = m.peek(0x800E4334)
    return hdr, m.peek(hdr + 4) & 0xFFFF, m.peek(hdr + 6) & 0xFFFF, m.peeks(hdr + 8) & 0xFF


def snap(m, slot):
    e = W.ent(slot)
    return {n: m.peeks(e + o) for n, o in EXTRA}


def post(m, t, r):
    r['x'] = {'hero': snap(m, 0)}
    for s in r['c']:
        r['x'][s] = snap(m, s)


def cells_dump(m):
    lines = []
    for row in range(60):
        cs = []
        for col in range(52):
            a = W.TILES + 0x604 + row * W.ROW + col * 8
            wk_gp = m.peek16(a) if hasattr(m, 'peek16') else (m.peek(a) & 0xFFFF)
            sl = m.peek(a + 2) & 0xFF
            hb = m.peek(a + 3) & 0xFF
            cs.append('%02X%02X%02X%02X' % (wk_gp & 0xFF, (wk_gp >> 8) & 0xFF, sl, hb))
        lines.append('row %02d ' % row + ' '.join(cs))
    return lines


def disp(rows, who, key, first, last, start):
    out = []
    for r in rows:
        if first <= r['tick'] <= last:
            d = r['x'][who]
            out.append((r['tick'], d['adjx'], d['adjy'], d['px'] - start[0], d['py'] - start[1]))
    return out


def run_c1(header):
    m = gl.world(hero_px=(100, 100))
    hw = setup_header(m, header)
    seq = [(30, gl.RIGHT), (10, 0)]
    pads, n = gl.pad_script(seq)
    start = (100 * 65536, 100 * 65536)
    rows = gl.run(m, n, pads, crates=[], post=post)
    return m, rows, start, hw


def run_c2(header):
    m = gl.world(hero_px=(100, 100))
    hw = setup_header(m, header)
    c = gl.add_crate(m, 130, 100)
    seq = [(10, gl.RIGHT), (1, gl.RIGHT | gl.SQUARE), (T_THROW - 11, 0), (1, gl.SQUARE), (110, 0)]
    pads, n = gl.pad_script(seq)
    rows = gl.run(m, n, pads, crates=[c], post=post)
    return m, c, rows, hw


def fmt_header(hw, name):
    return 'header %s: [0x800E4334]=0x%08X gravity=%d zviscosity=%d slide_effect_id=%d' % (name, hw[0], hw[1], hw[2], hw[3] if hw[3] < 128 else hw[3] - 256)


def fmt_ctx(r, who, base):
    d = r['x'][who]
    return ('t%03d %s status=%d carrier=%X F=(%d,%d) push=(%d,%d) idx188=%X vram180=%X floor=%d terr=%d xcoll=%X clamp13C=%d pos=(%d,%d,%d) '
            'bounds_x=[%d,%d] bounds_y=[%d,%d]' % (r['tick'], who, d['status'], d['carrier'] & M32, d['fx'], d['fy'], d['pushx'], d['pushy'], d['idx'] & M32, d['vram'] & M32,
                                                   d['floor'], d['terr'], d['xcoll'] & M32, d['clamp'], d['px'], d['py'], d['pz'], d['lo_x'], d['hi_x'], d['lo_y'], d['hi_y']))


def main():
    os.makedirs(OUT, exist_ok=True)
    summary = []
    for header in ('159', 'ref'):
        # ---- c1 ----
        m, rows, start, hw = run_c1(header)
        key = disp(rows, 'hero', 'c1', 1, 40, start)
        with open(os.path.join(OUT, 'key_c1_%s.txt' % header), 'w', newline='\n') as f:
            f.write('# E20.i2b T0 (c) key c1 (%s): hero walks east, Right held ticks 1..30 then released; columns: tick adjX(+0xDC) adjY(+0xE0) dX dY (raw 16.16 since the start)\n' % header)
            f.write('# ' + fmt_header(hw, header) + '\n')
            for t in key:
                f.write('%d %d %d %d %d\n' % t)
        with open(os.path.join(OUT, 'ctx_c1_%s.txt' % header), 'w', newline='\n') as f:
            f.write('# context of the oracle side, c1 (%s)\n' % header)
            for r in rows:
                f.write(fmt_ctx(r, 'hero', start) + '\n')
        if header == '159':
            with open(os.path.join(OUT, 'field_key.txt'), 'w', newline='\n') as f:
                f.write('# the synthetic field of the key, read back from the RAM of the machine (cells at 0x801D1000 + 0x604 + row*416 + col*8): 60 rows x 52 columns;\n')
                f.write('# a cell is 4 bytes in hex: walkability, ground property, slope byte, height byte (world.py build_world)\n')
                f.write('\n'.join(cells_dump(m)) + '\n')
        summary.append('c1 %s: %d rows' % (header, len(key)))

        # ---- c2 ----
        m, c, rows, hw = run_c2(header)
        # landing: the first tick after the throw with ground == 1 and carrier == 0 (g4_throw.py throw_stats)
        land = None
        for r in rows:
            if r['tick'] >= T_THROW + 1 and r['c'][c]['ground'] == 1 and r['c'][c]['carrier28'] == 0:
                land = r['tick']
                break
        end = T_THROW + 64 if land is None else min(land - 1, T_THROW + 64)
        by_tick = {r['tick']: r for r in rows}
        p = by_tick[T_THROW]['x'][c]
        start = (p['px'], p['py'])
        key = disp(rows, c, 'c2', T_THROW, end, start)
        with open(os.path.join(OUT, 'key_c2_%s.txt' % header), 'w', newline='\n') as f:
            f.write('# E20.i2b T0 (c) key c2 (%s): the crate of the oracle of g thrown by Square at tick %d without a direction; columns: tick adjX(+0xDC) adjY(+0xE0) dX dY (raw 16.16 since the end of tick %d)\n' % (header, T_THROW, T_THROW))
            f.write('# ' + fmt_header(hw, header) + '\n')
            f.write('# landing tick (ground==1 and carrier==0 after the throw): %s ; last compared tick E = %d\n' % (land, end))
            for t in key:
                f.write('%d %d %d %d %d\n' % t)
        with open(os.path.join(OUT, 'ctx_c2_%s.txt' % header), 'w', newline='\n') as f:
            f.write('# context of the oracle side, c2 (%s): the crate then the hero, ticks %d..%d\n' % (header, T_THROW, end))
            for r in rows:
                if T_THROW <= r['tick'] <= end:
                    f.write(fmt_ctx(r, c, start) + '\n')
                    f.write(fmt_ctx(r, 'hero', start) + '\n')
        summary.append('c2 %s: crate %d..%d (landing %s), crate at the throw tick (%d,%d)' % (header, T_THROW, end, land, start[0], start[1]))
    print('\n'.join(summary))
    import glob, hashlib
    lines = []
    for f in sorted(glob.glob(os.path.join(OUT, '*.txt'))):
        b = os.path.basename(f)
        if b.startswith('manifest'):
            continue
        lines.append('%s  %s' % (hashlib.sha1(open(f, 'rb').read()).hexdigest(), b))
    open(os.path.join(OUT, 'manifest_key.txt'), 'w', newline='\n').write('\n'.join(lines) + '\n')


if __name__ == '__main__':
    main()
