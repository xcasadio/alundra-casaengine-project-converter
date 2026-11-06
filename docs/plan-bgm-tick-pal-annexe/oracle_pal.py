"""T0.2 of docs/plan-bgm-tick-pal.md: the predictive oracle of the music at rate 50 on the PAL tick grid.

1. Replays the timing model (model/seqmodel.py) at R = 60 against docs/plan-e19-loop-annexe/disc/loops.tsv
   (38 looping tracks: LS, J1, J2; 8 one-shot tracks: end) and its first-note tick against the 60 Hz table
   DriverFirstNoteFrames (43 tracks). Any mismatch stops the script (exit code 1).
2. Runs the model at R = 50 and writes oracle-pal.tsv next to this script: ticks (LS, J1, J2, end, first note)
   and samples on the grid start(n) = floor(n * 44100 / f), f = 49.761 Hz (decision D6, t0.1-pal-rate.md).

Usage: python -I oracle_pal.py
"""
import os
import sys
from fractions import Fraction

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "model"))
import seqmodel as sm  # noqa: E402

TICK_RATE = Fraction(49761, 1000)  # D6
TICK_RATE_TEXT = "49.761"
SAMPLE_RATE = 44100
TRACKS = range(1, 47)

# DriverFirstNoteFrames of alundra-casaengine-project-converter.Tests/BgmFreshSoundSystemTests.cs:34-41 at
# ff70ed80 (60 Hz ticks, plan section 1.2v of docs/plan-e19-opcodes.md, X2-1 T-B). Copied here because T2.2 moves
# that table to the PAL values.
FIRST_NOTE_60 = {
    1: 34, 2: 57, 3: 19, 4: 30, 5: 36, 6: 36, 7: 28, 8: 30, 9: 36, 10: 36,
    11: 53, 12: 63, 13: 63, 14: 43, 15: 36, 16: 31, 17: 42, 18: 36, 19: 20,
    20: 32, 21: 36, 22: 36, 23: 45, 24: 33, 25: 36, 26: 39, 27: 36, 28: 36,
    29: 34, 30: 36, 31: 36, 32: 84, 33: 32, 34: 36, 35: 36, 36: 26, 37: 18,
    38: 20, 39: 36, 40: 18, 41: 36, 42: 31, 43: 44,
}


def start(n):
    """First output sample of tick n (plan P1)."""
    return (n * SAMPLE_RATE * TICK_RATE.denominator) // TICK_RATE.numerator


def opt(v):
    return "" if v is None else str(v)


def check_60(tsv):
    loops = oneshots = notes_table = notes_tsv = 0
    errors = []
    for n in TRACKS:
        s = sm.simulate(n, 60)
        r = tsv[n]
        if len(s.jumps) >= 2:
            got = [s.ls_frame, s.jumps[0], s.jumps[1]]
            want = [int(r["LS_frame"]), int(r["J1_frame"]), int(r["J2_frame"])]
            if got == want:
                loops += 1
            else:
                errors.append("track %d loop %s != loops.tsv %s" % (n, got, want))
        else:
            if r["end_frame"] != "" and s.ended == int(r["end_frame"]):
                oneshots += 1
            else:
                errors.append("track %d end %s != loops.tsv %r" % (n, s.ended, r["end_frame"]))
        if n in FIRST_NOTE_60:
            if s.first_note == FIRST_NOTE_60[n]:
                notes_table += 1
            else:
                errors.append("track %d first note %s != DriverFirstNoteFrames %d" % (n, s.first_note, FIRST_NOTE_60[n]))
        if r.get("first_note_frame", "") != "":
            if s.first_note == int(r["first_note_frame"]):
                notes_tsv += 1
            else:
                errors.append("track %d first note %s != loops.tsv %s" % (n, s.first_note, r["first_note_frame"]))
    print("R=60: loops %d, one-shots %d (of 46); first note = DriverFirstNoteFrames %d/%d, = loops.tsv %d"
          % (loops, oneshots, notes_table, len(FIRST_NOTE_60), notes_tsv))
    for e in errors:
        print("MISMATCH", e)
    return not errors and loops + oneshots == 46 and notes_table == len(FIRST_NOTE_60)


def main():
    tsv = sm.load_tsv()
    if not check_60(tsv):
        sys.exit(1)

    header = ["SoundIndex", "Kind",
              "LS_60", "J1_60", "J2_60", "End_60", "FirstNote_60",
              "LS_50", "J1_50", "J2_50", "End_50", "FirstNote_50",
              "TickRate", "LoopStartFrame", "LoopStartSample", "Frames", "WavBytes", "LastTickSamples",
              "FirstNoteSample", "MinFramesOneShot"]
    rows = []
    for n in TRACKS:
        a = sm.simulate(n, 60)
        b = sm.simulate(n, 50)
        looping = len(b.jumps) >= 2
        if looping != (len(a.jumps) >= 2):
            print("MISMATCH track %d loops at one rate only" % n)
            sys.exit(1)
        row = {
            "SoundIndex": n, "Kind": "loop" if looping else "oneshot",
            "LS_60": opt(a.ls_frame if looping else None),
            "J1_60": opt(a.jumps[0] if looping else None), "J2_60": opt(a.jumps[1] if looping else None),
            "End_60": opt(None if looping else a.ended), "FirstNote_60": opt(a.first_note),
            "LS_50": opt(b.ls_frame if looping else None),
            "J1_50": opt(b.jumps[0] if looping else None), "J2_50": opt(b.jumps[1] if looping else None),
            "End_50": opt(None if looping else b.ended), "FirstNote_50": opt(b.first_note),
            "TickRate": TICK_RATE_TEXT,
            "FirstNoteSample": opt(None if b.first_note is None else start(b.first_note)),
        }
        if looping:
            j1, j2 = b.jumps[0], b.jumps[1]
            row.update({
                "LoopStartFrame": j1, "LoopStartSample": start(j1), "Frames": j2,
                "WavBytes": 44 + 4 * start(j2), "LastTickSamples": start(j2) - start(j2 - 1),
                "MinFramesOneShot": "",
            })
        else:
            row.update({
                "LoopStartFrame": "", "LoopStartSample": "", "Frames": "", "WavBytes": "", "LastTickSamples": "",
                "MinFramesOneShot": opt(None if b.ended is None else b.ended + 1),
            })
        rows.append(row)

    out = os.path.join(HERE, "oracle-pal.tsv")
    with open(out, "w", encoding="utf-8", newline="\n") as f:
        f.write("\t".join(header) + "\n")
        for r in rows:
            f.write("\t".join(str(r[h]) for h in header) + "\n")
    loops = sum(1 for r in rows if r["Kind"] == "loop")
    print("R=50: %d looping, %d one-shot; wrote %s" % (loops, len(rows) - loops, out))


if __name__ == "__main__":
    main()
