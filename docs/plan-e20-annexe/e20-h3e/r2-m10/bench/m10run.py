"""m10run.py - h3e-r2-m10: the per-tick runner of the integrated world (see m10lib.py for what is real and what the harness writes) and the generic summary of a run.

class Run: builds the world (m10lib.build), instruments the handlers of the rock program, and `step(hold)` runs ONE FRAME (map-event pass 0x8003C67C, then the 8 tick passes) and returns the row of that tick.
A row holds, after the tick:  hero x y z, HP, current animation (+0x90), target animation (+0x88), money (lh STATS+8), count of the item 0x23, the bomb (status, x, y, z), the block (program counter offset in the map code,
Result word +0x260, z), the opcodes of the rock program that ran during the tick (owner = the block), the child (status, x, y, z, ground flag).
"""
import sys
from m10lib import *

WATCH_OPS = (0x00, 0x2B, 0x62, 0x95, 0x4B, 0x8E, 0x37, 0x8F, 0x8B, 0x5B, 0x5E, 0x8D, 0x59, 0x82)
HANDLER = {op: lib.u32(0x80098FAC + 4 * op) for op in WATCH_OPS}
HNAME = {v: k for k, v in HANDLER.items()}
EXTRA = {0x8003fea8: '82:Result=1', 0x8003feac: '82:Result=0'}            # the two stores of the Result word by the handler 0x8003FE7C (delay slot of the j / fall-through)


class Run:
    def __init__(self, hx, hy, hdir, flags=(), events=True, item=0x23, spawn_block=True, event_filter=None, weapon=1, md=None):
        self.md = md or MapData(10)
        self.hdir = hdir
        self.m, self.STATS, self.blk = build(self.md, hx, hy, hdir, flags_raised=flags, events=events, item=item, spawn_block=spawn_block, event_filter=event_filter, weapon=weapon)
        m = self.m
        self.events = events
        self.pad = W.Pad()
        self.t = 0
        self.oplog = []                          # (tick, op, a0, a1) of the watched handlers
        orig = m.exec1

        def wrapped(pc, w):
            if pc in HNAME:
                self.oplog.append((m.tick_no, HNAME[pc], m.r[4] & M32, m.r[5] & M32))
            elif pc in EXTRA:
                self.oplog.append((m.tick_no, EXTRA[pc], m.r[4] & M32, m.r[5] & M32))
            return orig(pc, w)
        m.exec1 = wrapped
        self.bomb = None
        self.child = None
        self.rows = []
        self.t3 = None

    # ---- reads -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    def money(self):
        return self.m.peek(self.STATS + 8) & 0xFFFF if self.m.peek(self.STATS + 8) & 0x8000 == 0 else (self.m.peek(self.STATS + 8) & 0xFFFF) - 0x10000

    def count(self, item):
        return s16(self.m.call(0x8004E428, item) & M32)

    def find_bomb(self):
        m = self.m
        if self.bomb is not None and m.peeks(self.bomb + 0x68) == 2:
            return self.bomb
        for i in range(1, 16):
            e = W.ent(i)
            if m.peeks(e + 0x68) == 2 and m.peeks(e + 0x10):
                self.bomb = e
                return e
        return None

    def find_child(self):
        m = self.m
        if self.child is not None:
            return self.child
        if not self.blk:
            return None
        for i in range(1, 24):
            e = W.ent(i)
            if e != self.blk and m.peeks(e + 0x10) and m.peek(e + 0x0C) == self.blk:
                self.child = e
                return e
        return None

    # ---- one frame ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    def step(self, hold):
        m = self.m
        self.t += 1
        t = self.t
        n0 = len(self.oplog)
        frame(m, self.pad, hold, t, run_events=self.events)
        ops = [op for (tt, op, a0, a1) in self.oplog[n0:] if isinstance(op, int) and self.blk and a1 == self.blk and tt == t]
        bomb = self.find_bomb()
        if bomb is not None and m.peeks(bomb + 0x10):
            bst = m.peeks(bomb + 0x10)
            bx, by_, bz = pos(m, bomb)
            bcar = 1 if m.peek(bomb + 0x28) else 0
            bta = m.peeks(bomb + 0x88)
        else:
            bst, bx, by_, bz, bcar, bta = 0, 0.0, 0.0, 0.0, 0, 0
        if bst == 3 and self.t3 is None:
            self.t3 = t
        child = self.find_child()
        cst = m.peeks(child + 0x10) if child else 0
        hx, hy, hz = pos(m, HERO)
        blk = self.blk
        row = dict(t=t, K=(t - self.t3) if self.t3 else None, hx=hx, hy=hy, hz=hz, hp=m.peeks(HERO + 0x14), hanim=m.peeks(HERO + 0x90), htarg=m.peeks(HERO + 0x88), money=self.money(),
                   bst=bst, bx=bx, by=by_, bz=bz, bcar=bcar, bta=bta,
                   bpc=(m.peek(blk + 0x238) - CODE_ADDR) if (blk and m.peeks(blk + 0x10) and m.peek(blk + 0x238)) else 0, res=m.peeks(blk + 0x260) if (blk and m.peeks(blk + 0x10)) else 0,
                   bkz=pos(m, blk)[2] if blk else 0.0, ops=ops,
                   cst=cst, cx=pos(m, child)[0] if child and cst else None, cy=pos(m, child)[1] if child and cst else None, cz=pos(m, child)[2] if child and cst else None,
                   cgr=m.peeks(child + 0x144) if child and cst else None, cdir=m.peeks(child + 0x8C) if child and cst else None, sway=m.peek(0x800E4338), swayp=(m.peek(0x800E4338 + 0xC), m.peek(0x800E4338 + 0x10), m.peek(0x800E4338 + 4), m.peek(0x800E4338 + 8)), cslot=((child - HERO) // 0x294) if child else None)
        self.rows.append(row)
        return row


def s16(v):
    v &= 0xFFFF
    return v - 0x10000 if v & 0x8000 else v


def pad_hold(t, hdir, sq=50, circle=4, press=3, walks=(), extra=None):
    h = 0
    if t <= press:
        h |= G.HOLD[hdir]
    if t == circle:
        h |= G.CIRCLE
    if t == sq:
        h |= G.SQUARE
    for (t0, d, n) in walks:
        if t0 <= t < t0 + n:
            h |= G.HOLD[d]
    if extra:
        h |= extra(t)
    return h


def summarize(rows, hdir):
    """the events of a run, in ticks (absolute) and relative to K (the first tick with the bomb at status 3).  Every value is read from the rows."""
    S = {}
    K = None
    for r in rows:
        if r['bst'] == 3:
            K = r['t']
            break
    S['K'] = K
    first = lambda pred: next((r for r in rows if pred(r)), None)
    r = first(lambda r: r['bst'] == 1)
    S['bomb_born'] = r['t'] if r else None
    r = first(lambda r: r['bst'] == 2 and r['bcar'] == 0 and r['bta'] == 2)
    S['bomb_thrown'] = r['t'] if r else None
    if K:
        r = rows[K - 1]
        S['hero_at_K'] = (r['hx'], r['hy'], r['hz'])
        S['bomb_rest'] = (r['bx'], r['by'], r['bz'])
    r = first(lambda r: r['t'] >= 4 and r['bst'] != 0)
    S['hero_after_press'] = (rows[3]['hx'], rows[3]['hy']) if len(rows) > 3 else None
    r = first(lambda r: r['bst'] == 4)
    S['bomb_st4'] = r['t'] if r else None
    r = first(lambda r: K and r['t'] > K and r['bst'] == 0)
    S['bomb_free'] = r['t'] if r else None
    # the rock program
    r95 = first(lambda r: 0x95 in r['ops'] and r['res'] == 1)
    S['p95_one'] = r95['t'] if r95 else None
    S['op8E'] = next((r['t'] for r in rows if 0x8E in r['ops']), None)
    S['op8F'] = next((r['t'] for r in rows if 0x8F in r['ops']), None)
    S['op8B'] = next((r['t'] for r in rows if 0x8B in r['ops']), None)
    S['op5B'] = next((r['t'] for r in rows if 0x5B in r['ops']), None)
    S['op5E'] = next((r['t'] for r in rows if 0x5E in r['ops']), None)
    S['op59'] = next((r['t'] for r in rows if 0x59 in r['ops']), None)
    S['sway_on'] = next((r['t'] for r in rows if r['sway'] == 1), None)
    S['sway_off'] = next((r['t'] for r in rows if S['sway_on'] and r['t'] > S['sway_on'] and r['sway'] == 0), None)
    S['sway_params'] = next((r['swayp'] for r in rows if r['sway'] == 1), None)
    S['child_born'] = next((r['t'] for r in rows if r['cst']), None)
    # the first tick where the program reads 8D with Result 1 is the tick of 0x59 (same call)
    S['pass8D'] = S['op59']
    # child landing: first tick with the ground flag after the birth ; pickup: first tick with the money up or the child status leaving 2
    rb = S['child_born']
    land = None
    if rb:
        for r in rows:
            if r['t'] > rb and r['cst'] and r['cgr'] == 1:
                land = r
                break
    S['child_landed'] = (land['t'], land['cx'], land['cy'], land['cz']) if land else None
    money0 = rows[0]['money']
    rm = first(lambda r: r['money'] != money0)
    S['money_up'] = (rm['t'], money0, rm['money']) if rm else None
    if rb:
        rp = first(lambda r: r['t'] > rb and r['cst'] != 2 and r['cst'] != 1)
        S['child_leaves_status2'] = (rp['t'], rp['cst']) if rp else None
        # the child position the tick before the pickup
        if rm:
            prev = rows[rm['t'] - 2]
            S['child_at_pickup_prev'] = (prev['cx'], prev['cy'], prev['cz'], prev['cgr'])
        S['child_free'] = next((r['t'] for r in rows if r['t'] > rb and r['cst'] == 0), None)
    # hero hp changes
    hp = rows[0]['hp']
    hurts = []
    for r in rows:
        if r['hp'] != hp:
            hurts.append((r['t'], hp, r['hp'], r['hanim'], r['htarg'], r['hx'], r['hy']))
            hp = r['hp']
    S['hurts'] = hurts
    return S


def fmt_rel(t, K):
    return 'K%+d' % (t - K) if (t is not None and K) else '-'
