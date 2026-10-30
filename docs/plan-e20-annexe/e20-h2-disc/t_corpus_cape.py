"""Corpus census for the sand cape (#32 = 0x20) and the aqua cape (#40 = 0x28):
 - item ops 0x82/0x83/0x84 on items 32, 40
 - spawn ops 0x8A/0x8B whose record index is the pickup type of item 32 (type 62) or 40 (type 70)  [type = 30 + item per the critic, B.5]
 - hero animation ops (0x59, 0x5B, 0xB7, 0xB8 with search 129; 0x1A any) with animation 0x1F..0x25
 - chests / placed entities whose Contents is 32 or 40; sprite records of type 62/70
Read-only."""
import sys, os, json, collections
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import corpus

names = corpus.names()
item_ops = collections.defaultdict(list)
anim_ops = collections.defaultdict(list)
spawn_ops = collections.defaultdict(list)
total = 0
for mid, t, i, pc, op, ops in corpus.all_ops():
    total += 1
    if op in (0x82, 0x83, 0x84) and ops[0] in (32, 40):
        item_ops[(op, ops[0])].append((mid, t, i, pc, ops))
    if op in (0x8A, 0x8B) and ops[0] in (62, 70):
        spawn_ops[(op, ops[0])].append((mid, t, i, pc, ops))
    if op == 0x59 and ops[0] == 129 and 0x1F <= ops[1] <= 0x25:
        anim_ops[('59 set entity anim (hero)', ops[1])].append((mid, t, i, pc, ops))
    if op == 0x5B and ops[0] == 129 and 0x1F <= ops[1] <= 0x25:
        anim_ops[('5B turn+anim (hero)', ops[1])].append((mid, t, i, pc, ops))
    if op == 0xB7 and ops[0] == 129 and 0x1F <= ops[1] <= 0x25:
        anim_ops[('B7 check TargetAnimation (hero)', ops[1])].append((mid, t, i, pc, ops))
    if op == 0xB8 and ops[0] == 129 and 0x1F <= ops[1] <= 0x25:
        anim_ops[('B8 check CurrentAnimationId (hero)', ops[1])].append((mid, t, i, pc, ops))
    if op == 0x1A and 0x1F <= ops[0] <= 0x25:
        anim_ops[('1A set anim (logic entity)', ops[0])].append((mid, t, i, pc, ops))
print("ops decoded:", total)


def show(title, dct):
    print("==", title)
    if not dct:
        print("   (none)")
    for k in sorted(dct):
        sites = dct[k]
        maps = sorted({s[0] for s in sites})
        print("  ", k, "sites:", len(sites), "maps:", maps)
        for s in sites:
            print("       map %d %s[%d] pc=%d ops=%s" % (s[0], s[1], s[2], s[3], list(s[4])))


show("item ops on 32 / 40  (op, item)", item_ops)
show("spawn ops with record 62 / 70 (the pickup types of 32 / 40)", spawn_ops)
show("hero animation ops with 0x1F..0x25", anim_ops)
