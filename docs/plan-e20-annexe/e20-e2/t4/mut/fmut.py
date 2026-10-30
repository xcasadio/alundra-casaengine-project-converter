import subprocess, os, re
REPO = "D:/development/repo/alundra-casaengine-project-converter"
S = "C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad"
SK = S + "/e20e0a3b-exec/skipcopy.targets"
NE = "Alundra/Rendering/Effects/NativeEffects.cs"
PAE = "Alundra/Hero/PlayerAnimationEffects.cs"
FILT = "FullyQualifiedName~SandCapeWorldTests.W5|FullyQualifiedName~HeroStepEffectsTests.A1"
M = {
 "C1": ("sand cadence of the walk 7 -> 3", [(NE, "(state == 0x23 ? 7 : 3)", "3")]),
 "C2": ("case 0x23 not routed to the sand body", [(PAE, "            case 0x23:\n            case 0x24:\n                Emit(player, r => NativeEffects.CreateSandDust", "            case 0x24:\n                Emit(player, r => NativeEffects.CreateSandDust")]),
 "C3": ("Z +1 omitted", [(PAE, "player.FloorHeight + 1;", "player.FloorHeight;")]),
 "C4": ("sand Y offset sign", [(NE, "slot.Y += -0x80000 + Hi(r2, 0x100001);", "slot.Y += 0x80000 + Hi(r2, 0x100001);")]),
 "X1": ("run body swaps forces", [(PAE, "NativeEffects.CreateRunDust(r, dust, state, slope, counter, forceX, forceY, x, y, z)", "NativeEffects.CreateRunDust(r, dust, state, slope, counter, forceY, forceX, x, y, z)")]),
 "X2": ("dive body swaps forces", [(PAE, "NativeEffects.CreateSwimDashSplash(r, counter, forceX, forceY, x, y, z)", "NativeEffects.CreateSwimDashSplash(r, counter, forceY, forceX, x, y, z)")]),
}
def run(c):
    return subprocess.run(c, cwd=REPO, capture_output=True, text=True, encoding="utf-8", errors="replace")
for k, (desc, reps) in M.items():
    saved = {}
    ok = True
    try:
        for f, old, new in reps:
            p = os.path.join(REPO, f)
            if f not in saved:
                saved[f] = open(p, encoding="utf-8", newline="").read()
            t = open(p, encoding="utf-8", newline="").read()
            if old not in t:
                t2 = old.replace("\n", "\r\n")
                if t2 in t:
                    old, new = t2, new.replace("\n", "\r\n")
                else:
                    ok = False
                    print(k, "PATTERN NOT FOUND")
                    break
            open(p, "w", encoding="utf-8", newline="").write(t.replace(old, new, 1))
        if ok:
            r = run(["dotnet", "test", "Alundra.Tests/Alundra.Tests.csproj", "-c", "Release", "-p:CustomAfterMicrosoftCommonTargets=" + SK, "--blame-hang-timeout", "60s", "--filter", FILT])
            out = r.stdout
            m = re.search(r"(Échec|Réussi|Échoué)!.*", out)
            err = "error CS" in out
            print(k, desc, "->", (m.group(0) if m else "NO RESULT"), "BUILD-ERR" if err else "")
    finally:
        for f, t in saved.items():
            open(os.path.join(REPO, f), "w", encoding="utf-8", newline="").write(t)
