"""E20.h1 T0 (e): REAL mutation of Alundra/Hero/HeroHeals.cs: the body BODY no longer queues its effects (its Emit call becomes a call of an empty NoEmit). usage: python -B noemit.py BODY   (then git checkout -- the file)"""
import re, sys
path = r"D:\development\repo\alundra-casaengine-project-converter\Alundra\Hero\HeroHeals.cs"
body = sys.argv[1]
src = open(path, encoding="utf-8", newline="").read()
m = re.search(r"public static void " + body + r"\(IEntityWorldContext world, GameState state, EntityScriptProxy hero\)(.*?)(?=\r?\n    /// <summary>)", src, re.S)
assert m, body
seg = m.group(0)
assert "Emit(world, hero," in seg, "no Emit in " + body
new = seg.replace("Emit(world, hero,", "NoEmit(world, hero,")
src = src[:m.start()] + new + src[m.end():]
helper = "\n    private static void NoEmit(IEntityWorldContext world, EntityScriptProxy hero, Action<EffectReservoir, int, int, int> creators)\n    {\n    }\n"
idx = src.rindex("}")
src = src[:idx] + helper + src[idx:]
open(path, "w", encoding="utf-8", newline="").write(src)
print("mutated", body)
