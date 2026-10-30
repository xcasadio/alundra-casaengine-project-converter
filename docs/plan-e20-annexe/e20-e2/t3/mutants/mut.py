#!/usr/bin/env python3
"""E20.e2 T3 mutation runner. usage: mut.py ID [ID...]  (real mutation applied to the source, targeted Release suite, reverted, git diff checked)."""
import subprocess, sys, re, os, time

REPO = "D:/development/repo/alundra-casaengine-project-converter"
S = "C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad"
SK = S + "/e20e0a3b-exec/skipcopy.targets"
OUT = S + "/e2-t3/mut"
os.makedirs(OUT, exist_ok=True)

NE = "Alundra/Rendering/Effects/NativeEffects.cs"
PAE = "Alundra/Hero/PlayerAnimationEffects.cs"
HST = "Alundra/Hero/HeroStepTables.cs"
WP = "Alundra/Maps/WorldProxy.cs"

# id -> (description, [(file, old, new, expected_count)], named_killer)
M = {}
def m(i, desc, killer, *reps):
    M[i] = (desc, reps, killer)

m("M01", "run cadence mask & 3 -> & 7 on the ground", "(c1) RunDust_TheCadence, (w1) W1",
  (NE, "if ((frameCounter & t[26]) != 0)", "if ((frameCounter & (t[26] | 7)) != 0)", 1))
m("M02", "slide factor +32 -> run factor -128", "(c1) RunDust_TheCloudOrTheSplash (slide row)",
  (NE, "var m = state == 0x03 ? t[27] : t[28];", "var m = t[27];", 1))
m("M03", ">> 8 of the run forces omitted", "(c1) RunDust_TheCloudOrTheSplash",
  (NE, "slot.ForceX = (forceX * m) >> 8;", "slot.ForceX = (forceX * m);", 1),
  (NE, "slot.ForceY = (forceY * m) >> 8;", "slot.ForceY = (forceY * m);", 1))
m("M04", "base of FZ of the run omitted", "(c1) RunDust_TheCloudOrTheSplash",
  (NE, "slot.ForceZ = t[30] + Hi(r1, t[29] + 1);", "slot.ForceZ = Hi(r1, t[29] + 1);", 1))
m("M05", "water table never chosen", "(c1) RunDust/PrepareDust water rows, (m1) M1",
  (NE, "IsWaterSlope(slope) ? Alundra.Hero.HeroStepTables.WaterDust : Alundra.Hero.HeroStepTables.GroundDust", "Alundra.Hero.HeroStepTables.GroundDust", 1))
m("M06", "n = +0xB0 instead of +0xB0 - 1", "(c1) PrepareDust_TheGate",
  (NE, "var n = Math.Min(endCounter - 1, 3);", "var n = Math.Min(endCounter, 3);", 1))
m("M07", "two clouds of landing instead of three", "(c1) LandingDust, (w2) W2",
  (NE, "for (var i = 0; i < 3; i++)", "for (var i = 0; i < 2; i++)", 1))
m("M08", "landing draws without creation (draw before the creation)", "(c1) FullReservoir, TwoFreeSlots_TheLanding",
  (NE, """                var slot = reservoir.Create(false, dustEffect, 0, x, y, z);
                if (slot == null)
                {
                    continue;
                }

                var r1 = (uint)GameRandom.Next();
                var r2 = (uint)GameRandom.Next();
                slot.ForceX = Hi(r1, 0x30001) - 0x18000;""",
   """                var r1 = (uint)GameRandom.Next();
                var r2 = (uint)GameRandom.Next();
                var slot = reservoir.Create(false, dustEffect, 0, x, y, z);
                if (slot == null)
                {
                    continue;
                }

                slot.ForceX = Hi(r1, 0x30001) - 0x18000;""", 1))
m("M09", "full reservoir draws (run draws before the creation)", "(c1) FullReservoir, TwoFreeSlots_TheRun",
  (NE, """            var slot = reservoir.Create(false, IsWaterSlope(slope) ? SplashEffect : dustEffect, 0, x, y, z);
            if (slot == null)
            {
                return;
            }

            var m = state == 0x03 ? t[27] : t[28];
            var r1 = (uint)GameRandom.Next();""",
   """            var r1 = (uint)GameRandom.Next();
            var slot = reservoir.Create(false, IsWaterSlope(slope) ? SplashEffect : dustEffect, 0, x, y, z);
            if (slot == null)
            {
                return;
            }

            var m = state == 0x03 ? t[27] : t[28];""", 1))
m("M10", "sound id 0 asked", "(s1) S1_TheSoundOfThe*, S1_TheLandingSounds slopes 5 and 7",
  (PAE, "if (id > 0)", "if (id >= 0)", 1))
m("M11", "walk and run sound tables swapped at the use sites", "(s1) S1_TheSoundOfTheWalk/Run, (m1) M1",
  (PAE, "Sound(player, HeroStepTables.WalkSoundBySlope[slope]);", "Sound(player, HeroStepTables.RunSoundBySlope[slope]);", 1),
  (PAE, """                if ((counter & 7) == 0)
                {
                    Sound(player, HeroStepTables.RunSoundBySlope[slope]);
                }

                Emit(player, r => NativeEffects.CreateRunDust""",
   """                if ((counter & 7) == 0)
                {
                    Sound(player, HeroStepTables.WalkSoundBySlope[slope]);
                }

                Emit(player, r => NativeEffects.CreateRunDust""", 1))
m("M12", "AnimationDirection instead of TickFacing", "(f1) F1_InAFrameOfTwoTicks",
  (PAE, "var facing = tickFacing ?? PlayerManager.TickFacing(player);", "var facing = player.AnimationDirection;", 1))
m("M13", "the +1 of the Z omitted", "(z1) Z1_OnABareGround / Z1_OnASolidEntity",
  (PAE, "player.FloorHeight + 1;", "player.FloorHeight;", 1))
m("M14", "DustEffectIndex ignored (7 in hard)", "(d1) D1_OnAHostWhoseDustIsNine",
  (PAE, "player.ScriptHost?.DustEffectIndex ?? WorldProxy.DefaultDustEffectIndex;", "WorldProxy.DefaultDustEffectIndex;", 1))
m("M15", "dive /4 -> /2", "(c1) SwimDashSplash_IsTheRowOfTheOracle, (w4) W4",
  (NE, "slot.ForceX = -forceX / 4;", "slot.ForceX = -forceX / 2;", 1),
  (NE, "slot.ForceY = -forceY / 4;", "slot.ForceY = -forceY / 2;", 1))
m("M16", "sign of the X offset of the sand", "(c1) SandDust_IsTheRowOfTheOracle",
  (NE, "slot.X += -0xC0000 + Hi(r1, 0x180001);", "slot.X += 0xC0000 + Hi(r1, 0x180001);", 1))
m("M17", "mode 1 without the steps (walk part and preparation)", "(w3) W3_TheRunUnderTheLock",
  (PAE, "if ((player.ForceX != 0 || player.ForceY != 0) && IsWalkStepState(state))", "if (mode == FreeMode && (player.ForceX != 0 || player.ForceY != 0) && IsWalkStepState(state))", 1),
  (PAE, "if (state == RunStateId)\n        {\n            PlayerRunStepEffects", "if (state == RunStateId && mode == FreeMode)\n        {\n            PlayerRunStepEffects", 1))
m("M18", "landing latch ignored", "(w3) W3_ALandingStateUnderTheLock",
  (PAE, "(mode == FreeMode || player.LandingLatch == 0) &&", "true &&", 1))
m("M19", "the creators notify CreatedForTests", "(g1) G1 / TheDedicatedSeam_IsToldEachEffectOnce",
  (NE, "StepDustCreatedForTests?.Invoke(slot);", "{ StepDustCreatedForTests?.Invoke(slot); CreatedForTests?.Invoke(slot); }", 5))
m("M20", "CreateNow at once instead of the queue", "(c2) C2_TheCloudOfTheRun_IsQueued",
  (PAE, "=> player.ScriptHost?.EffectStage?.Emit(operation);",
   "{ var stage = player.ScriptHost?.EffectStage; if (stage != null) { operation(stage.Reservoir); } }", 1))
m("M21", "prepare dust: splash of the water slopes not chosen", "(c1) PrepareDust_TheCloudOrTheSplash",
  (NE, "var slot = reservoir.Create(false, IsWaterSlope(slope) ? SplashEffect : dustEffect, 0, x, y, z);\n            if (slot == null)\n            {\n                return;\n            }\n\n            var scale",
   "var slot = reservoir.Create(false, dustEffect, 0, x, y, z);\n            if (slot == null)\n            {\n                return;\n            }\n\n            var scale", 1))
m("M22", "sand cadence swapped 0x23 / 0x24", "(c1) SandDust_TheCadence, (w5) W5",
  (NE, "(state == 0x23 ? 7 : 3)", "(state == 0x23 ? 3 : 7)", 1))
m("M23", "dive cadence & 7 -> & 3", "(c1) SwimDashSplash_TheCadence, (w4) W4",
  (NE, "if ((frameCounter & 7) != 0)\n        {\n            return;\n        }\n\n        var slot = reservoir.Create(false, SplashEffect", "if ((frameCounter & 3) != 0)\n        {\n            return;\n        }\n\n        var slot = reservoir.Create(false, SplashEffect", 1))
m("M24", "walk sound cadence & 0xF -> & 7", "(s1) S1_TheSoundOfTheWalk",
  (PAE, "if ((counter & 0xF) == 0)", "if ((counter & 7) == 0)", 1))
m("M25", "landing guard ForceZ <= 0 -> < 0", "(w2)/(s1) landing at rest",
  (PAE, "player.IsOnGround != 0 && player.ForceZ <= 0", "player.IsOnGround != 0 && player.ForceZ < 0", 1))
m("M26", "water slopes 1, 2 and 4 -> 1 and 2", "(c1) LandingDust slope 4, RunDust slope 4",
  (NE, "slope is 1 or 2 or 4;", "slope is 1 or 2;", 1))
m("M27", "name of the property read: DustEffectId -> DustEffect", "(d1) D1_ResolveDustEffectIndex, D1_TheWorldReadsTheRealExportedProperty",
  (WP, 'DustEffectPropertyName = "DustEffectId";', 'DustEffectPropertyName = "DustEffect";', 1))
m("M28", "run sound cadence & 7 -> & 3 (preparation)", "(s1) S1_TheSoundOfThePreparation",
  (PAE, "        var counter = player.FrameCounter;\n        if ((counter & 7) == 0)\n        {\n            Sound(player, HeroStepTables.RunSoundBySlope[slope]);\n        }\n\n        var (dust",
   "        var counter = player.FrameCounter;\n        if ((counter & 3) == 0)\n        {\n            Sound(player, HeroStepTables.RunSoundBySlope[slope]);\n        }\n\n        var (dust", 1))
m("M29", "tables of the sounds swapped in the data (walk <-> run)", "(s1), (m1), (t1a, t1c)",
  (HST, "WalkSoundBySlope = { 0, 20, 18, 16, 0, 0, 0, 0 };", "WalkSoundBySlope = { 12, 21, 19, 16, 21, 0, 12, 0 };", 1),
  (HST, "RunSoundBySlope = { 12, 21, 19, 16, 21, 0, 12, 0 };", "RunSoundBySlope = { 0, 20, 18, 16, 0, 0, 0, 0 };", 1))
m("M30", "sand FZ = lift not added (x of the offset in place of the force)", "(c1) SandDust_IsTheRowOfTheOracle",
  (NE, "slot.ForceZ += 0x10000 + Hi(r3, 0x10001);", "slot.ForceZ += Hi(r3, 0x10001);", 1))
m("M31", "preparation takes the facing without & 3 gate (facing & 1)", "(c1) PrepareDust rows, (f1)",
  (NE, "var face = facing & 3;", "var face = facing & 1;", 1))
m("M32", "full reservoir: the landing splash notified even if null", "(c1) FullReservoir",
  (NE, "if (splash != null)\n                {\n                    StepDustCreatedForTests?.Invoke(splash);\n                }", "if (splash != null || true)\n                {\n                    StepDustCreatedForTests?.Invoke(splash!);\n                }", 1))

FILTER = "|".join("FullyQualifiedName~" + c for c in
    ["StepDustEffectTests", "PlayerAnimationEffectsTests", "HeroStepEffectsTests", "HeroStepArenaTests", "HeroStepTablesTests", "WorldProxyDustEffectTests"])


def run(cmd, **kw):
    return subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace", **kw)


def git(*a):
    return run(["git", "-C", REPO] + list(a))


def one(mid):
    desc, reps, killer = M[mid]
    t0 = time.time()
    files = {}
    for (f, old, new, cnt) in reps:
        p = REPO + "/" + f
        if p not in files:
            with open(p, "r", encoding="utf-8", newline="") as fh:
                files[p] = fh.read()
    # apply
    orig = dict(files)
    for (f, old, new, cnt) in reps:
        p = REPO + "/" + f
        txt = files[p]
        crlf = "\r\n" in txt
        o = old.replace("\n", "\r\n") if crlf else old
        n = new.replace("\n", "\r\n") if crlf else new
        c = txt.count(o)
        if c != cnt:
            return f"{mid} ERROR: pattern found {c} times (expected {cnt}): {old[:60]!r}"
        files[p] = txt.replace(o, n)
    try:
        for p, txt in files.items():
            with open(p, "w", encoding="utf-8", newline="") as fh:
                fh.write(txt)
        b = run(["dotnet", "build", "-c", "Release", f"-p:CustomAfterMicrosoftCommonTargets={SK}", "--no-restore"], cwd=REPO + "/Alundra.Tests")
        if b.returncode != 0:
            return f"{mid} BUILD-FAIL: " + "\n".join(l for l in b.stdout.splitlines() if " error " in l)[:800]
        t = run(["dotnet", "test", "-c", "Release", "--no-build", f"-p:CustomAfterMicrosoftCommonTargets={SK}", "--filter", FILTER, "--blame-hang-timeout", "60s"], cwd=REPO + "/Alundra.Tests")
        out = t.stdout
        with open(f"{OUT}/{mid}.txt", "w", encoding="utf-8") as fh:
            fh.write(out)
        fails = sorted(set(re.findall(r"^\s+(?:Échec|Failed|Échoué)\s+(\S+)", out, re.M)))
        summ = [l for l in out.splitlines() if "total :" in l or "Total tests" in l][-1:]
    finally:
        for p, txt in orig.items():
            with open(p, "w", encoding="utf-8", newline="") as fh:
                fh.write(txt)
    d = git("diff", "--stat", "--", "Alundra", "Alundra.Tests").stdout.strip()
    status = "KILLED" if fails else "SURVIVED"
    names = sorted(set(re.sub(r"\(.*", "", f) for f in fails))
    return (f"{mid} {status} [{desc}] killer-named: {killer} | failing tests: {len(fails)} in {len(names)} methods: "
            f"{'; '.join(n.split('.', 2)[-1] for n in names[:8])}{' ...' if len(names) > 8 else ''} | {summ} | diff-after: {'EMPTY' if not d else d} | {int(time.time()-t0)}s")


if __name__ == "__main__":
    for mid in sys.argv[1:]:
        r = one(mid)
        print(r, flush=True)
        with open(OUT + "/results.log", "a", encoding="utf-8") as fh:
            fh.write(r + "\n")
