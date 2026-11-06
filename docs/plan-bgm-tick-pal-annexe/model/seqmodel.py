"""Read-only independent timing model of the libsnd sequencer as ported in SoundManager.cs
(FUN_8008bcc4 tick, FUN_8008bdd0 events, FUN_8008d8d0 delta x10, open-time rounded bpm, meta Q truncated bpm,
CC 99/98/6 loop semantics as in docs/plan-e19-loop-annexe/disc/loopmodel.py).
Parameter R = DAT_801F6CE0 = interrupts per second assumed by the tempo formula AND the tick rate.
Usage: python -I seqmodel.py R [idx ...]"""
import re, sys, struct, json

SOUNDBIN_CS = "D:/development/repo/alundra-casaengine-project-converter/alundra-datas-analyser/AlundraTools/AlundraEngine/Sound/SoundBin.cs"
SOUND_BIN = "D:/development/repo/Alundra Remake/Alundra (France)/Alundra (France)_extracted/DATA/SOUND.BIN"
LOOPS_TSV = "D:/development/repo/alundra-casaengine-project-converter/docs/plan-e19-loop-annexe/disc/loops.tsv"

src = open(SOUNDBIN_CS, encoding="utf-8").read().splitlines()
start = None
offs = []
for i, line in enumerate(src):
    if "MusicSeqVabOffsets = new int[]" in line:
        start = i
        continue
    if start is not None:
        if "};" in line:
            break
        m = re.search(r"0x([0-9a-fA-F]+)", line)
        if m:
            offs.append(int(m.group(1), 16))
snd = open(SOUND_BIN, "rb").read()


class Seq:
    def __init__(self, data, R):
        self.d = data
        self.R = R
        assert data[0:4] == b"pQES", data[0:4]
        self.res = (data[8] << 8) | data[9]
        tv = (data[10] << 16) | (data[11] << 8) | data[12]
        bpm = 60000000 // tv
        if 60000000 % tv > (tv >> 1):
            bpm += 1
        self.bpm = bpm
        self.pos = 15
        self.status = 0
        self.ch = 0
        self.alive = True
        self.slow_seen = False
        self.Delay = self.delta()
        self.set_tempo(self.res * bpm)
        self.T0 = self.T
        self.loops = 0
        self.f10 = 0
        self.f27 = 0
        self.loop_pos = None
        self.jumps = []
        self.ls_frame = None
        self.ended = None
        self.frame = 0
        self.tempo_changes = []
        self.events = []  # (frame, pos)
        self.first_note = None  # tick of the first note-on with a non-zero velocity (T0.2)

    def set_tempo(self, P):
        R = self.R
        if 10 * P < 60 * R:
            self.slow_seen = True
            self.PreDelay = (600 * R) // P
            self.T = self.PreDelay
        else:
            self.PreDelay = -1
            q, r = divmod(10 * P, 60 * R)
            self.T = q + (1 if r > 30 * R else 0)

    def delta(self):
        d = self.d
        b = d[self.pos]; self.pos += 1
        v = b
        if v == 0:
            return 0
        if b & 0x80:
            v &= 0x7F
            while True:
                b = d[self.pos]; self.pos += 1
                v = v * 0x80 + (b & 0x7F)
                if not (b & 0x80):
                    break
        return v * 10

    def jump(self):
        self.jumps.append(self.frame)
        self.pos = self.loop_pos

    def event(self):
        d = self.d
        start = self.pos
        self.events.append((self.frame, start))
        if self.loop_pos is not None and start == self.loop_pos and self.ls_frame is None:
            self.ls_frame = self.frame
        ins = d[self.pos]; self.pos += 1
        if ins & 0x80:
            st = ins & 0xF0
            self.ch = ins & 0x0F
            self.status = st
            if st == 0xF0:
                self.status = 0xFF
                mt = d[self.pos]; self.pos += 1
                return self.meta(mt)
        else:
            st = self.status
            if st == 0xFF:
                return self.meta(ins)
            if st not in (0x90, 0xB0, 0xC0, 0xE0):
                raise RuntimeError("running status %x at %x" % (st, start))
            self.pos -= 1
        if st == 0x90 or st == 0xE0:
            if st == 0x90 and self.first_note is None and d[self.pos + 1] > 0:
                self.first_note = self.frame
            self.pos += 2
            self.Delay = self.delta()
            return
        if st == 0xC0:
            self.pos += 1
            self.Delay = self.delta()
            return
        if st == 0xB0:
            ctl, val = d[self.pos], d[self.pos + 1]
            self.pos += 2
            if ctl == 0x63 and val == 0x14:
                self.f27 = 1
                self.Delay = self.delta()
                self.loop_pos = self.pos
                return
            if ctl == 0x63 and val == 0x1E:
                if self.loops == 0:
                    self.f10 = 0
                    self.Delay = self.delta()
                    return
                if self.loops < 0x7F:
                    self.loops -= 1
                    self.Delay = self.delta()
                    if self.loops == 0:
                        self.f10 = 0
                    else:
                        self.jump()
                    return
                self.delta()
                self.Delay = 0
                self.jump()
                return
            if ctl in (0x62, 0x06) and self.f27 == 1 and self.f10 == 0:
                self.loops = val
                self.f10 = 1
            self.Delay = self.delta()
            return
        raise RuntimeError("status %x at %x" % (st, start))

    def meta(self, mt):
        d = self.d
        if mt == 0x51:
            tv = (d[self.pos] << 16) | (d[self.pos + 1] << 8) | d[self.pos + 2]
            self.pos += 3
            bpm = 60000000 // tv
            self.set_tempo(self.res * bpm)
            self.tempo_changes.append((self.frame, bpm, self.T))
            self.Delay = self.delta()
            return
        if mt == 0x2F:
            # PlaySeq(seq,1,1): l_count 1, TimesPlayed 0 -> 1, not < 1 -> stop
            self.alive = False
            self.ended = self.frame
            self.Delay = self.T
            return
        raise RuntimeError("meta %x" % mt)

    def advance(self):
        tempo = self.T
        delay = self.Delay
        reduced = delay - tempo
        if reduced < 1:
            while True:
                if tempo < delay:
                    return
                self.event()
                while self.alive and self.Delay == 0:
                    self.event()
                if not self.alive:
                    return
                delay += self.Delay
                reduced = delay - self.T
                if not (delay < self.T):
                    break
        else:
            if self.PreDelay > 0:
                self.PreDelay -= 1
                return
            if self.PreDelay != 0:
                self.Delay = reduced
                return
            self.PreDelay = tempo
            reduced = self.Delay - 1
        self.Delay = reduced


def simulate(n, R, iterations=2, max_frames=60 * 60 * 30):
    off = offs[n * 3]
    s = Seq(snd[off:off + 0x40000], R)
    for f in range(max_frames):
        s.frame = f
        s.advance()
        if len(s.jumps) >= iterations or not s.alive:
            break
    return s


def load_tsv():
    rows = {}
    lines = open(LOOPS_TSV, encoding="utf-8").read().splitlines()
    hdr = lines[0].split("\t")
    for ln in lines[1:]:
        c = ln.split("\t")
        r = dict(zip(hdr, c))
        rows[int(r["idx"])] = r
    return rows


if __name__ == "__main__":
    R = int(sys.argv[1])
    idxs = [int(a) for a in sys.argv[2:]] or list(range(1, 47))
    tsv = load_tsv()
    for n in idxs:
        s = simulate(n, R)
        out = {"idx": n, "res": s.res, "bpm0": s.bpm, "T0": s.T0, "slow": s.slow_seen,
               "LS": s.ls_frame, "J": s.jumps, "end": s.ended,
               "tempo_changes": len(s.tempo_changes),
               "Ts": sorted(set(t for _, _, t in s.tempo_changes) | {s.T0})[:8]}
        r = tsv.get(n)
        if r:
            out["tsv"] = [r["LS_frame"], r["J1_frame"], r["J2_frame"], r["end_frame"]]
        print(json.dumps(out))
