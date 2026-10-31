"""Real mutants of E20.h3c T3: python -B apply.py <repo> <Mxx>   (revert with git checkout -- Alundra/Ai/Items/BeansAi.cs)."""
import sys

repo, name = sys.argv[1], sys.argv[2]
PATH = repo + "/Alundra/Ai/Items/BeansAi.cs"


def edit(pairs, path=PATH):
    s = open(path, encoding="utf-8", newline="").read()
    nl = "\r\n" if "\r\n" in s else "\n"
    for old, new in pairs:
        old, new = old.replace("\n", nl), new.replace("\n", nl)
        assert s.count(old) == 1, (name, old[:70], s.count(old))
        s = s.replace(old, new)
    open(path, "w", encoding="utf-8", newline="").write(s)


M = {
    # (c1) a limit of three beans (the bomb's), as the bomb counts its own
    "M01": [("        var bean = world.SpawnEntityBySpriteIndex(",
             "        var beans = 0;\n        foreach (var e in world.SpawnedEntities)\n        {\n            if (e.SpriteType == SpriteTypes[0])\n            {\n                beans++;\n            }\n        }\n\n"
             "        if (beans >= 3)\n        {\n            host.SoundPlayer?.PlaySfx(RefusalSound);\n            return 1;\n        }\n\n        var bean = world.SpawnEntityBySpriteIndex(")],
    # (c1) (w1) the birth index 2 instead of 1
    "M02": [("world.SpawnEntityBySpriteIndex(hero, false, SpriteTypes[0], hero.PosX", "world.SpawnEntityBySpriteIndex(hero, false, 2, hero.PosX")],
    # (c1) the lift animations 5 (ground) and 0x0B (air) exchanged
    "M03": [("        PlayerManager.PutInHands(hero, bean);\n", "        PlayerManager.PutInHands(hero, bean);\n        hero.TargetAnimationId = hero.IsOnGround != 0 ? 0x0Bu : 5u;\n")],
    # (c2) (w3) the driver does not cancel on the slope 4
    "M04": [("        PlayerManager.CancelItemMode(hero);\n        return 1;\n", "        return 1;\n")],
    # (c3) the cancellation tests +0x20 (the decompilation) instead of +0x24
    "M05": [("bean.Flags2 != 0)\n        {\n            return;", "bean.BlockedByEntity != null)\n        {\n            return;")],
    # (c3) (w7) the effect 12 instead of 8
    "M06": [("private const int CancelEffect = 8;", "private const int CancelEffect = 12;")],
    # (c4) C73 clears Collidable at the throw
    "M07": [("            bean.Flags |= EntityFlags.DeactivateOnImpact;\n", "            bean.Flags |= EntityFlags.DeactivateOnImpact;\n            bean.Flags &= ~EntityFlags.Collidable;\n")],
    # (c4) (w1) C73 without DeactivateOnImpact
    "M08": [("            bean.Flags |= EntityFlags.DeactivateOnImpact;\n", "")],
    # (c5) E21 without the test of the type 0x199
    "M09": [(" && pot.SpriteType == PotSpriteType && pot.TargetAnimationId == 0)", " && pot.TargetAnimationId == 0)")],
    # (c5) E21 wakes a pot that is already woken
    "M10": [(" && pot.SpriteType == PotSpriteType && pot.TargetAnimationId == 0)", " && pot.SpriteType == PotSpriteType)")],
    # (c5) (w6) E21 destroys with the effect when it wakes the pot
    "M11": [("(bean.ScriptHost as IEntityWorldContext)?.DestroyEntity(bean);", "bean.ScriptHost?.DestroyEntity(bean, -1);")],
    # replacement of the equivalent Resync mutant: E21 writes the flags without the & ~0x30
    "M12": [("(bean.Flags | 0x40u) & ~0x30u;", "(bean.Flags | 0x40u);")],
    # the equivalent mutant of the plan, kept for the evidence that it survives: ResyncControllerFromFlags omitted (both sites)
    "M12e": [("            bean.Flags |= EntityFlags.DeactivateOnImpact;\n            bean.ResyncControllerFromFlags();\n", "            bean.Flags |= EntityFlags.DeactivateOnImpact;\n"),
             ("        bean.Flags = (bean.Flags | 0x40u) & ~0x30u;\n        bean.ResyncControllerFromFlags();\n", "        bean.Flags = (bean.Flags | 0x40u) & ~0x30u;\n")],
    # (p2) the enrolment for another type
    "M13": [("registry.Register(ScriptHelper.ProgramCTick, TickCode, SpriteTypes,", "registry.Register(ScriptHelper.ProgramCTick, TickCode, new[] { 2 },"),
            ("registry.Register(ScriptHelper.ProgramEDeactivate, DeactivateCode, SpriteTypes,", "registry.Register(ScriptHelper.ProgramEDeactivate, DeactivateCode, new[] { 2 },")],
    # (w1) the bean plays its birth tick
    "M14": [("bean.JoinsBirthTick = false;", "bean.JoinsBirthTick = true;")],
    # (c2) the driver answers 0 with nothing in the hands
    "M15": [("        if (BeanInTheHands(hero) == null)\n        {\n            return 1;", "        if (BeanInTheHands(hero) == null)\n        {\n            return 0;")],
    # (c1) the sound of the refusal 4 instead of 3
    "M16": [("private const int RefusalSound = 3;", "private const int RefusalSound = 4;")],
    # (c3) the cancellation keeps the hero's link
    "M17": [("        hero.CarriedEntity = null;\n        if (hero.ScriptHost is not IEntityWorldContext world)", "        if (hero.ScriptHost is not IEntityWorldContext world)")],
    # (c3) (w3) the effect of the cancellation at the bean's Z, not one raw unit above
    "M18": [("unchecked(bean.PosZ + 1));\n        world.EffectStage", "unchecked(bean.PosZ));\n        world.EffectStage")],
    # (c1) the deep water slope 3
    "M19": [("private const int DeepWaterSlope = 4;", "private const int DeepWaterSlope = 3;")],
    # (c4) a free bean on the ground does not go to the status 3
    "M20": [("            bean.Status = EntityStatus.Deactivated;", "            bean.Status = EntityStatus.Normal;")],
}
if name not in M:
    raise SystemExit("unknown mutant " + name)
edit(M[name])
