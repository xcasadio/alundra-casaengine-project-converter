"""Compare 60 Hz (rate 60, 735 samples/tick) with 50 Hz (rate 50, 882 samples/tick) renders of the timing model.
Read-only. Usage: python -I compare.py [idx ...]"""
import sys, json, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import seqmodel as sm

idxs = [int(a) for a in sys.argv[1:]] or list(range(1, 47))
worst = []
for n in idxs:
    a = sm.simulate(n, 60)
    b = sm.simulate(n, 50)
    ea, eb = a.events, b.events
    m = min(len(ea), len(eb))
    same_order = all(ea[i][1] == eb[i][1] for i in range(m))
    # ideal time of each event in seconds: from MIDI delta accumulation (independent of R)
    shifts = []
    for i in range(m):
        ta = ea[i][0] / 60.0
        tb = eb[i][0] / 50.0
        shifts.append((tb - ta) * 1000.0)
    mx = max(shifts, key=abs) if shifts else 0.0
    # drift over the whole run: compare last common event
    row = {"idx": n, "same_event_order": same_order, "n_events": m,
           "T60": a.T0, "T50": b.T0,
           "speed_ratio_50_over_60_initial": round((b.T0 * 50) / (a.T0 * 60), 6),
           "max_abs_event_shift_ms": round(mx, 1),
           "mean_shift_ms": round(sum(shifts) / len(shifts), 2) if shifts else None}
    if a.jumps and b.jumps:
        J1a, J2a = a.jumps[0], a.jumps[1]
        J1b, J2b = b.jumps[0], b.jumps[1]
        row.update({
            "J1_60": J1a, "J2_60": J2a, "J1_50": J1b, "J2_50": J2b,
            "LS_60": a.ls_frame, "LS_50": b.ls_frame,
            "J1s_60": round(J1a / 60, 4), "J1s_50": round(J1b / 50, 4),
            "J2s_60": round(J2a / 60, 4), "J2s_50": round(J2b / 50, 4),
            "J1_sample_60": J1a * 735, "J1_sample_50": J1b * 882,
            "J2_sample_60": J2a * 735, "J2_sample_50": J2b * 882,
            "loop_len_s_60": round((J2a - J1a) / 60, 4), "loop_len_s_50": round((J2b - J1b) / 50, 4),
            "dJ1_ms": round((J1b / 50 - J1a / 60) * 1000, 1), "dJ2_ms": round((J2b / 50 - J2a / 60) * 1000, 1),
        })
    elif a.ended is not None:
        row.update({"end_60": a.ended, "end_50": b.ended, "end_s_60": round(a.ended / 60, 4),
                    "end_s_50": round(b.ended / 50, 4) if b.ended is not None else None,
                    "dEnd_ms": round((b.ended / 50 - a.ended / 60) * 1000, 1) if b.ended is not None else None})
    print(json.dumps(row))
    worst.append((abs(mx), n))
worst.sort(reverse=True)
print("WORST", worst[:8])
