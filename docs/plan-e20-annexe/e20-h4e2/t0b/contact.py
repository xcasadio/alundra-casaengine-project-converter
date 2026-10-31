"""contact.py - E20.h4e2 plan revision 1.3 (D-H4E2-12): the contact tick of each key, derived from the key alone, and what the rows of the T0 bench do around it.

tk(slot) = the first line where, in the key, a pulled target with status 2 realises another step than (finx, finy) of that line; tc = the smallest tk of the key.
tkD(slot), tcD = the same on the DLL rows of T0 (`K_all` of probes/H4e2T0ProbeTests.cs.txt, the all__<key>.* files, not filed: rerun the probe with H4E2_OUT).
Classes: E = every compared column equal to the last line; B = from tc on, positions, final forces, ForceAdjusted and push values may differ and the bound of D-H4E2-11 holds per axis
(8 raw units plus the sum of the key's |push| on that target and axis from tc on); R = the bound does not hold.
usage: python -B contact.py KEY_DIR ROWS_DIR"""
import json
import os
import sys

KEYS, OUT = sys.argv[1], sys.argv[2]
F = dict(slot=0, status=1, type=2, flags=3, x=4, y=5, z=6, fx=7, fy=8, fz=9, finx=10, finy=11, finz=12, adjx=13, adjy=14, prevx=15, prevy=16, adjusted=17, ground=18, c1cc=19, c1d0=20, attr=21, power=22, hb=26)


def tks_key(K):
    res, prev = {}, {}
    for r in K["rows"]:
        for s, e in r["ents"].items():
            s = int(s)
            if e["type"] == 24:
                continue
            if s in prev and s not in res and e["status"] == 2 and (e["x"] - prev[s][0], e["y"] - prev[s][1]) != (e["finx"], e["finy"]):
                res[s] = r["t"]
            prev[s] = (e["x"], e["y"])
    return res


def tks_dll(R):
    res, prev = {}, {}
    for r in R:
        for e in r["ents"]:
            s = e[0]
            if e[F["type"]] == 24:
                continue
            if s in prev and s not in res and e[F["status"]] == 2 and (e[F["x"]] - prev[s][0], e[F["y"]] - prev[s][1]) != (e[F["finx"]], e[F["finy"]]):
                res[s] = r["t"]
            prev[s] = (e[F["x"]], e[F["y"]])
    return res


def lines(p):
    return [l.split(",") for l in open(p).read().split("\n") if l.strip()]


classes = {"E": [], "B": [], "R": []}
family_keys = {}
for f in sorted(os.listdir(KEYS)):
    if not f.endswith(".json"):
        continue
    n = f[:-5]
    K = json.load(open(os.path.join(KEYS, f)))
    R = [json.loads(l) for l in open(os.path.join(OUT, "all__" + n + ".rows.jsonl")) if l.strip()]
    tk, tkD = tks_key(K), tks_dll(R)
    tc = min(tk.values()) if tk else None
    tcD = min(tkD.values()) if tkD else None
    first = {}
    for t in range(1, len(K["rows"]) + 1):
        kr, dr = K["rows"][t - 1], R[t - 1]
        kh, ki = kr["hero"], kr["item"]
        dh = dr["hero"]
        if (dh[0], dh[1], dh[2], dh[3] + 1, dh[5], dh[6], dh[7], dh[8]) != (kh["anim_t"], kh["x"], kh["y"], kh["z"], ki["inuse"], ki["phase"], ki["counter"], ki["mp"]):
            first.setdefault("hero/item", t)
        kents = {int(s): e for s, e in kr["ents"].items()}
        dents = {e[0]: e for e in dr["ents"]}
        if set(kents) != set(dents):
            first.setdefault("entity set", t)
        for s, ke in kents.items():
            de = dents.get(s)
            if de is None:
                continue
            tor = ke["type"] == 24
            for k, v in (("status", ke["status"]), ("x", ke["x"]), ("y", ke["y"]), ("z", ke["z"] - 1), ("fx", ke["fx"]), ("fy", ke["fy"]), ("flags", ke["flags"]), ("c1cc", ke["c1cc"]), ("c1d0", ke["c1d0"]), ("finx", ke["finx"]), ("finy", ke["finy"]), ("adjusted", ke["adj13c"]), ("ground", ke["ground"])):
                if de[F[k]] != v:
                    first.setdefault(("tornado." if tor else "target.") + k, t)
            if tor and list(de[F["hb"]:F["hb"] + 6]) != [ke["hb"][0], ke["hb"][1], ke["hb"][2] - 1] + ke["hb"][3:]:
                first.setdefault("tornado.hb", t)
    gen = lines(os.path.join(OUT, "all__" + n + ".gen.csv"))
    bad = [int(g[0]) for g in gen[:-1] if int(g[0]) < len(K["rows"]) and int(g[1]) != K["rows"][int(g[0])]["rng0"]]
    if bad:
        first["generator"] = bad[0]
    kh = [(r["t"], len(r["hits"])) for r in K["rows"] if r["hits"]]
    dh = [(r["t"], len(r["hits"])) for r in R if r["hits"]]
    if kh != dh:
        first["touches"] = next((kh[i][0] for i in range(min(len(kh), len(dh))) if kh[i] != dh[i]), None)
    kp = [(r["t"], int(s), v[0], v[1]) for r in K["rows"] for s, v in r["push"].items()]
    dp = [tuple(int(x) for x in l[:4]) for l in lines(os.path.join(OUT, "all__" + n + ".pushes.csv"))]
    if kp != dp:
        first["push values"] = next((kp[i][0] for i in range(min(len(kp), len(dp))) if kp[i] != dp[i]), None)
    if [p[:2] for p in kp] != [p[:2] for p in dp]:
        first["push (tick, slot)"] = next((kp[i][0] for i in range(min(len(kp), len(dp))) if kp[i][:2] != dp[i][:2]), None)
    if [p[0] for p in kp] != [p[0] for p in dp]:
        first["push ticks"] = next((kp[i][0] for i in range(min(len(kp), len(dp))) if kp[i][0] != dp[i][0]), None)
    viol = 0
    if tc is not None:
        sumx, sumy = {}, {}
        for t in range(tc, len(K["rows"]) + 1):
            kr = K["rows"][t - 1]
            dents = {e[0]: e for e in R[t - 1]["ents"]}
            for s, v in kr["push"].items():
                sumx[int(s)] = sumx.get(int(s), 0) + abs(v[0])
                sumy[int(s)] = sumy.get(int(s), 0) + abs(v[1])
            for s, ke in kr["ents"].items():
                s = int(s)
                de = dents.get(s)
                if ke["type"] != 24 and de is not None and (abs(de[F["x"]] - ke["x"]) > 8 + sumx.get(s, 0) or abs(de[F["y"]] - ke["y"]) > 8 + sumy.get(s, 0)):
                    viol += 1
    cls = "E" if not first else ("R" if viol else "B")
    classes[cls].append(n[6:])
    early = {k: v for k, v in first.items() if tc is None or (v is not None and v < tc)}
    print("%-34s %s tc %-4s tcD %-4s tk %-22s tkD %-30s violations %-4d diverging %s%s" % (n[6:], cls, tc, tcD, tk, tkD, viol, dict(sorted(first.items(), key=lambda kv: kv[1] or 0)), ("  BEFORE tc: %s" % early) if early else ""))
    for k in first:
        family_keys.setdefault(cls + " " + k, []).append(n[6:])
print()
for c in "EBR":
    print(c, len(classes[c]), classes[c])
print()
for k in sorted(family_keys):
    print(k, len(family_keys[k]))
print()
