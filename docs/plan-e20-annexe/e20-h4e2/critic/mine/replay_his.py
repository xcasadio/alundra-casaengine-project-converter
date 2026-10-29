"""replay_his.py - MY models (myvec.py) against HIS vector files (sparse memory = his 'reads' over the EXE image)."""
import sys, os, json, struct
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import myvec as V
from myvec import *
import emu
VD = sys.argv[1]
base = emu.Emu()
IMG = bytes(base.ram)

def load(v):
    ram = bytearray(IMG)
    for a, n, val in v['reads']:
        o = a & 0x1FFFFFFF
        ram[o:o+n] = val.to_bytes(n, 'little')
    return ram

def hisfinal(ram, v):
    out = bytearray(ram)
    for a, n, val in v['writes']:
        o = a & 0x1FFFFFFF
        out[o:o+n] = val.to_bytes(n, 'little')
    return out

def norm(b):
    b[0x1FF000:0x1FFF00] = bytes(0xF00)
    return b

res = {}
# --- driver
d = json.load(open(os.path.join(VD, 'vec_wind2_driver_80036218.json')))
bad = 0; skipped = 0
for v in d['vectors']:
    if v['case'].get('inuse') not in (0, 50):
        # reachable only through the guard of ANOTHER item's pilot in the real game: the dispatcher runs the cancel of that item, not modelled here
        pre_item_guard_cancels = (v['case'].get('slope') == 4 or v['case'].get('anim') not in (0x32, 0x33))
        skipped += 1
        continue
    ram = load(v)
    P = V.Pre(ram); O = V.Out()
    spawn_ret = v.get('stub_spawn_ret', {}).get('24', 0)
    eff = (v.get('stub_effect_ret', []) + [0x801E8000] * 400) if True else []
    ret = V.driver_model(P, O, spawn_ret, eff)
    exp = V.apply(ram, O)
    his = hisfinal(ram, v)
    ok = bytes(norm(exp)) == bytes(norm(his)) and (ret & V.M32) == (v['ret'] & V.M32)
    if not ok:
        bad += 1
        if bad < 4: print('DRIVER diff', v['id'], v.get('case'), 'ret', ret, v['ret'])
res['driver'] = (len(d['vectors']), 'compared', len(d['vectors']) - skipped, 'bad', bad, 'skipped(other item)', skipped)
# --- cancel
d = json.load(open(os.path.join(VD, 'vec_cancel_wind2_80034EC4.json')))
bad = 0
for v in d['vectors']:
    ram = load(v)
    P = V.Pre(ram); O = V.Out()
    V.cancel_model(P, O, (v.get('stub_effect_ret', []) + [0x801E8000] * 400))
    exp = V.apply(ram, O)
    his = hisfinal(ram, v)
    jr = [tuple(j[2]) for j in v.get('journal', []) if j[1] == 'effect_3BDD8']
    ok = bytes(norm(exp)) == bytes(norm(his)) and [tuple(x) for x in O.effects] == jr
    if not ok:
        bad += 1
        if bad < 4: print('CANCEL diff', v['id'])
res['cancel'] = (len(d['vectors']), bad)
# --- c65
d = json.load(open(os.path.join(VD, 'vec_c65_8007AF20.json')))
bad = 0; noatk = 0; kinds = {}
for v in d['vectors']:
    ram = load(v)
    P = V.Pre(ram); O = V.Out()
    selfp = v['args'][0]
    if v.get('kind') == 'noattack' or v.get('noattack'):
        noatk += 1
    # the attack-record byte at [self+0x1C8] (the pointer may be 0 for 'noattack': the real code reads address 0)
    V.c65_model(P, O, selfp)
    exp = V.apply(ram, O)
    his = hisfinal(ram, v)
    # compare only the entity table words 0xCC/0xD0 written (the query's output arrays and stack are internal)
    def clip(b):
        b = norm(b); b[0xCC058:0xCC058 + 0x200] = bytes(0x200); return b
    ok = bytes(clip(exp)) == bytes(clip(his))
    kinds.setdefault(v.get('kind'), [0, 0]); kinds[v.get('kind')][0] += 1
    if not ok:
        bad += 1; kinds[v.get('kind')][1] += 1
        if bad < 4: print('C65 diff', v['id'], v.get('kind'), v.get('dx'), v.get('dy'))
res['c65'] = (len(d['vectors']), bad, kinds, noatk)
print(res)
