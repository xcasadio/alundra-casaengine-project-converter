"""THROWAWAY experiment of the discovery of E20.h3e0: patches the tree for a measure, undone by `git restore` right after. usage: patch.py A|B"""
import sys

R = "D:/development/repo/alundra-casaengine-project-converter/"
v = sys.argv[1]


def sub(path, old, new):
    p = R + path
    b = open(p, "rb").read()
    crlf = b"\r\n" in b
    o = old.encode("utf-8")
    n = new.encode("utf-8")
    if crlf:
        o = o.replace(b"\n", b"\r\n")
        n = n.replace(b"\n", b"\r\n")
    if b.count(o) != 1:
        sys.exit("anchor count %d in %s" % (b.count(o), path))
    open(p, "wb").write(b.replace(o, n))


sub("Alundra/Entities/EntityScriptProxy.cs",
    """        TickMotion();
        StoreHitBox(); //""",
    """        TickMotion();
        if (Status.IsActive())
        {
            ModdedPosX = unchecked(PosX + ModX);
            ModdedPosY = unchecked(PosY + ModY);
            ModdedPosZ = unchecked(PosZ + ModZ);
        }

        StoreHitBox(); //""")
if v == "B":
    sub("Alundra/Physics/ScriptedMotion.cs",
        "=> entity.IsPlayer || (entity.JoinsBirthTick && entity.CurrentAnimationId == ~0u) || entity.HasLogicalZ ? entity.TargetAnimationId : entity.CurrentAnimationId;",
        "=> entity.IsPlayer || entity.JoinsBirthTick || entity.HasLogicalZ ? entity.TargetAnimationId : entity.CurrentAnimationId;")
if v == "C":
    sub("Alundra/Physics/ScriptedMotion.cs",
        "=> entity.IsPlayer || (entity.JoinsBirthTick && entity.CurrentAnimationId == ~0u) || entity.HasLogicalZ ? entity.TargetAnimationId : entity.CurrentAnimationId;",
        "=> entity.IsPlayer || (entity.JoinsBirthTick && (entity.CurrentAnimationId == ~0u || entity.SpriteType is >= 31 and <= 118 and not 72)) || entity.HasLogicalZ ? entity.TargetAnimationId : entity.CurrentAnimationId;")
print("patched", v)
