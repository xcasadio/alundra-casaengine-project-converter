"""Throwaway: the motion key of the Beannoid (sprite 335) on the target animation, to prove the cause of the one-tick recoil. Undone by git checkout."""
p = "D:/development/repo/alundra-casaengine-project-converter/Alundra/Physics/ScriptedMotion.cs"
raw = open(p, "rb").read()
old = b"=> entity.IsPlayer || (entity.JoinsBirthTick &&"
new = b"=> entity.SpriteType == 335 || entity.IsPlayer || (entity.JoinsBirthTick &&"
assert raw.count(old) == 1
open(p, "wb").write(raw.replace(old, new))
print("patched")
